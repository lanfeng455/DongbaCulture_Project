using System;using UnityEngine;
namespace DongbaPrototype {public partial class ObliqueForest {
    static readonly Vector3 HearthPosition=new Vector3(-8.5f,0,-2.2f);
    static readonly Vector3 FatherHomeStart=new Vector3(-10.05f,0,-2.65f);
    static readonly Vector3 HomeStoryCenter=HearthPosition+Vector3.forward*1.5f;
    const float HomeStoryZoom=6.6f;
    Transform storyHearth;Transform storyHome;Transform storyHomeContact;float boarPassAge;Vector3 boarPassStart;bool boarPassComplete;
    Vector3 boarPassView;bool boarPassMoving;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    public string PicoStoryDiagnostic => journeyStage.ToString()+" / ecology="+Balance+" / boarMoving="+boarPassMoving+" / dialogue="+(fatherIntroActive||ManualStoryDialogueActive);
#endif
    void BeginBoarPass(){
        SpawnStoryBoar();journeyStage=JourneyStage.BoarPass;fatherHuntTarget=null;fatherSwingAge=-1;
        boarPassAge=0;boarPassComplete=boarPassMoving=false;
        float halfView=8.5f*cam.aspect,halfGlyph=storyBoar.renderer.bounds.extents.x+.25f;
        // Leave enough paper beyond the left edge for the entire boar, not just its feet.
        float westView=-ForestHalfWidth+halfView+2*halfGlyph+1;
        boarPassView=new Vector3(Mathf.Clamp(Feet.x,westView,Mathf.Max(westView,RiverX(0)-2)),0,0);
        boarPassStart=new Vector3(boarPassView.x-halfView-halfGlyph-.5f,0,0);
        // The MR viewer owns the camera. Stage the pass on the paper itself,
        // west of the player / river, rather than outside a desktop viewport.
        if(XRTrackingControlsCamera)
            boarPassStart=new Vector3(Mathf.Clamp(Mathf.Min(Feet.x-10f,RiverX(0)-8f),-ForestHalfWidth+halfGlyph+1,BoarClearing.x-12),0,0);
        storyBoar.root.position=boarPassStart;storyBoar.root.gameObject.SetActive(false);
    }
    Vector3 ClampBoarViewToPaper(Vector3 center){
        float halfWidth=cam.orthographicSize*cam.aspect;
        float halfDepth=cam.orthographicSize/Mathf.Max(.5f,Mathf.Abs(cam.transform.up.z));
        float x=Mathf.Max(0,ForestHalfWidth-halfWidth-.15f),z=Mathf.Max(0,ForestHalfDepth-halfDepth-.15f);
        center.x=Mathf.Clamp(center.x,-x,x);center.z=Mathf.Clamp(center.z,-z,z);center.y=0;
        return center;
    }
    void EnsureStoryHome(){if(storyHome==null){storyHome=Billboard("Family home / dictionary grass house PDF338",null,Get("home_glyph"),2.65f);storyHome.position=new Vector3(-8.5f,0,-.8f);storyHome.GetComponent<SpriteRenderer>().sortingOrder=DepthOrder(4f)+k_DepthOrderStride-1;storyHome.GetComponent<SpriteRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("HouseWash"));
        var contact=Sprite.Create(soft,new Rect(0,0,64,64),new Vector2(.5f,.5f),64);var ground=Billboard("House ground contact / neutral ink wash",null,contact,2.85f,true);storyHomeContact=ground;ground.position=storyHome.position+new Vector3(0,.025f,-.25f);var size=ground.localScale;size.y*=.52f;ground.localScale=size;ground.GetComponent<SpriteRenderer>().color=new Color(.31f,.28f,.20f,.35f);
        AddDictionaryPlant(storyHome.position+new Vector3(-1.65f,0,-.55f),false,1100,"plant_06",.38f);
        AddDictionaryPlant(storyHome.position+new Vector3(1.7f,0,-.42f),false,1101,"plant_07",.42f);}if(storyHome!=null)storyHome.gameObject.SetActive(true);
        if(storyHearth==null){storyHearth=Billboard("Family hearth / dictionary PDF312 printed240",null,Get("hearth_glyph"),.68f);storyHearth.position=HearthPosition;}
        storyHome.gameObject.SetActive(StoryModeEnabled);storyHearth.gameObject.SetActive(StoryModeEnabled);
        if(storyHomeContact!=null)storyHomeContact.gameObject.SetActive(StoryModeEnabled);
        if(StoryModeEnabled){
            var homeSr=storyHome.GetComponent<SpriteRenderer>();if(homeSr!=null){homeSr.enabled=true;homeSr.forceRenderingOff=false;homeSr.color=Color.white;}
            var hearthSr=storyHearth.GetComponent<SpriteRenderer>();if(hearthSr!=null){hearthSr.enabled=true;hearthSr.forceRenderingOff=false;hearthSr.color=Color.white;hearthSr.sortingOrder=DepthOrder(HearthPosition.z);}
            if(storyHomeContact!=null){var contactSr=storyHomeContact.GetComponent<SpriteRenderer>();if(contactSr!=null){contactSr.enabled=true;contactSr.forceRenderingOff=false;}}
        }
    }
    void UpdateBoarPass(float dt){
        boarPassAge+=dt;
        if(!boarPassMoving){
            // Only the desktop camera is moved by this shot. A tracked camera must
            // never gate story progress on a PC position or orthographic zoom.
            if(boarPassAge<.55f)return;
            if(!XRTrackingControlsCamera&&(Vector3.Distance(cam.transform.position-CameraOffset,ClampBoarViewToPaper(boarPassView))>.3f||Mathf.Abs(cam.orthographicSize-8.5f)>.1f))return;
            boarPassMoving=true;storyBoar.root.gameObject.SetActive(true);
        }
        storyBoar.root.position=Vector3.MoveTowards(storyBoar.root.position,BoarClearing,13*dt);
        float x=storyBoar.root.position.x,river=RiverX(storyBoar.root.position.z);float jump=Mathf.Abs(x-river)<1.5f?Mathf.Sin(Mathf.Clamp01((x-river+1.5f)/3)*Mathf.PI)*1.15f:0;
        storyBoar.art.localPosition=Vector3.up*(jump+.035f*Mathf.Sin(boarPassAge*24));storyBoar.renderer.flipX=false;storyBoar.renderer.sortingOrder=DepthOrder(storyBoar.root.position.z);
        if(boarPassAge>1.1f&&!boarPassComplete&&Array.IndexOf(Environment.GetCommandLineArgs(),"--story-journey-check")>=0&&!System.IO.File.Exists("Verification/story-journey/boar-pass.png"))CaptureSceneToTexture("Verification/story-journey/boar-pass.png");
        if(Vector3.Distance(storyBoar.root.position,BoarClearing)<.1f){storyBoar.art.localPosition=Vector3.zero;boarPassComplete=true;journeyStage=JourneyStage.Invitation;}
    }
}}
