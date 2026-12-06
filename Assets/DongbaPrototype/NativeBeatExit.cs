using System;
using System.Collections.Generic;
using Ivan.Diorama;
using Ivan.Puzzle;
using Ivan.Scroll;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace DongbaPrototype {
// Beat3 continues inside its chapter; Beat4/6 require a deliberate walk out after their endings.
public sealed class NativeBeatExit:MonoBehaviour {
    static readonly List<NativeBeatExit> gates=new();
    DioramaPlayerController actor;Beat3Puzzle fox;Beat4Puzzle feeding;StorySequencePlayer ending;FadeOutGroup fog;
    StorySequencePlayer[] sequences;float exitX,lastX;bool configured;
    CanvasGroup hint;Text hintText;
    public bool Ready {get;private set;} public bool HasExited {get;private set;}
    public float ExitX=>exitX;
    public event Action ExitReached;
    public static NativeBeatExit Attach(Scene scene){
        bool third=scene.name=="Beat_3 Fox 1",fourth=scene.name=="Beat_4 Bear and Pig",sixth=scene.name=="Beat_6 Bird God";
        if(!third&&!fourth&&!sixth)return null;
        foreach(var root in scene.GetRootGameObjects()){
            var actor=root.GetComponentInChildren<DioramaPlayerController>(true);if(actor==null)continue;
            var gate=actor.GetComponent<NativeBeatExit>();if(gate==null)gate=actor.gameObject.AddComponent<NativeBeatExit>();
            if(gate.configured)return gate;gate.configured=true;gate.actor=actor;gate.exitX=third?-48f:fourth?108f:106f;gate.lastX=actor.transform.position.x;
            var list=new List<StorySequencePlayer>();
            foreach(var node in scene.GetRootGameObjects()){
                list.AddRange(node.GetComponentsInChildren<StorySequencePlayer>(true));
                if(gate.fox==null)gate.fox=node.GetComponentInChildren<Beat3Puzzle>(true);
                if(gate.feeding==null)gate.feeding=node.GetComponentInChildren<Beat4Puzzle>(true);
                if(gate.fog==null)gate.fog=node.GetComponentInChildren<FadeOutGroup>(true);
            }
            gate.sequences=list.ToArray();
            foreach(var seq in gate.sequences)if(seq.name==(third?"StorySequencePlayer 完成剧情":"Beat 6 Fog Cleared"))gate.ending=seq;
            foreach(var node in scene.GetRootGameObjects())foreach(var s in node.GetComponentsInChildren<ScrollPlayDirector>(true))s.DisableAutomaticCompletionWalk();
            if(!third)gate.CreateGuidance();
            return gate;
        }return null;
    }
    void CreateGuidance(){
        var go=new GameObject("Continue east clue",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(CanvasGroup));go.transform.SetParent(transform,false);
        var c=go.GetComponent<Canvas>();c.renderMode=RenderMode.ScreenSpaceOverlay;c.sortingOrder=80;
        var scaler=go.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
        hint=go.GetComponent<CanvasGroup>();hint.alpha=0;hint.blocksRaycasts=false;hint.interactable=false;
        var card=DongbaUIStyle.Rect("Road ahead",go.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(30,-26),new Vector2(374,96));DongbaUIStyle.Plate(card,new Color(1,1,1,.88f));
        hintText=DongbaUIStyle.Label("Continue east",card,"",new Vector2(20,-20),new Vector2(334,58),24);
        // Unified DongbaPuzzleObjectiveHUD renders this exit guidance in the shared bookmark card.
        card.gameObject.SetActive(false);
    }
    void OnEnable(){if(!gates.Contains(this))gates.Add(this);}void OnDisable(){gates.Remove(this);}
    public static bool Blocks(Scene scene,Vector3 p,float radius){foreach(var gate in gates)if(gate.configured&&gate.gameObject.scene==scene&&!gate.Ready&&p.x>gate.exitX-radius)return true;return false;}
    void Update(){
        if(!configured||actor==null||HasExited)return;
        bool talking=DialogueDisplay.Instance!=null&&DialogueDisplay.Instance.IsPlaying;
        bool running=false;foreach(var seq in sequences)if(seq!=null&&seq.SequenceRunning)running=true;
        bool finished=feeding!=null?feeding.IsJourneyCompleted:ending!=null&&ending.HasFired&&(fox!=null?fox.IsCompleted:fog!=null&&fog.HasFinished);
        float x=actor.transform.position.x;
        if(!Ready&&finished&&!running&&!talking){
            Ready=true;actor.CameraHandoff=false;
            // Never finish on the same frame as a final scripted move or reward pickup.
            if(fox==null)exitX=Mathf.Max(exitX,x+10f);
        }
        if(hint!=null){
            bool show=Ready&&!running&&!talking&&!actor.CinematicActive&&!DongbaInterface.GameplayBlocked;
            hint.alpha=Mathf.MoveTowards(hint.alpha,show?1:0,Time.unscaledDeltaTime*7);
            hintText.text=DongbaInterface.Choose("Follow the path east to its end.","继续向东，走到道路尽头。");
        }
        bool walkedOut=actor.IsWalkingEastManually&&x>lastX+.001f&&x>=exitX&&Mathf.Abs(actor.transform.position.z)<9f;
        lastX=x;
        if(Ready&&!running&&!talking&&!actor.CinematicActive&&(fox!=null||walkedOut)){HasExited=true;if(hint!=null)hint.alpha=0;ExitReached?.Invoke();}
    }
}}
