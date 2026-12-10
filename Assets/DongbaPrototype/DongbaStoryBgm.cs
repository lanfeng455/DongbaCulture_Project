using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DongbaPrototype {
internal enum MusicScene {
    Silence, Woods, Decline, Bloom, Hunt, Shu, Loss, Scroll, Snakes, Fox, Nuts,
    Hills, Bird, Rescue, Return, Finale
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
        if(instance.forest!=forest)instance.next.Clear();
        instance.forest=forest;
        return instance;
    }

    // Match the measured levels of the supplied cuts (-16 to -10.6 dB RMS)
    // to the quieter forest interludes (-17 dB). Preserve dynamics within a cut.
    readonly struct Cue {
        public readonly string path;
        public readonly float gain,pitch;
        public Cue(string path,float gain,int semitones=0){
            this.path=path;this.gain=gain;pitch=Mathf.Pow(2,semitones/12f);
        }
    }
    static readonly Cue intro=new("StoryBgm/shu_intro",.84f),
        prelude=new("StoryBgm/shu_prelude",.65f),verse=new("StoryBgm/shu_verse",.65f),
        bridge=new("StoryBgm/shu_bridge",.64f),chorus=new("StoryBgm/shu_chorus",.64f),
        peak=new("StoryBgm/shu_chorus_climax",.51f),ending=new("StoryBgm/shu_ending",.69f),
        shortSuite=new("StoryBgm/shu_condensed",.84f),suite=new("StoryBgm/shu_full",.65f),
        wood=new("ForestBgm/forest_bgm_main",.78f),
        dim=new("ForestBgm/forest_bgm_decline",.60f,-2),
        air=new("ForestBgm/forest_bgm_flourish",.80f,2);
    // Only the isolated, wordless forest interludes change key. Their slight
    // tempo shift is intentional. Never overlap a transposition with a melody.
    static readonly Dictionary<MusicScene,Cue[]> sequences=new(){
        [MusicScene.Woods]=new[]{intro,prelude,wood,verse,bridge,wood,shortSuite},
        [MusicScene.Decline]=new[]{dim,intro,wood,bridge},
        [MusicScene.Bloom]=new[]{chorus,air,verse,peak,wood,suite},
        [MusicScene.Hunt]=new[]{bridge,chorus,verse},
        [MusicScene.Shu]=new[]{prelude,dim,bridge},
        [MusicScene.Loss]=new[]{dim,wood,intro},
        [MusicScene.Scroll]=new[]{verse,wood,prelude,bridge},
        [MusicScene.Snakes]=new[]{bridge,wood,prelude,verse,dim},
        [MusicScene.Fox]=new[]{verse,wood,intro,prelude},
        [MusicScene.Nuts]=new[]{chorus,wood,bridge,verse},
        [MusicScene.Hills]=new[]{shortSuite,wood,prelude,verse},
        [MusicScene.Bird]=new[]{peak,air,verse,chorus},
        [MusicScene.Rescue]=new[]{intro,prelude,wood},
        [MusicScene.Return]=new[]{ending,wood,verse},
        [MusicScene.Finale]=new[]{peak,ending,air,suite}
    };
    readonly Dictionary<MusicScene,int> next=new();
    readonly HashSet<string> missing=new();
    ObliqueForest forest;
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
            case "Title":return MusicScene.Silence;
            default:return fallback;
        }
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
            if(scene!=MusicScene.Silence||front.clip!=null||back.clip!=null)StopBoth();
            return;
        }
        if(AudioListener.pause)return;
        var active=SceneManager.GetActiveScene();
        if(active!=activeScene){activeScene=active;activeName=active.name;}
        MusicScene desired=RescueFatherCutscene.IsPlaying?MusicScene.Rescue:Resolve(activeName,forest.ForestMusic());
        var display=DialogueDisplay.Instance;
        float duck=forest.MusicDucking;
        if(display!=null&&(display.IsPlaying||display.AcceptsManualAdvance))duck=Mathf.Min(duck,.67f);
        if(DongbaInterface.GameplayBlocked)duck*=.5f;
#if UNITY_STANDALONE_WIN
        if(audition.HasValue){desired=audition.Value;duck=1;}
#endif
        float presence=desired==MusicScene.Loss?.44f:desired==MusicScene.Decline?.68f:1;
        float dt=Mathf.Min(.15f,Time.unscaledDeltaTime);
        master=Mathf.Lerp(master,forest.ForestBgmVolume*duck*presence,1-Mathf.Exp(-dt*(duck<.9f?7:2)));
        Tick(desired,dt);
    }

    void StopBoth(){
        front.Stop();back.Stop();front.clip=back.clip=null;
        front.volume=back.volume=master=0;scene=MusicScene.Silence;fade=1;playing=default;
    }

    void Tick(MusicScene desired,float dt){
        bool changed=desired!=scene;
        // Web Audio decodes asynchronously. Play() queues the start. While it
        // loads, do not query duration or treat isPlaying=false as a finished cut.
        bool advance=false;
        if(!changed && desired!=MusicScene.Silence && fade>=1 && front.clip!=null){
            var state=front.clip.loadState;
            if(state==AudioDataLoadState.Loaded)
                advance=!front.isPlaying || front.clip.length-front.time<=1.65f*playing.pitch;
            else if(state==AudioDataLoadState.Failed){
                if(missing.Add(playing.path))Debug.LogWarning("Score decode failed "+playing.path);
                advance=true;
            }
        }
        if(changed || advance){
            if(changed && desired!=MusicScene.Scroll && desired!=MusicScene.Woods)next[desired]=0;
            Cue incoming=default;
            AudioClip clip=null;
            if(sequences.TryGetValue(desired,out var list)){
                next.TryGetValue(desired,out int index);
                for(int i=0;i<list.Length;i++){
                    var candidate=list[index];index=(index+1)%list.Length;
                    if(candidate.path==playing.path && i+1<list.Length)continue;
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
            if(clip!=null){front.pitch=incoming.pitch;front.Play();}
            scene=desired;playing=incoming;fade=0;
            fadeSeconds=changed?2.05f:1.6f;
            if(backLevel<=.001f){separate=false;fadeSeconds=.6f;}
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
