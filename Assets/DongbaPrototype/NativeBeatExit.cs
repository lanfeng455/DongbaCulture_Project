using System;
using System.Collections.Generic;
using Ivan.Diorama;
using Ivan.Puzzle;
using Ivan.Scroll;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace DongbaPrototype {
// Adapts authored level endings to the continuous reel, without manufacturing puzzle completion.
public sealed class NativeBeatExit:MonoBehaviour {
    static readonly List<NativeBeatExit> gates=new();
    DioramaPlayerController actor;Beat3Puzzle fox;StorySequencePlayer ending;FadeOutGroup fog;
    StorySequencePlayer[] sequences;float exitX;bool configured;
    public bool Ready {get;private set;} public bool HasExited {get;private set;}
    public event Action ExitReached;
    public static NativeBeatExit Attach(Scene scene){
        bool third=scene.name=="Beat_3 Fox 1",sixth=scene.name=="Beat_6 Bird God";
        if(!third&&!sixth)return null;
        foreach(var root in scene.GetRootGameObjects()){
            var actor=root.GetComponentInChildren<DioramaPlayerController>(true);if(actor==null)continue;
            var gate=actor.GetComponent<NativeBeatExit>();if(gate==null)gate=actor.gameObject.AddComponent<NativeBeatExit>();
            if(gate.configured)return gate;gate.configured=true;gate.actor=actor;gate.exitX=third?-48f:90f;
            var list=new List<StorySequencePlayer>();
            foreach(var node in scene.GetRootGameObjects()){
                list.AddRange(node.GetComponentsInChildren<StorySequencePlayer>(true));
                if(gate.fox==null)gate.fox=node.GetComponentInChildren<Beat3Puzzle>(true);
                if(gate.fog==null)gate.fog=node.GetComponentInChildren<FadeOutGroup>(true);
            }
            gate.sequences=list.ToArray();
            foreach(var seq in gate.sequences)if(seq.name==(third?"StorySequencePlayer 完成剧情":"Beat 6 Fog Cleared"))gate.ending=seq;
            foreach(var node in scene.GetRootGameObjects())foreach(var s in node.GetComponentsInChildren<ScrollPlayDirector>(true))s.DisableAutomaticCompletionWalk();
            return gate;
        }return null;
    }
    void OnEnable(){if(!gates.Contains(this))gates.Add(this);}void OnDisable(){gates.Remove(this);}
    public static bool Blocks(Scene scene,Vector3 p,float radius){foreach(var gate in gates)if(gate.configured&&gate.gameObject.scene==scene&&!gate.Ready&&p.x>gate.exitX-radius)return true;return false;}
    void Update(){
        if(!configured||actor==null||HasExited)return;
        bool talking=DialogueDisplay.Instance!=null&&DialogueDisplay.Instance.IsPlaying;
        bool running=false;foreach(var seq in sequences)if(seq!=null&&seq.SequenceRunning)running=true;
        if(!Ready&&ending!=null&&ending.HasFired&&!running&&!talking&&
           (fox!=null?fox.IsCompleted:fog!=null&&fog.HasFinished)){
            Ready=true;actor.CameraHandoff=false;
        }
        if(Ready&&!running&&!talking&&!actor.CinematicActive&&actor.transform.position.x>=exitX){HasExited=true;ExitReached?.Invoke();}
    }
}}
