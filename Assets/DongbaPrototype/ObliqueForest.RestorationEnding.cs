using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace DongbaPrototype {public partial class ObliqueForest {
    readonly List<Being> restorationStumps=new List<Being>();
    readonly HashSet<Being> restorationReplanted=new HashSet<Being>();
    float restorationAge,restorationWildlifeAt;Vector3 restorationClearing;int restorationSeeded;
    bool restorationSeamlessArrival;bool restorationHomeHold;bool restorationSurveySpoken;float restorationSurveyAge;int restorationStartingBalance;bool restorationPreviewRun;
    public bool IsRestorationPreviewRun=>restorationPreviewRun;
    int RestorationLivingReplants {get {int n=0;foreach(var t in restorationStumps)if(t.health>0)n++;return n;}}
    int RestorationGrownReplants {get {int n=0;foreach(var t in restorationStumps)if(t.health>0&&t.targetScale>=.85f&&t.art.localScale.y>=t.initialScale.y*.84f)n++;return n;}}
    bool AtRestorationHome=>Vector3.Distance(Feet,ForestSpawn)<=6f;
    bool RestorationReadyToClose=>RestorationLivingReplants>=RestorationRequiredReplants&&RestorationGrownReplants>=RestorationRequiredReplants&&Balance>=FlourishThreshold&&ecologyVisual>.95f;
    int RestorationRequiredReplants=>Mathf.Min(2,restorationStumps.Count);
    string restorationReturnCheck="not requested";
    bool IsRestorationEnding=>StoryModeEnabled&&(journeyStage==JourneyStage.RestorationArrival||journeyStage==JourneyStage.RestorationOffering||journeyStage==JourneyStage.RestorationPlay||journeyStage==JourneyStage.RestorationComplete);
    bool RestorationArrivalLocked=>StoryModeEnabled&&journeyStage==JourneyStage.RestorationArrival;
    public event Action ForestRestorationCompleted;
    void ResetRestorationEnding(bool keepSky=false){ResetRestorationOffering();ResetRestorationPollution(keepSky);restorationSeamlessArrival=false;ResetRestorationWildlife();restorationPreviewRun=false;restorationStartingBalance=0;restorationStumps.Clear();restorationReplanted.Clear();restorationAge=0;restorationSeeded=0;restorationHomeHold=false;restorationSurveySpoken=false;restorationSurveyAge=0;}
    // Call after the final rescue sequence has returned control to the forest scene.
    // This deliberately does not reset the player's earlier ecological damage.
    public void BeginRestorationEnding(bool showArrivalNarration=true,bool seamlessArrival=false){
        if(IsRestorationEnding)return;
        StoryModeEnabled=true;if(storyFatherRoot==null)CreateStoryFather();ResetJourneyReel();ResetForestSubtitles();ResetAfterCapture();ResetNarrativePreview();ResetRestorationEnding(seamlessArrival);EnsureAfterCapturePresentation();EnsureStoryHome();
        fatherIntroActive=false;fatherHuntTarget=null;fatherSwingAge=-1;fatherJumpAge=-1;storyOpeningState=StoryOpeningState.Off;
        if(storyFatherRoot!=null)storyFatherRoot.gameObject.SetActive(false);if(storyFatherKnifeImage!=null)storyFatherKnifeImage.enabled=false;
        if(storyShu!=null)storyShu.gameObject.SetActive(false);if(storyBoar!=null)storyBoar.root.gameObject.SetActive(false);if(droppedKnife!=null)droppedKnife.gameObject.SetActive(false);
        Being closest=null;float distance=float.MaxValue;
        foreach(var tree in plants)if(tree.tree&&tree.health<=0){restorationStumps.Add(tree);float d=Vector3.Distance(tree.home,ForestSpawn);if(d<distance){distance=d;closest=tree;}}
        restorationClearing=closest!=null?closest.home:ForestSpawn+Vector3.left*4;
        Vector3 arrival=ForestSpawn;
        // Return to the same hearth composition as the opening, with the father absent.
        arrival=ForestSpawn;restorationStartingBalance=Balance;endingAcknowledged=false;
        foreach(var animal in animals){animal.angry=false;animal.fleeing=false;animal.proximityFleeUntil=0;EndAnimalVisit(animal);}
        // Ecological departures and all permanent care/growth/death records remain intact.
        if(!seamlessArrival)player.position=arrival;lastDryPosition=Feet;jumpAge=attackAge=-1;axe.gameObject.SetActive(false);body.localPosition=Vector3.zero;playerImage.forceRenderingOff=false;
        facing=-1;heading=Vector3.right*facing;journeyStage=JourneyStage.RestorationArrival;restorationWildlifeAt=clock+5;notice="";noticeTime=0;
        soulPhase=SoulPhase.Carried;
        restorationHomeHold=true;
        restorationSeamlessArrival=seamlessArrival;restorationAge=seamlessArrival?1.2f:0;
        storyCurtain=seamlessArrival?0:1;storyCurtainImage.color=new Color(.045f,.035f,.025f,storyCurtain);if(!seamlessArrival)FollowPlayerCamera(100);
        {
            EnsureForestSubtitles();forestSubtitleAdvance.transform.SetAsLastSibling();
            if(showArrivalNarration)BeginManualStoryDialogue(new[]{RestorationArrivalLines[0]});
        }
        BeginRestorationPollution();
        if(!storySaveLoading&&!restorationPreviewRun)SaveStoryCheckpoint(DongbaStorySave.RestorationNode);
    }
    bool UpdateRestorationEnding(float dt){
        if(!IsRestorationEnding)return false;
        TickRestorationPollution(dt);
        // 延迟排队的锁玩家评论（放下斧头后的独白 / 首次补种、喂养、闪电后的评价）
        if(restorationCommentAt>=0f&&clock>=restorationCommentAt){
            var commentLines=restorationCommentLines;
            restorationCommentAt=-1f;restorationCommentLines=null;
            if(commentLines!=null&&journeyStage==JourneyStage.RestorationPlay&&narrativeBeat==NarrativeBeat.None)BeginManualStoryDialogue(commentLines);
        }
        if(RestorationOfferingActive){UpdateRestorationOffering(dt);return true;}
        if(journeyStage==JourneyStage.RestorationArrival){
            if(!restorationSeamlessArrival&&storyCurtain>0){
                restorationAge+=dt;
                storyCurtain=1-Mathf.SmoothStep(0,1,restorationAge/1.2f);
                storyCurtainImage.color=new Color(.045f,.035f,.025f,storyCurtain);
                storyCurtainImage.transform.SetAsLastSibling();
                return true;
            }
            storyCurtain=0;storyCurtainImage.color=Color.clear;
            // Wait for any opening arrival narration line to finish before starting the silent home hold & survey pan.
            if(ManualStoryDialogueActive)return true;
            restorationAge+=dt;
            float holdEnd=restorationSeamlessArrival?2.8f:3.0f;
            if(restorationAge>=holdEnd){restorationHomeHold=false;restorationSurveyAge+=dt;}
            if(!restorationSurveySpoken&&restorationSurveyAge>=1.45f){
                restorationSurveySpoken=true;
                facing=restorationClearing.x<Feet.x?-1:1;heading=Vector3.right*facing;
                var lines=new[]{RestorationArrivalLines[1],RestorationArrivalLines[2]};
                BeginManualStoryDialogue(lines,()=>journeyStage=JourneyStage.RestorationOffering);
            }
            return true;
        }
        int grown=RestorationGrownReplants;
        foreach(var tree in restorationStumps)if(tree.health>0)restorationReplanted.Add(tree);
        if(clock>=restorationWildlifeAt){restorationWildlifeAt=clock+(TryRestoreWildlife(grown)?(RestorationFinaleActive?3.5f:12):3);}
        if(journeyStage==JourneyStage.RestorationPlay&&RestorationReadyToClose&&AtRestorationHome){
            journeyStage=JourneyStage.RestorationComplete;BeginNarrativeClosing();ForestRestorationCompleted?.Invoke();
        }
        return true;
    }
    bool TryRestoreWildlife(int grown)=>TryRestoreEndingWildlife(grown);
    string RestorationObjective(){
        string key=XRTrackingControlsCamera?N("R trigger","右扳机"):"E";
        if(RestorationOfferingActive){
            if(restorationAxePlacing)return N("Laying down the axe","放下斧头");
            if(soulPhase!=SoulPhase.Carried&&!HearthAxeReady)return N("Father is home","阿爹到家了");
            string action=NeedsSoulBurial?N("Lay Father's soul to rest","安放父亲的魂魄"):N("Lay down the axe","放下斧头");
            return NearRestorationHearth ? N($"{key}  {action}\nBeside the hearth",$"{key}  {action}\n{(NeedsSoulBurial?"让阿爹在屋里安歇。":"把斧头留在火塘旁。")}")
                : N($"Return to the hearth\n{action} beside the fire.",$"回到火塘旁\n靠近火塘，{action}。");
        }
        if(journeyStage==JourneyStage.RestorationArrival)return N("Back to the clearing","重返林地");
        if(AtRestorationHome&&(narrativeBeat==NarrativeBeat.AwaitWildlife||
            (journeyStage==JourneyStage.RestorationPlay&&RestorationReadyToClose)))
            return N("Wait at home\nStay by the hearth for a little while.","在家等候\n在火塘旁陪阿爹一会儿。");
        if(narrativeBeat==NarrativeBeat.AwaitWildlife)return N("Return to the hearth\nFather is waiting for you.","回到火塘旁\n阿爹还在等你。");
        if(journeyStage==JourneyStage.RestorationComplete)return N("Life is returning\nStay a while. The forest is still growing.","生命归来\n再停一会儿，林子还在生长。");
        if(RestorationReadyToClose)return N("Return to the hearth\nShow Father how the forest has grown.","回到火塘旁\n让阿爹看看，林子又绿了。");
        int replanted=RestorationLivingReplants,grown=RestorationGrownReplants,required=RestorationRequiredReplants;
        if(replanted<required)return N($"Bring the trees back  {replanted}/{required}\n{key}  Replant the old stumps.",$"让树重新长起来  {replanted}/{required}\n{key}  在原来的树桩旁补种。");
        if(grown<required)return N($"New trees are growing  {grown}/{required}\nKeep tending the surrounding life.",$"新树正在生长  {grown}/{required}\n也去照料周围的草木和动物吧。");
        int progress=Mathf.FloorToInt(Mathf.InverseLerp(restorationStartingBalance,FlourishThreshold,Balance)*100);
        return N($"The clearing recovers  {progress}%\n{key}  Tend trees; feed young animals to adulthood.",$"林地渐渐恢复  {progress}%\n{key}  照料树木，将幼兽喂养长大。");
    }
    void PrepareRestorationPreview(){
        SetStoryModeEnabled(true);RestartRun();fatherIntroActive=false;
          // Direct chapter starts synthesize the post-hunt forest without replaying the axe pickup.
          openingAxeTaken=true;
          void FinishHunt(Being target){
              int hits=target.health;
              for(int i=0;i<hits;i++)ApplyEcologyHit(target);
              if(target.health>0)Debug.LogError("Could not prepare the post-hunt forest");
          }
        var trees=new List<Being>();foreach(var tree in plants)if(tree.tree&&tree.home.x<RiverX(tree.home.z)-3)trees.Add(tree);
        trees.Sort((a,b)=>Vector3.Distance(a.home,ForestSpawn).CompareTo(Vector3.Distance(b.home,ForestSpawn)));
        for(int i=0;i<Mathf.Min(8,trees.Count);i++){FinishHunt(trees[i]);trees[i].fall=1;}
        int killed=0;foreach(var a in animals)if(killed<2){FinishHunt(a);a.root.gameObject.SetActive(false);killed++;}
        ecologyVisual=-1;greenHeight=0;greenVelocity=0;UpdateFlourish(0);BeginRestorationEnding();restorationPreviewRun=true;
        // Preview bootstrap only: place already-departed animals outside the first shot.
        // Actual story entry never removes animals on screen; existing migration still handles it.
        foreach(var animal in animals)if(animal.health>0&&!AnimalOutsideViewAt(animal,animal.root.position)){
            for(int seed=0;seed<160;seed++){
                var point=new Vector3((seed%2==0?-1:1)*(ForestHalfWidth-3),0,Mathf.Lerp(-ForestHalfDepth+3,ForestHalfDepth-3,(seed/2%80)/79f));
                if(ClearAnimalStep(point,animal)&&AnimalOutsideViewAt(animal,point)){EndAnimalVisit(animal);animal.root.position=point;animal.migrationState=2;animal.root.gameObject.SetActive(false);break;}
            }
        }
    }
    IEnumerator PreviewRestorationEnding(){yield return new WaitForSeconds(1);PrepareRestorationPreview();}
}}
