using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace DongbaPrototype {
// Opt-in only. No runtime initializer or command-line bootstrap.
// Create on a dedicated root, call Begin(folder), then yield return Finish().
// PCM is the active listener mix; frame stamps use monotonic wall time, not game time.
public sealed class ChapterVideoCapture : MonoBehaviour {
    public const int Width=1280,Height=720,TargetFps=30,MaxSeconds=90;
    const int MaxPending=6,MaxAudioChannels=8;
    const long ReserveBytes=1024L*1024*1024;
    static ChapterVideoCapture active;
    static readonly CultureInfo Invariant=CultureInfo.InvariantCulture;
    struct Frame { public int index;public double stamp; }
    readonly List<Frame> frames=new List<Frame>(TargetFps*MaxSeconds+4);
    readonly List<ChapterVideoAudioTap> taps=new List<ChapterVideoAudioTap>();
    readonly ConcurrentQueue<byte[]> buffers=new ConcurrentQueue<byte[]>();
    readonly ConcurrentQueue<string> workerErrors=new ConcurrentQueue<string>();
    readonly object frameLock=new object();
    readonly WaitForEndOfFrame endOfFrame=new WaitForEndOfFrame();
    RenderTexture screen,small;
    volatile ChapterVideoAudioTap currentTap;
    volatile bool recording;
    bool started,finishing,finished;
    long startedTicks;
    double stoppedAt,nextListenerScan,nextDiskCheck,firstAudioAt=-1;
    string folder,stopReason="manual";
    float[] audioSamples;
    int sampleRate,audioChannels,audioBusy,audioNextFrame,audioBlocks,audioFormatChanges;
    int pending,frameIndex,dropped,lateFrames,readbackErrors,ioErrors,audioDone,listenerBindings;
    double audioRms;float audioPeak;long audioClipped;

    public bool IsRecording=>recording;
    public bool IsFinished=>finished;
    public bool HasCaptureErrors=>dropped>0||readbackErrors>0||ioErrors>0||audioBlocks==0;
    public int DroppedFrames=>dropped;
    public int SuccessfulFrames { get { lock(frameLock)return frames.Count; } }
    public string OutputFolder=>folder;
    public double ElapsedSeconds=>!started?0:recording?Now:stoppedAt;
    double Now=>(Stopwatch.GetTimestamp()-startedTicks)/(double)Stopwatch.Frequency;

    public void Begin(string output) {
        if(started)throw new InvalidOperationException("Use a new ChapterVideoCapture for each segment.");
        if(active!=null&&active!=this)throw new InvalidOperationException("Another chapter capture is already active.");
        if(transform.parent!=null||GetComponent<Camera>()!=null||GetComponent<AudioListener>()!=null)
            throw new InvalidOperationException("Attach ChapterVideoCapture to its own root GameObject, not a camera or scene actor.");
        if(!SystemInfo.supportsAsyncGPUReadback)throw new NotSupportedException("Async GPU readback is unavailable; capture was not started.");
        folder=Path.GetFullPath(output);
        if(File.Exists(Path.Combine(folder,"frames.csv"))||Directory.Exists(Path.Combine(folder,"frames"))&&Directory.GetFiles(Path.Combine(folder,"frames")).Length>0)
            throw new IOException("Capture folder already contains frames; choose an empty segment folder: "+folder);
        Directory.CreateDirectory(Path.Combine(folder,"frames"));
        CheckDisk(true);
        sampleRate=AudioSettings.outputSampleRate;
        if(sampleRate<8000)throw new InvalidOperationException("No valid audio output sample rate.");
        // Bounded memory: six 720p frame buffers (~21 MiB), and at most 90s of
        // 8-channel float audio (~132 MiB at 48 kHz). No per-audio-block allocation.
        audioSamples=new float[checked(sampleRate*MaxAudioChannels*MaxSeconds)];
        for(int i=0;i<MaxPending;i++)buffers.Enqueue(new byte[Width*Height*4]);
        screen=new RenderTexture(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32);
        small=new RenderTexture(Width,Height,0,RenderTextureFormat.ARGB32);
        screen.Create();small.Create();
        active=this;DontDestroyOnLoad(gameObject);startedTicks=Stopwatch.GetTimestamp();started=true;recording=true;
        SceneManager.sceneLoaded+=SceneLoaded;
        BindListener();StartCoroutine(CaptureFrames());
        Debug.Log("[ChapterVideoCapture] Begin "+folder+"; 1280x720, target 30 fps, max 90 seconds. Native BMP orientation; encode with vflip.");
    }

    void SceneLoaded(Scene scene,LoadSceneMode mode) { nextListenerScan=0; }
    void Update() {
        DrainErrors();if(!recording)return;
        double now=Now;
        if(currentTap==null||!currentTap.gameObject.activeInHierarchy||now>=nextListenerScan) {
            BindListener();nextListenerScan=now+.2;
        }
        if(now>=nextDiskCheck){nextDiskCheck=now+2;CheckDisk(false);}
        if(now>=MaxSeconds)StopRecording("90-second limit");
        if(!recording&&!finishing)StartCoroutine(Finish());
    }

    void BindListener() {
        AudioListener selected=null;
        foreach(var listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) {
            if(!listener.enabled||!listener.gameObject.activeInHierarchy)continue;
            if(selected==null||listener.gameObject.scene==SceneManager.GetActiveScene())selected=listener;
        }
        if(selected!=null&&currentTap!=null&&currentTap.gameObject==selected.gameObject)return;
        if(currentTap!=null)currentTap.Owner=null;
        currentTap=null;if(selected==null)return;
        var tap=selected.GetComponent<ChapterVideoAudioTap>();
        if(tap==null)tap=selected.gameObject.AddComponent<ChapterVideoAudioTap>();
        if(!taps.Contains(tap))taps.Add(tap);
        currentTap=tap;tap.Owner=this;tap.enabled=true;listenerBindings++;
    }

    internal void ReceiveListenerMix(ChapterVideoAudioTap source,float[] data,int channels) {
        if(!recording||!ReferenceEquals(currentTap,source)||channels<1||channels>MaxAudioChannels)return;
        Interlocked.Increment(ref audioBusy);
        try {
            if(!recording||audioSamples==null)return;
            double now=Now;
            if(audioChannels==0){audioChannels=channels;firstAudioAt=now;audioNextFrame=(int)(now*sampleRate);}
            if(channels!=audioChannels)Interlocked.Increment(ref audioFormatChanges);
            int frameCount=data.Length/channels;
            int wallFrame=(int)(now*sampleRate);
            // Preserve silent gaps when listeners change or audio is paused; small
            // callback scheduling jitter must not create holes between every block.
            if(wallFrame-audioNextFrame>sampleRate/10)audioNextFrame=wallFrame;
            int n=Math.Min(frameCount,sampleRate*MaxSeconds-audioNextFrame);
            if(n<=0)return;
            int offset=audioNextFrame*audioChannels;
            if(channels==audioChannels)Array.Copy(data,0,audioSamples,offset,n*channels);
            else for(int f=0;f<n;f++)for(int c=0;c<audioChannels;c++)
                audioSamples[offset+f*audioChannels+c]=c<channels?data[f*channels+c]:0;
            audioNextFrame+=n;Interlocked.Increment(ref audioBlocks);
        } finally { Interlocked.Decrement(ref audioBusy); }
    }

    IEnumerator CaptureFrames() {
        double next=0,interval=1.0/TargetFps;
        while(recording) {
            yield return endOfFrame;if(!recording)break;
            double now=Now;if(now>=MaxSeconds){StopRecording("90-second limit");StartCoroutine(Finish());break;}
            if(now+0.0005<next)continue;
            int missed=Math.Max(0,(int)Math.Floor((now-next)/interval));
            lateFrames+=missed;next+=(missed+1)*interval;
            if(Screen.width!=screen.width||Screen.height!=screen.height) {
                if(Volatile.Read(ref pending)>0){dropped++;continue;}
                screen.Release();Destroy(screen);
                screen=new RenderTexture(Screen.width,Screen.height,0,RenderTextureFormat.ARGB32);screen.Create();
            }
            if(!buffers.TryDequeue(out byte[] buffer)) { dropped++;if(dropped==1)Debug.LogWarning("[ChapterVideoCapture] Frame I/O queue full; timestamps preserve the real gap. See capture-metrics.txt.");continue; }
            int index=frameIndex++;double stamp=now;
            ScreenCapture.CaptureScreenshotIntoRenderTexture(screen);Graphics.Blit(screen,small);
            Interlocked.Increment(ref pending);
            try {
                AsyncGPUReadback.Request(small,0,TextureFormat.RGBA32,result=>{
                    bool queued=false;
                    try {
                        if(result.hasError){Interlocked.Increment(ref readbackErrors);return;}
                        result.GetData<byte>().CopyTo(buffer);
                        queued=ThreadPool.QueueUserWorkItem(_=>{
                            try {
                                WriteBitmap(Path.Combine(folder,"frames",index.ToString("D5")+".bmp"),buffer);
                                lock(frameLock)frames.Add(new Frame{index=index,stamp=stamp});
                            } catch(Exception e){Interlocked.Increment(ref ioErrors);workerErrors.Enqueue(e.Message);}
                            finally {buffers.Enqueue(buffer);Interlocked.Decrement(ref pending);}
                        });
                        if(!queued)Interlocked.Increment(ref ioErrors);
                    } catch(Exception e){Interlocked.Increment(ref readbackErrors);workerErrors.Enqueue(e.Message);}
                    finally {if(!queued){buffers.Enqueue(buffer);Interlocked.Decrement(ref pending);}}
                });
            } catch(Exception e) {
                buffers.Enqueue(buffer);Interlocked.Decrement(ref pending);Interlocked.Increment(ref readbackErrors);
                Debug.LogWarning("[ChapterVideoCapture] Readback failed: "+e.Message);
                StopRecording("GPU readback failed");StartCoroutine(Finish());
            }
        }
    }

    static void WriteBitmap(string path,byte[] pixels) {
        for(int i=0;i<pixels.Length;i+=4){byte red=pixels[i];pixels[i]=pixels[i+2];pixels[i+2]=red;}
        using(var writer=new BinaryWriter(File.Create(path))) {
            writer.Write((ushort)0x4d42);writer.Write(54+pixels.Length);writer.Write(0);writer.Write(54);
            writer.Write(40);writer.Write(Width);writer.Write(Height);writer.Write((ushort)1);writer.Write((ushort)32);
            writer.Write(0);writer.Write(pixels.Length);writer.Write(0);writer.Write(0);writer.Write(0);writer.Write(0);writer.Write(pixels);
        }
    }

    void StopRecording(string reason) {
        if(!recording)return;stoppedAt=Math.Min(MaxSeconds,Now);stopReason=reason;recording=false;
        if(currentTap!=null)currentTap.Owner=null;
    }

    public IEnumerator Finish() {
        if(!started||finished)yield break;
        if(finishing){while(!finished)yield return null;yield break;}
        finishing=true;StopRecording("manual");
        while(Volatile.Read(ref pending)>0||Volatile.Read(ref audioBusy)>0)yield return null;
        SceneManager.sceneLoaded-=SceneLoaded;
        foreach(var tap in taps)if(tap!=null){tap.Owner=null;Destroy(tap);}taps.Clear();currentTap=null;
        if(screen!=null){screen.Release();Destroy(screen);}if(small!=null){small.Release();Destroy(small);}
        ThreadPool.QueueUserWorkItem(_=>{try{WriteMix();}catch(Exception e){Interlocked.Increment(ref ioErrors);workerErrors.Enqueue(e.Message);}finally{Volatile.Write(ref audioDone,1);}});
        while(Volatile.Read(ref audioDone)==0)yield return null;
        audioSamples=null;while(buffers.TryDequeue(out _)){}DrainErrors();
        WriteIndexAndMetrics();finished=true;finishing=false;if(active==this)active=null;
        if(HasCaptureErrors||SuccessfulFrames/Math.Max(.001,stoppedAt)<TargetFps*.95)
            Debug.LogWarning("[ChapterVideoCapture] Finished with capture issues or effective rate below 28.5 fps. "+folder+"/capture-metrics.txt");
        else Debug.Log("[ChapterVideoCapture] Finished "+SuccessfulFrames+" frames with listener audio: "+folder);
    }

    void WriteMix() {
        int channels=audioChannels>0?audioChannels:2;
        int frameCount=Math.Min(sampleRate*MaxSeconds,(int)Math.Ceiling(stoppedAt*sampleRate));
        int count=frameCount*channels;double energy=0;float peak=0;long clipped=0;
        using(var writer=new BinaryWriter(File.Create(Path.Combine(folder,"game-mix.wav")))) {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*2);writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);writer.Write((short)1);writer.Write((short)channels);writer.Write(sampleRate);writer.Write(sampleRate*channels*2);
            writer.Write((short)(channels*2));writer.Write((short)16);writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(count*2);
            for(int i=0;i<count;i++){float value=audioSamples[i];float abs=Math.Abs(value);peak=Math.Max(peak,abs);energy+=value*value;if(abs>=.999f)clipped++;writer.Write((short)(Math.Max(-1,Math.Min(1,value))*32767));}
        }
        audioPeak=peak;audioRms=Math.Sqrt(energy/Math.Max(1,count));audioClipped=clipped;
    }

    void WriteIndexAndMetrics() {
        frames.Sort((a,b)=>a.stamp.CompareTo(b.stamp));var csv=new List<string>(frames.Count);
        double maxGap=0;
        for(int i=0;i<frames.Count;i++) {
            csv.Add(frames[i].index+","+frames[i].stamp.ToString("F6",Invariant));
            if(i>0){double gap=frames[i].stamp-frames[i-1].stamp;maxGap=Math.Max(maxGap,gap);}
        }
        File.WriteAllLines(Path.Combine(folder,"frames.csv"),csv);
        var report=new StringBuilder();
        report.AppendLine("resolution=1280x720\ntargetFps=30\norientation=GPU native; apply vflip when encoding BMPs\nclock=Stopwatch wall time; do not encode as a fixed-rate image sequence");
        report.AppendLine("seconds="+stoppedAt.ToString("F6",Invariant)+"\nstopReason="+stopReason+"\nframes="+frames.Count);
        report.AppendLine("effectiveFps="+(frames.Count/Math.Max(.001,stoppedAt)).ToString("F3",Invariant)+"\nmaxGap="+maxGap.ToString("F6",Invariant));
        report.AppendLine("queueDropped="+dropped+"\nlateScheduleSlots="+lateFrames+"\nreadbackErrors="+readbackErrors+"\nioErrors="+ioErrors);
        report.AppendLine("audioBlocks="+audioBlocks+"\nsampleRate="+sampleRate+"\nchannels="+(audioChannels>0?audioChannels:2)+"\nlistenerBindings="+listenerBindings);
        report.AppendLine("firstAudioOffset="+firstAudioAt.ToString("F6",Invariant)+"\naudioFormatChanges="+audioFormatChanges+"\naudioPeak="+audioPeak.ToString("F6",Invariant)+"\naudioRms="+audioRms.ToString("F6",Invariant)+"\naudioClipped="+audioClipped);
        report.AppendLine(audioBlocks>0?"audioSource=actual active AudioListener filter mix":"WARNING: no listener audio callbacks were captured; WAV contains silence, not substituted source clips");
        File.WriteAllText(Path.Combine(folder,"capture-metrics.txt"),report.ToString());
    }

    void CheckDisk(bool initial) {
        try {
            long free=new DriveInfo(Path.GetPathRoot(folder)).AvailableFreeSpace;
            if(free<ReserveBytes){if(initial)throw new IOException("Less than 1 GiB free for chapter capture.");Debug.LogWarning("[ChapterVideoCapture] Low disk space; stopping before disk is full.");StopRecording("disk reserve reached");}
            else if(initial&&free<ReserveBytes+(long)Width*Height*4*TargetFps*MaxSeconds)
                Debug.LogWarning("[ChapterVideoCapture] Disk cannot hold a full 90-second BMP segment; automatic 1 GiB reserve stop is enabled.");
        } catch(IOException){if(initial)throw;StopRecording("disk check failed");}
    }

    void DrainErrors(){while(workerErrors.TryDequeue(out string message))Debug.LogWarning("[ChapterVideoCapture] "+message);}
    void OnDestroy() {
        SceneManager.sceneLoaded-=SceneLoaded;if(active==this)active=null;
        if(!started||finished)return;
        StopRecording("destroyed before Finish");foreach(var tap in taps)if(tap!=null){tap.Owner=null;Destroy(tap);}
        Debug.LogWarning("[ChapterVideoCapture] Destroyed before Finish completed; the recording is incomplete.");
    }
}
}
