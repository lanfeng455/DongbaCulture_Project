using System;
using UnityEngine;
using Ivan.Diorama;
namespace Ivan.Scroll {
// Installed only by regression fixtures; observes actual staging commands and speech.
public sealed class FoxBlockingProbe:MonoBehaviour {
    StageActor fox;DioramaPlayerController actor;DialogueDisplay dialogue;
    bool moved,questionSeen,lookedLeft,foxOnLeft;float clearance=float.PositiveInfinity,frontReach;
    public static FoxBlockingProbe Begin(DioramaPlayerController player){var probe=player.gameObject.AddComponent<FoxBlockingProbe>();probe.actor=player;probe.fox=StageActorRegistry.Find("Fox");probe.dialogue=DialogueDisplay.Instance;if(probe.dialogue!=null)probe.dialogue.LibraryLineCompleted+=probe.LineCompleted;return probe;}
    void Update(){if(fox==null||!fox.IsCirclingPlayer)return;moved=true;var delta=fox.DetourFoot-fox.LastDetourCentre;clearance=Mathf.Min(clearance,new Vector2(delta.x,delta.z).magnitude);frontReach=Mathf.Max(frontReach,-delta.z);}
    void LineCompleted(DialogueLibrarySO library,int index){
        if(dialogue==null||library!=dialogue.Library||index!=24)return;
        questionSeen=true;foxOnLeft=fox!=null&&!fox.IsCirclingPlayer&&fox.DetourFoot.x<actor.transform.position.x-2;
        var field=typeof(DioramaPlayerController).GetField("m_stageFacing",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);lookedLeft=field!=null&&(int)field.GetValue(actor)==-1;
    }
    public void Report(Action<bool,string> check){check(moved&&frontReach>2,"Fox walks an actual ground-plane arc in front of Gaolequ");check(clearance>2,"Fox arc preserves clearance and never crosses Gaolequ");check(questionSeen&&foxOnLeft&&lookedLeft,"Fox reaches left; Gaolequ turns left before asking who she is");}
    void OnDestroy(){if(dialogue!=null)dialogue.LibraryLineCompleted-=LineCompleted;}
}}
