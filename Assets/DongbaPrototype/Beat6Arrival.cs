using System.Collections;
using Ivan.Scroll;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DongbaPrototype {
// Scene-local first sentence; its own StorySequencePlayer owns normal dialogue
// input/skip and movement locking. Never speak during parked additive preload.
[DisallowMultipleComponent, RequireComponent(typeof(StorySequencePlayer))]
public sealed class Beat6Arrival : MonoBehaviour {
    StorySequencePlayer sequence;
    public bool HasStarted => sequence != null && sequence.HasFired;
    public bool HasFinished => HasStarted && !sequence.SequenceRunning;
    IEnumerator Start(){
        sequence=GetComponent<StorySequencePlayer>();
        if(GetComponent<Beat6CameraTransition>()==null)gameObject.AddComponent<Beat6CameraTransition>();
        // All authored players, registries and the dialogue display finish Start first.
        yield return null;
        while(isActiveAndEnabled){
            var host=FindFirstObjectByType<ReelPortalHost>();
            var stage=FindFirstObjectByType<MRPuzzleStage>();
            var dialogue=DialogueDisplay.Instance;
            bool visible=SceneManager.GetActiveScene()==gameObject.scene&&
                (host==null||host.InLevel&&!host.PresentationTransitionActive)&&
                (stage==null||stage.Ready&&(stage.Source==null||stage.Source.XRExperienceReady));
            if(visible&&!DongbaInterface.GameplayBlocked&&!CurrentSceneSkip.Executing&&
                dialogue!=null&&dialogue.gameObject.scene==gameObject.scene&&!dialogue.IsPlaying){
                sequence.Fire();yield break;
            }
            yield return null;
        }
    }
}
}
