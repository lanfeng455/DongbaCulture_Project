using UnityEngine;
namespace DongbaPrototype { public partial class ObliqueForest {
    Transform restorationRestingAxe;
    Vector3 restorationAxeFrom,restorationAxeTo;
    float restorationAxeAge;
    bool restorationAxePlaced,restorationAxePlacing;
    bool RestorationOfferingActive=>StoryModeEnabled&&journeyStage==JourneyStage.RestorationOffering;
    bool RestorationAxePlacing=>RestorationOfferingActive&&restorationAxePlacing;
    bool NearRestorationHearth=>Vector3.Distance(Feet,HearthPosition)<2.25f&&jumpAge<0;
    void ResetRestorationOffering(){
        restorationAxePlaced=restorationAxePlacing=false;restorationAxeAge=0;
        if(restorationRestingAxe!=null)Destroy(restorationRestingAxe.gameObject);
        restorationRestingAxe=null;
    }
    bool TryPlaceRestorationAxe(){
        if(!RestorationOfferingActive)return false;
        if(restorationAxePlacing||restorationAxePlaced||ManualStoryDialogueActive||!NearRestorationHearth)return true;
        // This exact E / X press is the decision. Dialogue skipping never calls it.
        facing=HearthPosition.x<Feet.x?-1:1;heading=Vector3.right*facing;
        CompletePlayerTurnForAttack();attackAge=-1;axe.gameObject.SetActive(false);
        playerMotion.Care();restorationAxePlacing=true;restorationAxeAge=0;
        restorationAxeFrom=hand.position;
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
        restorationRestingAxe.position=restorationAxeFrom;
        var image=restorationRestingAxe.GetComponent<SpriteRenderer>();
        image.sharedMaterial=axe.GetComponent<SpriteRenderer>().sharedMaterial;
        image.color=Color.white;image.sortingOrder=DepthOrder(restorationAxeTo.z);
        return true;
    }
    void UpdateRestorationOffering(float dt){
        if(!restorationAxePlacing||restorationRestingAxe==null)return;
        restorationAxeAge+=dt;
        float t=Mathf.Clamp01(restorationAxeAge/.7f),ease=Mathf.SmoothStep(0,1,t);
        restorationRestingAxe.position=Vector3.Lerp(restorationAxeFrom,restorationAxeTo,ease)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.08f);
        restorationRestingAxe.rotation=billboard*Quaternion.Euler(0,0,Mathf.Lerp(-10,-48,ease));
        if(t<1)return;
        restorationAxePlacing=false;restorationAxePlaced=true;
        PlayForestSfx("wood_0",restorationAxeTo,.48f);
        journeyStage=JourneyStage.RestorationPlay;
    }
    bool RefreshRestorationOfferingPrompt(bool headset,bool allowed){
        if(!RestorationOfferingActive)return false;
        bool visible=allowed&&InterfaceExploring&&NearRestorationHearth&&!restorationAxePlacing;
        promptPanel.SetActive(visible);selectionRing.gameObject.SetActive(visible&&!photoCapturing);
        if(!visible)return true;
        selectionRing.position=HearthPosition;
        if(interactionGlyph!=null)interactionGlyph.sprite=Get("axe_glyph");
        hudPromptTitle.text=N("Beside the hearth","火塘旁");
        hudPrompt.text=headset?N("R trigger   Lay down the axe","右扳机  放下斧头"):N("E   Lay down the axe","E  放下斧头");
        interactionResult.text="";interactionWait.transform.parent.gameObject.SetActive(false);
        return true;
    }
}}
