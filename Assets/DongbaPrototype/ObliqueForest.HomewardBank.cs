using UnityEngine;
namespace DongbaPrototype { public partial class ObliqueForest {
    // The father gradually fades away during the homeward scroll journey so that
    // Gaolequ re-enters the forest alone.
    float homewardBankFade,homewardBankAge,homewardBankStartX;
    bool homewardBankStarted;
    bool HomewardBankActive=>HomewardReelActive&&homewardPhase>=HomewardPhase.BankInvitation;
    bool HomewardBankLocked=>HomewardBankActive&&homewardPhase!=HomewardPhase.BankWalking;
    float HomewardGroundSpeed=>HomewardBankActive&&homewardPhase==HomewardPhase.BankWalking?2.6f:4f;
    void ResetHomewardBank(){homewardBankFade=homewardBankAge=homewardBankStartX=0;homewardBankStarted=false;}
    void UpdateHomewardBank(float dt){
        if(!HomewardReelActive||homewardLossSpoken||HomewardRevealing||HomewardForestVisible)return;
        if(homewardPhase==HomewardPhase.Walking){
            if(!ManualStoryDialogueActive&&!homewardBankStarted&&homewardProgress>=.22f){
                homewardBankStarted=true;homewardBankStartX=Feet.x;homewardPhase=HomewardPhase.BankInvitation;
                facing=-1;heading=Vector3.left;
                BeginManualStoryDialogue(new[]{"Gaolequ: Father, let's go home."},()=>homewardPhase=HomewardPhase.BankWalking);
            }
            return;
        }
        if(homewardPhase==HomewardPhase.BankWalking){
            // Distance-driven on the scroll: stopping or pausing holds the fade, backtracking cannot undo it.
            homewardBankFade=Mathf.Max(homewardBankFade,Mathf.Clamp01((homewardBankStartX-Feet.x)/16f));
            if(homewardBankFade>=.999f){
                homewardBankFade=1;storyFatherRoot.gameObject.SetActive(false);
                homewardPhase=HomewardPhase.BankLooking;homewardBankAge=0;
                facing=1;heading=Vector3.right; // turn toward the empty place behind him on the scroll
            }
            return;
        }
        if(ManualStoryDialogueActive)return;
        homewardBankAge+=dt;
        if(homewardPhase==HomewardPhase.BankLooking&&homewardBankAge>=1.05f){
            homewardPhase=HomewardPhase.BankQuestion;
            BeginManualStoryDialogue(new[]{"Gaolequ: Father?"},()=>{homewardPhase=HomewardPhase.BankSilence;homewardBankAge=0;});
        }else if(homewardPhase==HomewardPhase.BankSilence&&homewardBankAge>=.85f){
            homewardPhase=HomewardPhase.BankNarration;
            BeginManualStoryDialogue(new[]{"His father's lost soul had never found its way home."},CompleteHomewardBank);
        }
    }
    void ApplyHomewardBankPose(){
        if(storyFatherRoot!=null)storyFatherRoot.gameObject.SetActive(false);
    }
    void CompleteHomewardBank(){
        // Used by both the authored final line and Skip. Never change ecology,
        // player position, forest collision or the later hearth interaction.
        homewardBankStarted=homewardLossSpoken=true;homewardBankFade=1;homewardBankAge=0;
        homewardPhase=HomewardForestVisible?HomewardPhase.ForestWalk:HomewardPhase.Walking;
        facing=-1;heading=Vector3.left;fatherHuntTarget=null;fatherSwingAge=fatherJumpAge=-1;
        storyFatherRoot.gameObject.SetActive(false);storyFatherKnifeImage.enabled=false;
    }
    void SkipHomewardBank(){
        ResetForestSubtitles();
        CompleteHomewardBank();RefreshForestSubtitles();
    }
}}
