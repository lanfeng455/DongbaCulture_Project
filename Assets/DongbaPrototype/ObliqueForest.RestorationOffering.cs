using UnityEngine;
namespace DongbaPrototype { public partial class ObliqueForest {
    Transform restorationRestingAxe;
    Vector3 restorationAxeFrom,restorationAxeTo;
    float restorationAxeAge;
    bool restorationAxePlaced,restorationAxePlacing;
    bool openingAxeTaken;
    float pickupAge=-1;
    internal bool NeedsOpeningAxe=>StoryModeEnabled&&journeyStage==JourneyStage.Hunting&&!openingAxeTaken;
    bool PickingUpAxe=>NeedsOpeningAxe&&pickupAge>=0;
    void TakeOpeningAxe(){
        if(!NearRestorationHearth||PickingUpAxe||fatherIntroActive||ManualStoryDialogueActive||restorationRestingAxe==null)return;
        facing=HearthPosition.x<Feet.x?-1:1;
        heading=Vector3.right*facing;
        CompletePlayerTurnForAttack();
        playerMotion.Care();
        pickupAge=0;
    }
    void TickOpeningAxe(float dt){
        if(!NeedsOpeningAxe){
            if(!restorationAxePlaced&&!restorationAxePlacing&&restorationRestingAxe!=null){
                Destroy(restorationRestingAxe.gameObject);
                restorationRestingAxe=null;
            }
            return;
        }
        if(restorationRestingAxe==null)CreateHearthAxe();
        float t=0;
        if(PickingUpAxe){
            pickupAge+=dt;
            t=Mathf.SmoothStep(0,1,pickupAge/.52f);
        }
        restorationRestingAxe.position=Vector3.Lerp(restorationAxeTo,hand.position,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.14f);
        restorationRestingAxe.rotation=billboard*Quaternion.Euler(0,0,Mathf.Lerp(-48,-10,t));
        if(t<1)return;
        PlayForestSfx("wood_0",Feet,.45f);
        Destroy(restorationRestingAxe.gameObject);
        restorationRestingAxe=null;
        openingAxeTaken=true;
        pickupAge=-1;
    }
    bool RestorationOfferingActive=>StoryModeEnabled&&journeyStage==JourneyStage.RestorationOffering;
    bool RestorationAxePlacing=>RestorationOfferingActive&&(restorationAxePlacing||soulPhase==SoulPhase.Settling);
    bool NearRestorationHearth=>jumpAge<0&&(Vector3.Distance(Feet,HearthPosition)<2.25f||(RestorationOfferingActive&&Vector3.Distance(Feet,ForestSpawn)<1.25f));
    void ResetRestorationOffering(){
        ClearSoul();
        openingAxeTaken=false;pickupAge=-1;
        restorationAxePlaced=restorationAxePlacing=false;restorationAxeAge=0;
        if(restorationRestingAxe!=null)Destroy(restorationRestingAxe.gameObject);
        restorationRestingAxe=null;
    }
    // Dialogue ends before its paper finishes fading. Wait for the actual panel to close.
    bool HearthSubtitleVisible=>forestSubtitles!=null&&forestSubtitles.SubtitlePanel!=null&&forestSubtitles.SubtitlePanel.gameObject.activeInHierarchy;
    bool HearthAxeReady=>soulPhase==SoulPhase.Resting&&Time.frameCount>soulReleaseFrame&&!HearthSubtitleVisible;
    bool TryPlaceRestorationAxe(){
        if(!RestorationOfferingActive)return false;
        if(restorationAxePlacing||restorationAxePlaced||ManualStoryDialogueActive||!NearRestorationHearth)return true;
        if(soulPhase==SoulPhase.Carried){
            BeginSoulBurial();
            return true;
        }
        if(!HearthAxeReady)return true;
        // This exact E / X press is the decision. Dialogue skipping never calls it.
        facing=HearthPosition.x<Feet.x?-1:1;heading=Vector3.right*facing;
        CompletePlayerTurnForAttack();attackAge=-1;axe.gameObject.SetActive(false);
        playerMotion.Care();restorationAxePlacing=true;restorationAxeAge=0;
        restorationAxeFrom=hand.position;
        CreateHearthAxe();
        restorationRestingAxe.position=restorationAxeFrom;
        return true;
    }
    void CreateHearthAxe(){
        restorationAxeTo=HearthPosition+new Vector3(.65f,.035f,-.35f);
        // Keep the validated grip pivot while the prop leaves the hand.
        var sourceSprite=axe.GetComponent<SpriteRenderer>().sprite;
        restorationRestingAxe=Billboard("Axe laid beside the hearth",null,sourceSprite,.78f);
        var bounds=sourceSprite.bounds;float bottom=float.PositiveInfinity;
        var restRotation=(XRTrackingControlsCamera?Quaternion.identity:billboard)*Quaternion.Euler(0,0,-48);
        for(int x=0;x<2;x++)for(int y=0;y<2;y++){
            var corner=new Vector3(x==0?bounds.min.x:bounds.max.x,y==0?bounds.min.y:bounds.max.y,0);
            bottom=Mathf.Min(bottom,(restRotation*Vector3.Scale(corner,restorationRestingAxe.localScale)).y);
        }
        restorationAxeTo.y-=bottom;
        var image=restorationRestingAxe.GetComponent<SpriteRenderer>();
        image.sharedMaterial=axe.GetComponent<SpriteRenderer>().sharedMaterial;
        image.color=Color.white;image.sortingOrder=DepthOrder(restorationAxeTo.z);
    }
    void UpdateRestorationOffering(float dt){
        if(soulPhase==SoulPhase.Settling){TickSoulBurial(dt);return;}
        if(!restorationAxePlacing||restorationRestingAxe==null)return;
        restorationAxeAge+=dt;
        float t=Mathf.Clamp01(restorationAxeAge/.7f),ease=Mathf.SmoothStep(0,1,t);
        restorationRestingAxe.position=Vector3.Lerp(restorationAxeFrom,restorationAxeTo,ease)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.08f);
        restorationRestingAxe.rotation=billboard*Quaternion.Euler(0,0,Mathf.Lerp(-10,-48,ease));
        if(t<1)return;
        restorationAxePlacing=false;restorationAxePlaced=true;
        PlayForestSfx("wood_0",restorationAxeTo,.48f);
        journeyStage=JourneyStage.RestorationPlay;
        if(!restorationMonologueSpoken){restorationMonologueSpoken=true;QueueRestorationComment(RecallJourneyAtHearth(),.9f);}
    }
    string PickupPrompt(bool headset)=>headset?N("Right trigger   Pick up the axe","右扳机  拿起斧头"):N("E   Pick up the axe","E  拿起斧头");
    bool RefreshRestorationOfferingPrompt(bool headset,bool allowed){
        if(!RestorationOfferingActive&&!NeedsOpeningAxe)return false;
        // Match the hearth action even when a lingering exploration notice hides ordinary cards.
        bool ready=RestorationOfferingActive
            ? !DongbaInterface.GameplayBlocked&&(soulPhase==SoulPhase.Carried||HearthAxeReady)
            : InterfaceExploring;
        bool visible=allowed&&ready&&NearRestorationHearth&&!RestorationAxePlacing&&!ManualStoryDialogueActive;
        promptPanel.SetActive(visible);selectionRing.gameObject.SetActive(visible&&!photoCapturing);
        if(!visible)return true;
        selectionRing.position=NeedsOpeningAxe?new Vector3(restorationAxeTo.x,HearthPosition.y,restorationAxeTo.z):HearthPosition;
        if(interactionGlyph!=null)interactionGlyph.sprite=NeedsSoulBurial?SoulGlyph:Get("axe_glyph");
        hudPromptTitle.text=N("Beside the hearth","火塘旁");
        hudPrompt.text=NeedsSoulBurial?(headset?N("R trigger   Lay Father's soul to rest","右扳机  安放父亲的魂魄"):N("E   Lay Father's soul to rest","E  安放父亲的魂魄")):NeedsOpeningAxe?PickupPrompt(headset):headset?N("R trigger   Lay down the axe","右扳机  放下斧头"):N("E   Lay down the axe","E  放下斧头");
        interactionResult.text="";interactionWait.transform.parent.gameObject.SetActive(false);
        return true;
    }
}}
