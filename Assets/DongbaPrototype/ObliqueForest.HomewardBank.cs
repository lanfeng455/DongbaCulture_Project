using UnityEngine;
namespace DongbaPrototype { public partial class ObliqueForest {
    // The loss is staged in the actual forest, on the dry east bank. The manuscript
    // remains only the journey; no duplicate father or second death is created here.
    float homewardBankFade,homewardBankAge,homewardBankStartX;
    bool homewardBankStarted;
    bool HomewardBankActive=>HomewardReelActive&&homewardPhase>=HomewardPhase.BankInvitation;
    bool HomewardBankLocked=>HomewardBankActive&&homewardPhase!=HomewardPhase.BankWalking;
    float HomewardGroundSpeed=>HomewardBankActive&&homewardPhase==HomewardPhase.BankWalking?1.35f:4f;
    void ResetHomewardBank(){homewardBankFade=homewardBankAge=homewardBankStartX=0;homewardBankStarted=false;}
    void RestoreHomewardFatherToForest(){
        if(homewardOriginalFatherInk!=null)storyFatherImage.sharedMaterial=homewardOriginalFatherInk;
        storyFatherArt.localScale=new Vector3(-Mathf.Abs(homewardOriginalFatherScale.x),homewardOriginalFatherScale.y,homewardOriginalFatherScale.z);
        storyFatherArt.localPosition=Vector3.zero;storyFatherArt.rotation=billboard;
        storyFatherRoot.position=Feet+new Vector3(1.65f,0,-.25f);
        storyFatherRoot.gameObject.SetActive(true);storyFatherImage.color=Color.white;
        fatherAIFacing=-1;fatherHuntTarget=null;fatherSwingAge=fatherJumpAge=-1;
        fatherMotion.Reset();fatherTurn.Snap(-1);storyFatherKnifeImage.enabled=false;
    }
    void UpdateHomewardBank(float dt){
        if(!HomewardForestVisible||homewardLossSpoken)return;
        if(HomewardForestWalk){
            var follow=Feet+Vector3.right*1.65f+Vector3.back*.25f;
            if(Vector3.Distance(storyFatherRoot.position,follow)>.12f)MoveStoryFatherToward(follow,4.25f,dt);
            if(Mathf.Abs(follow.x-storyFatherRoot.position.x)>.08f)fatherAIFacing=follow.x<storyFatherRoot.position.x?-1:1;
            float bank=Feet.x-RiverX(Feet.z);
            if(!homewardBankStarted&&bank<=7.5f&&jumpAge<0){
                homewardBankStarted=true;homewardBankStartX=Feet.x;homewardPhase=HomewardPhase.BankInvitation;
                facing=-1;heading=Vector3.left;
                BeginManualStoryDialogue(new[]{"Gaolequ: Father, let's go home."},()=>homewardPhase=HomewardPhase.BankWalking);
            }
            return;
        }
        if(homewardPhase==HomewardPhase.BankWalking){
            // Distance, not elapsed idle time: letting go of the stick holds the loss.
            homewardBankFade=Mathf.Max(homewardBankFade,Mathf.Clamp01((homewardBankStartX-Feet.x)/3.1f));
            var follow=Feet+Vector3.right*1.65f+Vector3.back*.25f;
            float speed=Mathf.Lerp(1.15f,.12f,Mathf.SmoothStep(0,1,homewardBankFade));
            if(Vector3.Distance(storyFatherRoot.position,follow)>.12f)MoveStoryFatherToward(follow,speed,dt);
            fatherAIFacing=-1;
            if(homewardBankFade>=.999f){
                homewardBankFade=1;storyFatherRoot.gameObject.SetActive(false);
                homewardPhase=HomewardPhase.BankLooking;homewardBankAge=0;
                facing=1;heading=Vector3.right; // turn toward the empty place behind him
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
        if(storyFatherRoot==null)return;
        if(homewardLossSpoken||homewardBankFade>=1){storyFatherRoot.gameObject.SetActive(false);return;}
        storyFatherKnifeImage.enabled=false;storyFatherImage.forceRenderingOff=false;
        storyFatherImage.color=new Color(1,1,1,HomewardFatherAlpha);
        storyFatherImage.sortingOrder=DepthOrder(storyFatherRoot.position.z);
    }
    void CompleteHomewardBank(){
        // Used by both the authored final line and Skip. Never change ecology,
        // player position, forest collision or the later hearth interaction.
        homewardBankStarted=homewardLossSpoken=true;homewardBankFade=1;homewardBankAge=0;
        homewardPhase=HomewardPhase.ForestWalk;fatherHuntTarget=null;fatherSwingAge=fatherJumpAge=-1;
        storyFatherRoot.gameObject.SetActive(false);storyFatherKnifeImage.enabled=false;
    }
    void SkipHomewardBank(){
        ResetForestSubtitles();
        CompleteHomewardBank();RefreshForestSubtitles();
    }
}}
