#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace DongbaPrototype {
public sealed partial class DongbaStoryBgm {
    MusicScene? audition;
    int failures;
    StreamWriter report;
    void CheckMusic(bool ok,string label){
        report.WriteLine((ok?"PASS ":"FAIL ")+label);
        report.Flush();
        if(!ok)failures++;
    }
    IEnumerator Start(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--score-check")<0)yield break;
        Application.runInBackground=true;
        var folder=Path.GetFullPath("Verification/score");
        Directory.CreateDirectory(folder);
        report=new StreamWriter(Path.Combine(folder,"checks.txt"));
        using var isolated=DongbaLocalSave.BeginVerificationScope(Path.Combine(folder,"isolated"));
        yield return null;
        AudioListener.pause=false;AudioListener.volume=1;
        forest.ForestSoundEnabled=true;
        forest.ForestAmbienceVolume=forest.ForestEffectsVolume=0;
        var listener=FindFirstObjectByType<AudioListener>();
        if(listener==null){CheckMusic(false,"No listener");report.Dispose();Application.Quit(1);yield break;}
        var capture=listener.gameObject.AddComponent<ScoreCapture>();
        foreach(var pair in sequences)foreach(var cue in pair.Value)
            CheckMusic(Resources.Load<AudioClip>("Audio/"+cue.path)!=null,pair.Key+" / "+cue.path);
        CheckMusic(Resolve("Beat_2_Cleansing_Impurity",MusicScene.Scroll)==MusicScene.Snakes,"Active puzzle");
        CheckMusic(Resolve("ObliqueForest",MusicScene.Scroll)==MusicScene.Scroll,"Parked puzzle ignored");
        CheckMusic(ObliqueForest.EcologyMusic(.19f,MusicScene.Bloom)==MusicScene.Bloom,"Ecology hysteresis");
        foreach(var state in new[]{MusicScene.Woods,MusicScene.Decline,MusicScene.Snakes,MusicScene.Bloom,MusicScene.Return,MusicScene.Silence,MusicScene.Finale}){
            audition=state;
            yield return new WaitForSecondsRealtime(state==MusicScene.Decline||state==MusicScene.Bloom?3.9f:2.5f);
            bool silence=state==MusicScene.Silence;
            CheckMusic(scene==state && !back.isPlaying && (silence?!front.isPlaying:front.isPlaying&&front.volume>.01f&&!front.loop),
                state+" "+playing.path+" volume="+front.volume+" pitch="+front.pitch);
            if(state==MusicScene.Woods){
                string first=playing.path;
                yield return new WaitForSecondsRealtime(12f);
                CheckMusic(playing.path!=first&&front.isPlaying,"Natural end advances to "+playing.path);
            }else if(!silence)yield return new WaitForSecondsRealtime(3.5f);
        }
        forest.ForestBgmVolume=0;
        yield return new WaitForSecondsRealtime(.2f);
        CheckMusic(!front.isPlaying&&!back.isPlaying,"Music mute stops both decks");
        CheckMusic(capture.Save(Path.Combine(folder,"score.wav")),"Listener recording contains non-silent stereo PCM");
        report.Dispose();
        Application.Quit(failures==0?0:1);
    }
}

// Opt-in only. The audio callback copies samples into a fixed buffer. File I/O
// and conversion take place on the main thread after capture.
public sealed class ScoreCapture:MonoBehaviour {
    float[] buffer;
    volatile int count;
    int rate;
    void Awake(){rate=AudioSettings.outputSampleRate;buffer=new float[rate*2*60];}
    void OnAudioFilterRead(float[] samples,int channels){
        var b=buffer;if(b==null||channels<=0)return;
        int n=count;
        for(int i=0;i<samples.Length&&n+1<b.Length;i+=channels){
            b[n++]=samples[i];b[n++]=samples[channels>1?i+1:i];
        }
        count=n;
    }
    internal bool Save(string path){
        int n=count;
        using var w=new BinaryWriter(File.Create(path));
        w.Write(0x46464952);w.Write(36+n*2);w.Write(0x45564157);w.Write(0x20746d66);
        w.Write(16);w.Write((short)1);w.Write((short)2);w.Write(rate);w.Write(rate*4);
        w.Write((short)4);w.Write((short)16);w.Write(0x61746164);w.Write(n*2);
        float peak=0;
        for(int i=0;i<n;i++){
            peak=Mathf.Max(peak,Mathf.Abs(buffer[i]));
            w.Write((short)Mathf.RoundToInt(Mathf.Clamp(buffer[i],-1,1)*32767));
        }
        return n>rate*2*35&&peak>.005f;
    }
}
}
#endif
