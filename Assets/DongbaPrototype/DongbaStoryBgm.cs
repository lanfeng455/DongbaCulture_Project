using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DongbaPrototype {
internal enum MusicScene {
    Silence, Woods, Decline, Bloom, Hunt, Shu, Loss, Scroll, Snakes, Fox, Nuts,
    Hills, Bird, Rescue, Return, Finale, Squirrel, Page, Echo, Vocal
}

// One conductor owns both the forest and the additive puzzle scenes. Only the
// active scene may change the music; parked/preloaded levels remain silent.
public sealed partial class DongbaStoryBgm : MonoBehaviour {
    static DongbaStoryBgm instance;
    public static DongbaStoryBgm Ensure(ObliqueForest forest){
        if(instance==null){
            var go=new GameObject("Dongba Story BGM");
            DontDestroyOnLoad(go);
            instance=go.AddComponent<DongbaStoryBgm>();
            instance.front=instance.MakeDeck("A");
            instance.back=instance.MakeDeck("B");
        }
        if(instance.forest!=forest){instance.next.Clear();ResetJourney();}
        instance.forest=forest;
        return instance;
    }

    // Match the measured levels of the supplied cuts (-16 to -10.6 dB RMS)
    // to the quieter forest interludes (-17 dB). Preserve dynamics within a cut.
    readonly struct Cue {
        public readonly string path;
        public readonly float gain,pitch,start,end;
        public readonly int phrase;
        public Cue(int phrase,string file,float gain,float start=0,float end=0,float semitones=0){
            this.phrase=phrase;path="StoryBgm/shu_"+file;this.gain=gain;
            this.start=start;this.end=end;pitch=Mathf.Pow(2,semitones/12f);
        }
    }
    // Offsets in the 184s instrumental. Condensed and the three forest mixes
    // repeat its opening. Count variations of the same bars as one phrase.
    static readonly Cue intro=new(1,"intro",.84f),
        prelude=new(2,"prelude",.65f,0,15.1f),
        bridge=new(3,"bridge",.64f), chorus=new(4,"chorus",.64f),
        verse=new(5,"verse",.65f,0,30.5f),
        response=new(6,"full",.61f,101.7f,132.2f),
        peak=new(7,"chorus_climax",.50f), ending=new(8,"ending",.69f),
        dusk=new(2,"prelude",.54f,0,15.1f,-1),
        shadow=new(6,"full",.51f,101.7f,132.2f,-1),
        spring=new(4,"chorus",.58f,0,0,1);
    // Studio take: lead into the sung "Shu" with the pickup, then use the clip's natural end.
    const float StudioPickup=130.85f;
    static readonly Cue voice=new(9,"vocal",.82f,StudioPickup), song=new(9,"vocal",.82f);
    // Indexed by MemoryScroll.Sign, independent of the order of delivery.
    static readonly Cue[] memories={bridge,prelude,verse,chorus,peak,intro,ending};
    int echo=-1,playingSign=-1,opening=-1;
    float openingUntil;
    bool bird,vocals,holding;
    int journey;
    internal bool ScoreAtRest=>holding && front.volume==0 && back.volume==0;
    // Begin under Gao's answer. Hold a soft bed for a slow reader, then let
    // the tail finish before the same silent beat and first vocal.
    const float ScoreFade=2.4f, ReadingFade=1.1f, SilentBeat=.68f;
    internal float LastFadeDuration {get;private set;}
    internal static async Awaitable PauseBeforeVoice(MemoryScroll owner){
        var score=instance;
        if(!score || score.vocals || CurrentSceneSkip.Executing)return;
        int run=score.journey;
        float a=score.front.volume,b=score.back.volume;
        score.holding=true;
        try{
            float age=0;
            score.LastFadeDuration=0;
            while(owner && score && score.journey==run && !CurrentSceneSkip.Executing && !score.vocals){
                if(!AudioListener.pause){
                    age+=Mathf.Min(.08f,Time.deltaTime);
                    if(owner.ReadingHearthAnswer)age=Mathf.Min(age,ReadingFade);
                }
                float t=Mathf.Clamp01(age/ScoreFade);
                float tail=1-t*t;
                float gain=tail*tail*tail;
                if(t>=1 && score.LastFadeDuration==0)score.LastFadeDuration=age;
                score.front.volume=score.front.clip?a*gain:0;
                score.back.volume=score.back.clip?b*gain:0;
                if(age>=ScoreFade+SilentBeat)break;
                await Awaitable.NextFrameAsync();
            }
        }finally{
            if(score && score.journey==run){
                score.holding=false;
                score.StopBoth();
            }
        }
    }
    internal static void ResetJourney(){
        if(!instance)return;
        instance.echo=instance.opening=-1;
        instance.EndPage();
        instance.journey++;
        instance.holding=instance.bird=instance.vocals=false;
    }
    internal static void Opening(int sign){
        if(!instance)return;
        instance.opening=sign;instance.openingUntil=Time.unscaledTime+5;
    }
    internal static void BirdArrives(){if(instance)instance.bird=true;}
    internal static void Recall(int sign){if(instance)instance.echo=sign;}
    internal static void Recognize(){if(instance)instance.vocals=true;}
    internal bool Hearing(int id)=>pageId>=0?Previewing && pageId==id && preview.clip.name==memories[id].path.Substring("StoryBgm/".Length):PlayingCue(scene)&&playing.path==memories[id].path&&front.clip.name==playing.path.Substring("StoryBgm/".Length);
    static readonly Dictionary<MusicScene,Cue[]> sequences=new(){
        [MusicScene.Woods]=new[]{intro,prelude,bridge,verse,response,chorus,ending},
        [MusicScene.Decline]=new[]{shadow,dusk,verse,bridge,ending},
        [MusicScene.Bloom]=new[]{spring,verse,peak,ending,prelude,response},
        [MusicScene.Hunt]=new[]{chorus,bridge,response,peak,verse},
        [MusicScene.Shu]=new[]{shadow,ending},
        [MusicScene.Loss]=new[]{ending,dusk,shadow,intro,verse},
        [MusicScene.Scroll]=new[]{verse,bridge,response,prelude,chorus},
        [MusicScene.Snakes]=new[]{bridge},
        [MusicScene.Fox]=new[]{prelude},
        [MusicScene.Nuts]=new[]{verse},
        [MusicScene.Hills]=new[]{response},
        [MusicScene.Bird]=new[]{peak},
        [MusicScene.Squirrel]=new[]{chorus},
        [MusicScene.Rescue]=new[]{prelude,verse,response,intro,ending},
        [MusicScene.Return]=new[]{verse,ending,prelude,bridge,response},
        [MusicScene.Finale]=new[]{peak,ending,spring,verse,response,prelude}
    };
    readonly Queue<int> recent=new();
    float rest;
    MusicScene pending;
    float stable;
    readonly Dictionary<MusicScene,int> next=new();
    readonly HashSet<string> missing=new();
    ObliqueForest forest;
    internal MusicScene CurrentCue=>Previewing?MusicScene.Page:scene;
    internal bool PlayingCue(MusicScene cue)=>cue==MusicScene.Page?Previewing:scene==cue&&front!=null&&front.isPlaying&&front.volume>0;
    AudioSource front,back;
    Cue playing;
    MusicScene scene;
    float fade=1,backLevel,master,fadeSeconds;
    bool separate;
    string activeName;
    Scene activeScene;

    AudioSource MakeDeck(string label){
        var child=new GameObject("Score "+label);
        child.transform.SetParent(transform,false);
        var s=child.AddComponent<AudioSource>();
        s.playOnAwake=false;s.loop=false;s.volume=0;s.priority=196;s.spatialBlend=0;
        return s;
    }
    internal static MusicScene Resolve(string name,MusicScene fallback){
        switch(name){
            case "Beat_2_Cleansing_Impurity":return MusicScene.Snakes;
            case "Beat_3 Fox 1":return MusicScene.Fox;
            case "Beat_4 Bear and Pig":return MusicScene.Nuts;
            case "Beat_5 Walkthrough Hills":return MusicScene.Hills;
            case "Beat_6 Bird God":return MusicScene.Bird;
            case NativeBeatExit.ShuScene:return NativeBeatExit.ShuMusic();
            case "Title":return MusicScene.Silence;
            default:return fallback;
        }
    }

    AudioSource preview;
    int pageId=-1;
    float pageMix;
    bool scorePaused;
    internal bool Previewing=>pageId>=0 && preview && preview.isPlaying && preview.volume>0;
    // Page music owns a separate source so the active story phrase, including
    // the first vocal, can resume at its exact playhead and crossfade position.
    bool UpdatePage(float dt){
        int wanted=MemoryScroll.ListeningSign;
        if(wanted<0 && pageId<0)return false;
        if(wanted!=pageId && wanted>=0){
            if(!preview)preview=MakeDeck("Journal");
            preview.Stop();
            var cue=memories[wanted];
            preview.clip=Resources.Load<AudioClip>("Audio/"+cue.path);
            if(!preview.clip){EndPage();return false;}
            preview.pitch=cue.pitch;
            preview.time=cue.start;
            preview.volume=0;
            preview.Play();
            pageId=wanted;
        }
        pageMix=Mathf.MoveTowards(pageMix,wanted>=0?1:0,dt/.22f);
        var piece=memories[pageId];
        if(wanted>=0 && preview.clip.loadState==AudioDataLoadState.Loaded &&
            (!preview.isPlaying || piece.end>0 && preview.time>=piece.end)){
            preview.time=piece.start;
            preview.Play();
        }
        preview.volume=forest.ForestBgmVolume*piece.gain*Mathf.SmoothStep(0,1,pageMix);
        if(pageMix==1 && !scorePaused){
            front.Pause();back.Pause();scorePaused=true;
        }else if(pageMix<1 && scorePaused){
            front.UnPause();back.UnPause();scorePaused=false;
        }
        if(pageMix==0)EndPage();
        return scorePaused;
    }
    void EndPage(){
        if(preview){preview.Stop();preview.clip=null;}
        if(scorePaused){front.UnPause();back.UnPause();}
        pageId=-1;pageMix=0;scorePaused=false;
    }
    void Update(){
        if(front==null)return;
        // Preserve ambient sound and effects owned by the puzzle author.
        var legacy=global::AudioManager.Instance;
        if(legacy!=null&&forest!=null){
            if(legacy.BgmVolume>0)legacy.BgmVolume=0;
            if(!string.IsNullOrEmpty(legacy.CurrentBgmName))legacy.StopBgm(.1f);
        }
        if(forest==null||!forest.ForestSoundEnabled||forest.ForestBgmVolume<=0){
            if(pageId>=0)EndPage();
            if(scene!=MusicScene.Silence||front.clip!=null||back.clip!=null)StopBoth();
            return;
        }
        if(AudioListener.pause || holding)return;
        if(UpdatePage(Mathf.Min(.1f,Time.unscaledDeltaTime)))return;
        var active=SceneManager.GetActiveScene();
        if(active!=activeScene){activeScene=active;activeName=active.name;
            if(activeName!="Beat_6 Bird God")bird=false;
            if(activeName!=NativeBeatExit.ShuScene)echo=-1;}
        // Unloading an additive level temporarily makes the forest the active scene.
        MusicScene desired=RescueFatherCutscene.SolitaryReturn?MusicScene.Loss:
            RescueFatherCutscene.IsPlaying?MusicScene.Rescue:
            forest.SwitchingHills&&activeName=="ObliqueForest"?scene:Resolve(activeName,forest.ForestMusic());
        int sign=-1;
        // During the additive handoff desired may be the previous cue. Keep
        // the bird phrase intact while the forest temporarily owns the camera.
        if(activeName=="Beat_6 Bird God" && desired==MusicScene.Bird && !bird)desired=MusicScene.Squirrel;
        if(activeName!="Title"&&forest.StoryModeEnabled){
            if(activeName==NativeBeatExit.ShuScene && desired==MusicScene.Loss)vocals=true;
            if(vocals)desired=MusicScene.Vocal;
            else if(echo>=0){desired=MusicScene.Echo;sign=echo;}
            else if(opening>=0&&Time.unscaledTime<openingUntil&&activeName=="ObliqueForest"){desired=MusicScene.Echo;sign=opening;}
        }
        var display=DialogueDisplay.Instance;
        float duck=forest.MusicDucking;
        if(display!=null&&(display.IsPlaying||display.AcceptsManualAdvance))duck=Mathf.Min(duck,.67f);
        if(desired==MusicScene.Vocal && (scene!=desired || playing.start>0 && front.time<StudioPickup+6.15f))duck=1;
        if(DongbaInterface.GameplayBlocked && !MemoryScroll.Reading)duck*=.5f;
#if UNITY_STANDALONE_WIN
        if(audition.HasValue){desired=audition.Value;duck=1;sign=-1;}
#endif
        float presence=desired==MusicScene.Loss?.44f:desired==MusicScene.Decline?.68f:1;
        float dt=Mathf.Min(.15f,Time.unscaledDeltaTime);
        master=Mathf.Lerp(master,forest.ForestBgmVolume*duck*presence,1-Mathf.Exp(-dt*(desired==MusicScene.Vocal?4:duck<.9f?7:2)));
        // Let a transient ecological boundary settle before interrupting a phrase.
        if(pending!=desired){pending=desired;stable=0;}
        stable+=dt;
        bool ecology=desired==MusicScene.Bloom||desired==MusicScene.Decline||desired==MusicScene.Woods;
        Tick(ecology&&scene!=MusicScene.Silence&&stable<1.4f&&playingSign<0?scene:desired,dt,sign);
        if(pageMix>0){
            float mix=1-Mathf.SmoothStep(0,1,pageMix);
            front.volume*=mix;
            back.volume*=mix;
        }
    }

    void StopBoth(){
        front.Stop();back.Stop();front.clip=back.clip=null;
        front.volume=back.volume=master=0;scene=MusicScene.Silence;fade=1;playing=default;rest=0;
    }

    void Tick(MusicScene desired,float dt,int sign){
        bool changed=desired!=scene||sign!=playingSign;
        // Web Audio decodes asynchronously. Play() queues the start. While it
        // loads, do not query duration or treat isPlaying=false as a finished cut.
        bool advance=false;
        if(changed)rest=0;
        if(rest>0){
            rest-=dt;
            if(rest>0)return;
            advance=true;
        }
        if(!changed && desired!=MusicScene.Silence && fade>=1 && front.clip!=null){
            var state=front.clip.loadState;
            if(state==AudioDataLoadState.Loaded)
                {
                float left=((playing.end>0?playing.end:front.clip.length)-front.time)/playing.pitch;
                // Leave room for the fire, river and animal calls between phrases.
                float gap=desired==MusicScene.Loss?7f:desired==MusicScene.Decline?4f:
                    desired==MusicScene.Woods||desired==MusicScene.Snakes?2.4f:0f;
                if(gap>0&&!advance&&left<=1.65f&&front.isPlaying){
                    front.volume=master*playing.gain*Mathf.SmoothStep(0,1,left/1.65f);
                    if(left>.04f)return;
                }
                advance=advance||!front.isPlaying||left<=1.65f;
                if(advance&&gap>0&&rest==0){
                    front.Stop();front.clip=null;front.volume=0;rest=gap;return;
                }
            }
            else if(state==AudioDataLoadState.Failed){
                if(missing.Add(playing.path))Debug.LogWarning("Score decode failed "+playing.path);
                advance=true;
            }
        }
        if(changed || advance){
            rest=0;
            Cue incoming=default;
            AudioClip clip=null;
            if(sign>=0||desired==MusicScene.Vocal){
                incoming=sign>=0?memories[sign]:changed?voice:song;
                clip=Resources.Load<AudioClip>("Audio/"+incoming.path);
            }else if(sequences.TryGetValue(desired,out var list)){
                next.TryGetValue(desired,out int index);
                for(int i=0;i<list.Length*2;i++){
                    var candidate=list[index];index=(index+1)%list.Length;
                    if(i<list.Length && recent.Contains(candidate.phrase))continue;
                    if(candidate.phrase==playing.phrase && i+1<list.Length*2)continue;
                    if(missing.Contains(candidate.path))continue;
                    clip=Resources.Load<AudioClip>("Audio/"+candidate.path);
                    if(clip!=null){incoming=candidate;break;}
                    missing.Add(candidate.path);Debug.LogWarning("Score missing "+candidate.path);
                }
                next[desired]=index;
            }
            // On an interrupted fade keep the louder voice, not a silent new attack.
            if(front.volume>=back.volume)(front,back)=(back,front);
            backLevel=back.volume;
            front.Stop();front.clip=clip;front.volume=0;
            separate=Mathf.Abs(back.pitch-incoming.pitch)>.01f;
            if(clip!=null){
                recent.Enqueue(incoming.phrase);
                if(recent.Count>3)recent.Dequeue();
                front.pitch=incoming.pitch;
                front.time=incoming.start;
                front.Play();
            }
            playingSign=sign;scene=desired;playing=incoming;fade=0;
            fadeSeconds=changed?2.05f:1.6f;
            if(backLevel<=.001f){separate=false;fadeSeconds=.6f;}
            if(changed && sign>=0){separate=true;fadeSeconds=.55f;}
            if(changed && desired==MusicScene.Vocal && backLevel<=.001f){separate=false;fadeSeconds=.85f;}
        }
        fade=Mathf.Min(1,fade+dt/fadeSeconds);
        float incomingMix=separate?Mathf.InverseLerp(.47f,1,fade):fade;
        float outgoingMix=separate?Mathf.InverseLerp(0,.47f,fade):fade;
        front.volume=master*playing.gain*Mathf.Sin(incomingMix*Mathf.PI*.5f);
        back.volume=backLevel*Mathf.Cos(outgoingMix*Mathf.PI*.5f);
        if(fade>=1&&back.clip!=null){back.Stop();back.clip=null;back.volume=0;}
    }
}
}
