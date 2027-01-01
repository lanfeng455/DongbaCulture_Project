using UnityEngine;
namespace DongbaPrototype { public partial class ObliqueForest {
    // Keep the first outbound forest boundary, not a later inter-chapter reel position.
    bool forestReelExitRecorded;
    Vector3 forestReelExit;
    const float HomewardRevealDistance=15f;
    float homewardRevealProgress,homewardRevealPage,homewardEntryHeight;
    Vector3 homewardEntryViewport,homewardEntryArtPosition,homewardEntryArtScale;
    bool HomewardRevealing=>HomewardReelActive&&homewardPhase==HomewardPhase.Returning;
    bool HomewardForestWalk=>HomewardReelActive&&homewardPhase==HomewardPhase.ForestWalk;
    bool HomewardForestVisible=>HomewardReelActive&&HomewardForestWalk;
    bool HomewardPaperVisible=>HomewardReelActive&&!HomewardForestVisible;
    float HomewardRevealEase=>Mathf.SmoothStep(0,1,homewardRevealProgress);

    void RememberForestReelExit(){
        if(forestReelExitRecorded||journeyStage!=JourneyStage.EastJourney||Feet.x<35)return;
        forestReelExit=new Vector3(35,0,Feet.z);forestReelExitRecorded=true;
    }
    void BeginHomewardForestReveal(){
        // Rebase only underneath the fully opaque, fixed-scale manuscript. Match the
        // same visible actor before exposing any of the actual original forest.
        homewardEntryViewport=cam.WorldToViewportPoint(body.position);
        homewardEntryHeight=playerImage.sprite.bounds.size.y*Mathf.Abs(body.localScale.y)/(2*cam.orthographicSize);
        homewardEntryArtPosition=body.position;homewardEntryArtScale=body.localScale;
        homewardRevealPage=HomewardScrollPosition;homewardRevealProgress=0;homewardBreaks=0;
        if(!forestReelExitRecorded){forestReelExit=new Vector3(35,0,0);forestReelExitRecorded=true;}
        player.position=forestReelExit;lastDryPosition=Feet;reelLastFeet=Feet;
        homewardPhase=HomewardPhase.Returning;eastPaperProgress=0;RestoreRetreatHiddenRenderers();EnsureStoryHome();
        if(eastPaperContinuation!=null)eastPaperContinuation.SetActive(false);
        storyCurtain=0;storyCurtainImage.color=Color.clear;
        ApplyHomewardReturnCamera();
    }
    void UpdateHomewardForestReturn(){
        if(HomewardRevealing){
            // Actual westward travel controls the transition: stopping holds it,
            // reversing never replays the father's death or resurrects the paper.
            homewardRevealProgress=Mathf.Max(homewardRevealProgress,Mathf.Clamp01((forestReelExit.x-Feet.x)/HomewardRevealDistance));
            if(homewardRevealProgress>=1){
                homewardPhase=HomewardPhase.ForestWalk;RestoreReelPlayer();
                journeyReelGroup.alpha=0;RestoreReelEnvironment();EnsureStoryHome();
                if(storyFatherRoot!=null)storyFatherRoot.gameObject.SetActive(false);
            }
        }
        // The scroll is above this sky, so the forest underneath is dark from the first reveal.
        if(HomewardRevealing || HomewardForestWalk)UpdateHomewardSky();
        if(HomewardForestWalk&&homewardLossSpoken&&(Vector3.Distance(Feet,ForestSpawn)<1.25f||Vector3.Distance(Feet,HearthPosition)<1.25f)&&jumpAge<0){
            bool preview=homewardPreview;BeginRestorationEnding(false,true);restorationPreviewRun=preview;
        }
    }
    Vector3 HomewardNativeCameraPosition(){
        const float zoom=8.5f;
        float width=zoom*cam.aspect,depth=zoom/Mathf.Max(.5f,Mathf.Abs(cam.transform.up.z));
        var center=Feet;center.x=Mathf.Clamp(center.x,-ForestHalfWidth+width,ForestHalfWidth-width);
        center.z=Mathf.Clamp(center.z,-ForestHalfDepth+depth,ForestHalfDepth-depth);
        return center+CameraOffset;
    }
    bool ApplyHomewardReturnCamera(){
        if(!HomewardRevealing||XRTrackingControlsCamera)return false;
        float t=HomewardRevealEase;
        float height=playerImage.sprite.bounds.size.y*Mathf.Abs(reelOriginalPlayerScale.y);
        cam.transform.position=HomewardNativeCameraPosition();cam.orthographicSize=8.5f;
        Vector3 end=cam.WorldToViewportPoint(Feet);
        // The camera, rather than a screen-space puppet, changes the actor's size
        // and framing. The forest has the same projection throughout the reveal.
        cam.orthographicSize=height/(2*Mathf.Max(.001f,Mathf.Lerp(homewardEntryHeight,height/17f,t)));
        Vector3 projected=cam.WorldToViewportPoint(Feet),desired=Vector3.Lerp(homewardEntryViewport,end,t);
        float span=cam.orthographicSize*2;
        cam.transform.position+=cam.transform.right*((projected.x-desired.x)*span*cam.aspect)
            +cam.transform.up*((projected.y-desired.y)*span);
        return true;
    }
    void StyleHomewardReturnPlayer(){
        float t=HomewardRevealEase,blend=1-t;
        reelPlayerInk.SetFloat("_Blend",blend);playerImage.sharedMaterial=reelPlayerInk;
        playerImage.sortingOrder=k_reelActorSortingOrder;
        float distance=Vector3.Distance(Feet,reelLastFeet);reelLastFeet=Feet;reelStepPhase+=distance*2.8f;
        reelWalkWeight=Mathf.Lerp(reelWalkWeight,distance>.001f?1:0,1-Mathf.Exp(-Time.deltaTime*8));
        float lift=Mathf.Abs(Mathf.Sin(reelStepPhase))*.018f*reelWalkWeight;
        float roll=Mathf.Sin(reelStepPhase)*1.25f*reelWalkWeight*blend;
        if(XRTrackingControlsCamera){
            // Only the actor moves into the existing tabletop. Never move tracked eyes.
            body.position=Vector3.Lerp(homewardEntryArtPosition,Feet,t)+Vector3.up*lift;
            body.localScale=Vector3.Lerp(homewardEntryArtScale,reelOriginalPlayerScale,t);
            body.rotation=Quaternion.Slerp(Quaternion.identity,billboard,t)*Quaternion.Euler(0,0,roll);
        }else{
            body.position=Feet+cam.transform.up*lift;body.localScale=reelOriginalPlayerScale;
            body.rotation=billboard*Quaternion.Euler(0,0,roll);
        }
    }
}}
