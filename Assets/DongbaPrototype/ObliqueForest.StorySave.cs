using System.Collections;
using UnityEngine;

namespace DongbaPrototype { public partial class ObliqueForest {
    bool storySaveLoading,storySaveTracking;
    int storySavedNode=-1;
    float nextStorySaveObserve;
    public string StoryLoadError {get;private set;}
    public bool StorySaveLoading=>storySaveLoading;
    public void ObserveStoryCheckpoint(){
        if(DongbaLocalSave.IsVerificationRun||storySaveLoading||!StoryModeEnabled||player==null||(XRTrackingControlsCamera&&!XRExperienceReady))return;
        if(Time.unscaledTime<nextStorySaveObserve)return;nextStorySaveObserve=Time.unscaledTime+.5f;
        if(!storySaveTracking){
            // Never replace an existing continuation just because a scene initializes.
            if(DongbaStorySave.Read()!=null)return;
            if(journeyStage==JourneyStage.Hunting)SaveStoryCheckpoint(0);
        }
        if(journeyStage==JourneyStage.RestorationArrival&&storySavedNode!=DongbaStorySave.RestorationNode)SaveStoryCheckpoint(DongbaStorySave.RestorationNode);
    }
    public void BeginNewStorySave(){
        MemoryScroll.StartJournal(0);
        if(openingScroll)openingScroll.ResetOpening();
        storySaveTracking=false;storySavedNode=-1;
        if(SaveStoryCheckpoint(0))MemoryScroll.PersistJournal();
    }
    public bool SaveStoryCheckpoint(int node){
        if(DongbaLocalSave.IsVerificationRun||storySaveLoading||!StoryModeEnabled||node<0||node>=DongbaStorySave.NodeCount)return false;
        var checkpoint=new DongbaStoryCheckpoint{node=node,shownToShu=ShownToShu,
            hasJournal=true,journalMask=MemoryScroll.AtEntrance(node,MemoryScroll.JourneyMask),forestJson=CaptureForestSaveJson(),returningWithSoul=HomewardReelActive&&soulPhase==SoulPhase.Carried,
            reelProgress=JourneyReelProgress,hasForestExit=forestReelExitRecorded,exitZ=forestReelExit.z};
        if(string.IsNullOrEmpty(checkpoint.forestJson))return false;
        bool saved=DongbaStorySave.Record(checkpoint);
        if(saved){storySaveTracking=true;storySavedNode=node;}
        return saved;
    }
    // Safe chapter starts only. This is not an in-flight scene/physics snapshot.
    // PICO calls it after its normal surface-placement flow, keeping the current origin.
    public IEnumerator ResumeStoryChapter(int node=-1,bool completeEarlier=false){
        if(storySaveLoading)yield break;
        StoryLoadError=null;var saved=DongbaStorySave.Read();
        if(node<0){
            if(saved==null&&!DongbaChapterSettings.Exhibition){StoryLoadError=N("No valid story save is available.","没有可用的故事存档。");yield break;}
            node=saved!=null?saved.recentNode:0;
        }
        if(node<0||node>=DongbaStorySave.NodeCount){StoryLoadError=N("That chapter is not available.","这一章节暂不可用。");yield break;}
        if(XRTrackingControlsCamera&&!XRExperienceReady){StoryLoadError=N("Place the forest first.","请先安放森林。");yield break;}
        var checkpoint=saved?.Find(node);
        int previousJournal=MemoryScroll.JourneyMask;
        bool hasSnapshot=checkpoint!=null && checkpoint.hasJournal;
        int journal=MemoryScroll.AtEntrance(node,completeEarlier?127:hasSnapshot?checkpoint.journalMask:
            checkpoint!=null?MemoryScroll.StoredMask:previousJournal);
        bool refreshJournal=completeEarlier && hasSnapshot && (checkpoint.journalMask!=journal || (node==DongbaStorySave.RestorationNode && checkpoint.shownToShu!=31));
        bool enteredChapter=false;
        storySaveLoading=true;
        try{
            // Capture data above before the old host's cleanup resets the live forest.
            var oldHost=reelPortalHost!=null?reelPortalHost:FindFirstObjectByType<ReelPortalHost>();
            if(oldHost!=null){yield return oldHost.LeaveForInterface();Destroy(oldHost.gameObject);reelPortalHost=null;yield return null;}
            StartForestMode(true);
            if(checkpoint==null){
                if(node>0)PrepareRestorationPreview();
                natureMotions.Clear();
                checkpoint=new DongbaStoryCheckpoint{node=node,forestJson=CaptureForestSaveJson(),reelProgress=node<=1?1600:1600+(node-2)*1810,hasForestExit=true,exitZ=0};
                StartForestMode(true);
            }
            if(checkpoint==null||!RestoreForestSaveJson(checkpoint.forestJson)){
                StoryLoadError=N("This chapter's forest could not be restored. Your save was kept.","未能恢复此章节的森林，原存档已保留。");yield break;
            }
            checkpoint=JsonUtility.FromJson<DongbaStoryCheckpoint>(JsonUtility.ToJson(checkpoint));
            checkpoint.hasJournal=true;checkpoint.journalMask=journal;
            MemoryScroll.StartJournal(journal);
            if(openingScroll)openingScroll.ResetOpening();
            if(node==0){
                // Opening snapshot was captured before the survey/first conversation.
                player.position=ForestSpawn;lastDryPosition=Feet;FollowPlayerCamera(100);
            }else{
                fatherIntroActive=false;openingSurveyAge=OpeningSurveySeconds;
                ResetForestSubtitles();storyOpeningState=StoryOpeningState.Captured;
                if(storyFatherRoot!=null)storyFatherRoot.gameObject.SetActive(false);
                if(storyFatherKnifeImage!=null)storyFatherKnifeImage.enabled=false;
                jumpAge=attackAge=-1;axe.gameObject.SetActive(false);body.localPosition=Vector3.zero;
                forestReelExitRecorded=checkpoint.hasForestExit;forestReelExit=new Vector3(35,0,checkpoint.exitZ);
                DongbaStoryBgm.ResetJourney();
                if(node==DongbaStorySave.RestorationNode){
                    DongbaStoryBgm.Recognize();
                    if(completeEarlier)checkpoint.shownToShu=journal&31;
                    ShownToShu=checkpoint.shownToShu&31;
                    journeyStage=JourneyStage.EastJourney;
                    if(checkpoint.returningWithSoul){
                        player.position=new Vector3(JourneyReelStart+checkpoint.reelProgress/JourneyReelPixelsPerUnit,0,0);
                        journeyReelNextDestination=JourneyDestinations.Length;
                        BeginHomewardReel(false,true);
                        ReturnAfterShu();
                        ReceiveFatherSoul();
                    }else BeginRestorationEnding(true,false);
                }else{
                    journeyReelNextDestination=node-1;
                    journeyReelReturnProgress=Mathf.Max(0,checkpoint.reelProgress);
                    journeyReelNextCheckpoint=journeyReelReturnProgress;
                    journeyStage=JourneyStage.ScrollTransition;
                    player.position=new Vector3(JourneyReelStart+journeyReelReturnProgress/JourneyReelPixelsPerUnit,0,0);
                    lastDryPosition=Feet;heading=Vector3.right;facing=1;
                    EnsureAfterCapturePresentation();EnsureEastPaperContinuation();EnsureJourneyReel();
                    eastPaperProgress=1;storyCurtain=0;journeyReelGroup.alpha=1;
                    FollowPlayerCamera(100);
                    reelPortalHost=new GameObject("Reel level handoff / chapter start").AddComponent<ReelPortalHost>();
                    int index=node-1;
                    bool entered=reelPortalHost.Enter(this,DongbaStorySave.Scenes[node],()=>CompleteStoryReelReturn(index));
                    if(!entered){journeyStage=JourneyStage.EastJourney;StoryLoadError=N("The chapter could not open.","未能打开该章节。");yield break;}
                    float deadline=Time.realtimeSinceStartup+45;
                    while(reelPortalHost!=null&&!reelPortalHost.InLevel&&Time.realtimeSinceStartup<deadline)yield return null;
                    if(reelPortalHost==null||!reelPortalHost.InLevel){StoryLoadError=N("The chapter could not finish loading.","章节载入未完成。");yield break;}
                }
            }
            // Only commit once the destination is live. A first direct jump has no
            // existing entry for SelectRecent, so persist the same safe snapshot
            // that was loaded (never the live puzzle or an in-flight transition).
            enteredChapter=true;
            if(!DongbaLocalSave.IsVerificationRun&&!DongbaChapterSettings.Exhibition){
                bool alreadyCurrent=!refreshJournal&&hasSnapshot&&saved!=null&&saved.recentNode==node&&DongbaStorySave.Unlocked(saved,node);
                if(!alreadyCurrent&&!DongbaStorySave.Record(checkpoint)){
                    StoryLoadError=N("Chapter opened, but progress could not be saved.","章节已打开，但未能保存进度。");
                    yield break;
                }
            }
            storySaveTracking=true;storySavedNode=node;
            MemoryScroll.PersistJournal();
        }finally{
            if(!enteredChapter){
                MemoryScroll.StartJournal(previousJournal);
                if(openingScroll)openingScroll.ResetOpening();
            }
            storySaveLoading=false;
        }
    }
    void CompleteStoryReelReturn(int entryIndex){
        journeyReelReturnProgress=JourneyReelProgress;
        journeyReelNextDestination=Mathf.Max(entryIndex,journeyReelNextDestination)+1;
        journeyReelNextCheckpoint=journeyReelReturnProgress+JourneyReelInterludePixels;
        journeyStage=JourneyStage.EastJourney;storyCurtain=0;scrollFadeAge=0;FollowPlayerCamera(100);
    }
}}
