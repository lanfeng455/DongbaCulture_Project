using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongbaPrototype {
public sealed partial class RescueFatherCutscene {
    internal static RescueFatherCutscene Guiding {get;private set;}
    internal int gathered;
    internal Vector2 LampScreen(int i){
        var rt=(RectTransform)canvas.transform;
        return RectTransformUtility.WorldToScreenPoint(canvas.worldCamera,i<0?rt.TransformPoint(Circle):lampRoots[i].position);
    }
    static readonly Vector2 Circle=new Vector2(0,30);
    internal bool handed;
    internal Vector2 walker;
    float pose,lean,stride,pace,look=1;
    internal float showTime,firstTravel,firstPush,returnSpeed;
    internal float pushFraction;
    Vector2 departure;
    Vector2 field;
    internal void Pose(Transform body,SpriteRenderer glyph,Camera camera,bool mr,float width){
        if(pose<=0)return;
        var offset=walker+Vector2.up*(-72+Mathf.Abs(Mathf.Sin(stride))*5*pace);
        float units=mr?width/1600f:camera.orthographicSize*2/field.y;
        var target=mr?body.position+Vector3.right*(offset.x*units)+Vector3.up*((offset.y+400)*units):
            camera.ViewportToWorldPoint(new Vector3(.5f+offset.x/field.x,.5f+offset.y/field.y,camera.WorldToViewportPoint(body.position).z));
        body.position=Vector3.Lerp(body.position,target,pose);
        float scale=units*162/glyph.sprite.bounds.size.y;
        var original=body.localScale;
        float size=Mathf.Lerp(Mathf.Abs(original.y),scale,pose);
        // The forest turn system has already set flipX. Keep one effective facing.
        float direction=pose>.1f?look*(glyph.flipX?-1:1):1;
        body.localScale=new Vector3(direction*size,size,original.z);
        body.rotation*=Quaternion.Euler(0,0,pose*(lean+Mathf.Sin(stride)*pace*2));
    }
    IEnumerator GuideLamps(ObliqueForest forest,Vector2[] start,AudioClip[] notes,UnityEngine.UI.Image[] ash){
        var root=(RectTransform)canvas.transform;
        field=root.rect.size;
        var center=Circle;
        float wide=Mathf.Min(476,field.x*.5f-162);
        var source=new[]{new Vector2(-wide,-46),new Vector2(0,Mathf.Min(305,field.y*.5f-93)),new Vector2(wide,-46)};
        var seats=new[]{new Vector2(-64,-9),new Vector2(0,105),new Vector2(64,-9)};
        var arrived=new bool[3];
        int active=-1;
        float brace=0,stroke=0;float time=0,progress=0,flash=0,finish=0,idle=0;
        bool trigger=false,drag=false,auto=false,armed=false;
        walker=new Vector2(0,-242);
        Vector2 pointer=walker,down=default,prior=pointer;
        Guiding=this;
        try{
            while(finish<.78f){
                float dt=StepDt();
                if(dt<=0){yield return null;continue;}
                field=root.rect.size;
                time+=dt;showTime=time;idle+=dt;flash=Mathf.Max(0,flash-dt*1.85f);
                var ptr=Pointer.current;
                // Sample during the demonstration too. Only a fresh press after handoff may push a lamp.
                bool held=isMR&&UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand)
                    .TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton,out bool pressed)&&pressed;
                bool triggerDown=held&&!trigger;
                trigger=held;
                prior=pointer;
                if(!isMR&&ptr!=null&&RectTransformUtility.ScreenPointToLocalPointInRectangle(root,ptr.position.ReadValue(),canvas.worldCamera,out var local))
                    pointer=local;
                var beside=pointer+new Vector2(Mathf.Clamp(pointer.x*.46f,-112,112),-64);
                beside.x=Mathf.Clamp(beside.x,94-field.x*.5f,field.x*.5f-94);
                beside.y=Mathf.Clamp(beside.y,100-field.y*.5f,field.y*.5f-102);
                if(isMR||gathered==0)beside=new Vector2(0,-226);
                if(time>.52f&&gathered==0&&active<0){active=0;auto=true;}
                if(!handed&&gathered==1&&active<0&&idle>.58f&&Vector2.Distance(walker,beside)<15){
                    handed=true;
                    armed=isMR?!held:ptr==null||!ptr.press.isPressed;
                    prior=pointer;
                }
                int near=-1;
                for(int j=1;j<3;j++)if(!arrived[j]&&Vector2.Distance(source[j],pointer)<116)near=j;
                if(handed&&!armed){armed=isMR?!held:ptr==null||!ptr.press.isPressed;prior=pointer;}else if(handed&&active<0&&gathered<3){
                    int pick=-1;
                    var kb=Keyboard.current;
                    if(triggerDown||kb!=null&&(kb.spaceKey.wasPressedThisFrame||kb.digit1Key.wasPressedThisFrame))pick=arrived[1]?2:1;
                    if(kb!=null&&kb.digit2Key.wasPressedThisFrame)pick=1;
                    if(kb!=null&&kb.digit3Key.wasPressedThisFrame)pick=2;
                    if(near>=0&&ptr!=null&&!isMR&&(ptr.press.isPressed||ptr.press.wasPressedThisFrame||
                        Vector2.Dot(pointer-prior,(center-source[near]).normalized)>1)){
                        pick=near;drag=ptr.press.isPressed;down=pointer;
                    }
                    if(pick>=0&&!arrived[pick]){active=pick;auto=!drag&&pick!=near;progress=0;idle=0;}
                }
                var wish=beside;
                if(gathered==1&&!handed){
                    float duration=Mathf.Clamp(Vector2.Distance(departure,beside)/370,.62f,2.6f);
                    wish=Vector2.Lerp(departure,beside,Mathf.SmoothStep(0,1,(idle-.42f)/duration));
                    if(idle>3.1f){handed=true;armed=isMR?!held:ptr==null||!ptr.press.isPressed;prior=pointer;}
                }
                var old=walker;
                float push=0;
                if(active>=0){
                    var axis=(center-source[active]).normalized;
                    float length=Vector2.Distance(center,source[active]);
                    var contact=source[active]-axis*103;
                    if(active==1)contact=source[active]+new Vector2(-126,12);
                    if(!auto&&drag&&ptr!=null&&!ptr.press.isPressed){
                        if(Vector2.Distance(pointer,down)<24||Vector2.Distance(pointer,center)<144)auto=true;
                        else active=-1;
                        drag=false;
                    }
                    if(active>=0){
                        float travel=Vector2.Dot(pointer-source[active],axis);
                        float cross=Mathf.Abs(Vector2.Dot(pointer-source[active],new Vector2(-axis.y,axis.x)));
                        if(!auto&&!drag&&(travel< -130||cross>158)){active=-1;}
                        else{
                            float u=auto?1:Mathf.Clamp01(travel/length);
                            if(!auto&&Vector2.Distance(pointer,center)<130)auto=true;
                            var end=seats[active]+(active==1?new Vector2(-85,76):-axis*76);
                            Vector2 at=Vector2.Lerp(contact,end,progress);
                            if(active==0){
                                if(Vector2.Distance(walker,contact)<2||brace>0){
                                    brace+=dt;
                                    if(brace>.42f){
                                        stroke+=dt;
                                        progress=Mathf.SmoothStep(0,1,stroke/2.28f);
                                    }
                                }
                            }else if(Vector2.Distance(walker,at)<32)
                                progress=Mathf.MoveTowards(progress,auto?1:u,dt*1.52f);
                            pushFraction=progress;
                            wish=Vector2.Lerp(contact,end,progress);
                            push=active==0?Mathf.SmoothStep(0,1,(brace-.14f)/.29f):Vector2.Distance(walker,wish)<42?1:0;
                            if(progress>=1){
                                if(active==0){departure=wish;firstTravel=time-brace-.52f;firstPush=stroke;}
                                arrived[active]=true;PlaySfx(forest,notes[gathered++],.94f);
                                active=-1;drag=auto=false;idle=0;flash=1;progress=0;
                            }
                        }
                    }
                }
                if(gathered==3){finish+=dt;wish=new Vector2(0,-242);}
                // Walk below the flame before stepping up behind it.
                if(active==0&&brace==0){
                    float dx=Mathf.Abs(wish.x-walker.x);
                    wish.y-=144*Mathf.SmoothStep(0,1,dx/125);
                }
                float speed=handed?1450:510;
                if(gathered==0){
                    float startEase=Mathf.SmoothStep(0,1,(time-.52f)/.39f);
                    speed=brace>0?360:Mathf.Min(322*startEase,Mathf.Sqrt(2*610*Vector2.Distance(walker,wish)));
                }
                walker=Vector2.MoveTowards(walker,wish,dt*speed);
                float distance=Vector2.Distance(old,walker);
                pace=Mathf.MoveTowards(pace,Mathf.Clamp01(distance/(dt*290)),dt*7);
                stride+=Mathf.Min(distance*.028f,dt*(push>0?5.7f:8.1f));
                if(!handed&&gathered==1)returnSpeed=Mathf.Max(returnSpeed,distance/dt);
                if(active==0&&brace>0)look=1;
                else if(active>0&&push>0)look=active==2?-1:1;
                else if(active>0&&Mathf.Abs(wish.x-walker.x)<16)look=active==2?-1:1;
                else if(Mathf.Abs(wish.x-walker.x)>15)look=wish.x>walker.x?1:-1;
                else if(gathered==3)look=1;
                else if(near>=0&&active<0)look=near==2?-1:1;
                lean=Mathf.Lerp(lean,-look*push*12,dt*12);
                pose=Mathf.SmoothStep(0,1,time*2.5f)*(1-Mathf.SmoothStep(0,1,(finish-.36f)/.42f));
                for(int j=0;j<3;j++){
                    float wave=Mathf.Sin(time*2.5f+j*2);
                    float u=arrived[j]?1:active==j?progress:0;
                    var r=lampRoots[j];
                    var goal=Vector2.Lerp(source[j]+Vector2.up*wave*5,seats[j],u);
                    r.anchoredPosition=Vector2.Lerp(r.anchoredPosition,goal,time<.08f||active==j&&progress>0?1:1-Mathf.Exp(-dt*25));
                    bool focus=active==j||handed&&near==j;
                    r.localScale=Vector3.one*Mathf.Lerp(focus?1.12f:1,.53f,u);
                    ApplyLampVisual(j,Mathf.Clamp01(time*2.2f)*(arrived[j]||focus?1:.69f+.11f*wave),time);
                }
                float proximity=active<0?0:progress;
                for(int j=0;j<ash.Length;j++){
                    var p=ash[j];var rt=p.rectTransform;
                    float a=j*6.283185f/72+time*.115f;
                    float opacity=.55f+.35f*flash+.1f*proximity;
                    if(j<72){
                        float radius=124+4*Mathf.Sin(time*2+3*a)+flash*23-15*proximity;
                        rt.anchoredPosition=center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius;
                        rt.localRotation=Quaternion.Euler(0,0,a*Mathf.Rad2Deg+90);
                        rt.sizeDelta=p.sprite!=null?Vector2.one*(25+32*flash):new Vector2(7,2);
                    }else{
                        int k=j%3;float u=Mathf.Repeat((j-72)/36f+time*(active==k?.92f:.38f),1);
                        var origin=lampRoots[k].anchoredPosition;
                        rt.anchoredPosition=Vector2.Lerp(origin,center,u)+new Vector2(16,25)*Mathf.Sin(u*Mathf.PI);
                        rt.sizeDelta=Vector2.one*(p.sprite!=null?32:3);
                        opacity=arrived[k]?0:Mathf.Sin(Mathf.PI*u)*(active==k||handed&&idle>2?1:.42f);
                    }
                    p.color=new Color(1,.72f+.15f*flash,.35f+.24f*flash,opacity*Mathf.Clamp01(time*2));
                }
                yield return null;
            }
            for(int j=0;j<3;j++)start[j]=seats[j];
        }finally{Guiding=null;}
    }
    // The fifth hill has already dissolved the father. Only Gaolequ and the three lamps remain.
    public IEnumerator CallSoulAndReveal(ObliqueForest forest){
        forest.SetRescueCutsceneActorAlphas(true,0,0);
        AttachBackdropBetweenReelAndActors(forest);
        DongbaAutoPlayIndicator.SetExternalAutoPlay(this,false);
        var notes=new[]{CreateLampChime(392),CreateLampChime(493.88f),CreateLampChime(587.33f)};
        var start=new Vector2[3];
        for(int i=0;i<3;i++){
            start[i]=lampRoots[i].anchoredPosition;
            ApplyLampVisual(i,0,0);
        }
        // Embers spiral inward, then break into three moving wave fronts.
        var sparks=new UnityEngine.UI.Image[108];
        for(int i=0;i<sparks.Length;i++){
            var r=DongbaUIStyle.Rect("Lamp ash",lampRoots[0].parent,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,Vector2.one);
            var im=sparks[i]=r.gameObject.AddComponent<UnityEngine.UI.Image>();
            im.raycastTarget=false;
            if((i/3+i%3)%3==0)im.sprite=lampGlows[0].sprite;
        }
        bool guided=false;
        bool impact=false,crest=false;
        var bass=CreateLampChime(73.42f);
        var middle=CreateLampChime(146.83f);
        bool lit=false,merged=false;
        for(float t=0;t<9.8f&&this!=null;t+=StepDt()){
            float appear=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.25f,1.2f,t));
            forest.SetRescueCutsceneActorAlphas(true,appear,0);
            if(!guided&&t>=1.2f){
                guided=true;
                yield return GuideLamps(forest,start,notes,sparks);
                if(this==null||forest==null)yield break;
                t=5.36f;
            }
            float gather=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.36f,6.1f,t));
            float form=Mathf.SmoothStep(0,1,Mathf.InverseLerp(6.08f,6.56f,t));
            float descend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(7.42f,9.23f,t));
            for(int i=0;i<3;i++){
                float intensity=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.35f+.63f*i,2.1f+.63f*i,t));
                var arc=Vector2.up*(Mathf.Sin(Mathf.PI*gather)*(i==1?6:10));
                lampRoots[i].anchoredPosition=Vector2.Lerp(start[i],new Vector2(0,155),gather)+arc;
                lampRoots[i].localScale=Vector3.one*Mathf.Lerp(.53f,.34f,gather);
                ApplyLampVisual(i,intensity*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.96f,6.19f,t))),t);
            }
            float age=t-6.1f;
            if(!impact&&age>=0){
                impact=true;
                PlaySfx(forest,bass,1f);
                PlaySfx(forest,middle,.94f);
                PlaySfx(forest,notes[0],.72f);
            }
            float pulse=age<0?0:Mathf.Exp(-age*3.6f)+.42f*Mathf.Exp(-Mathf.Abs(age-.38f)*12);
            forest.soulQuake=pulse*new Vector2(Mathf.Sin(age*48)*12,Mathf.Sin(age*62)*20);
            for(int j=0;j<sparks.Length;j++){
                int k=j%3;
                float seed=(j/3)/36f;
                float a=seed*6.283185f+k*2.0944f;
                var im=sparks[j];
                var tr=im.rectTransform;
                float u=Mathf.Repeat(seed*7+t*.55f,1);
                float light=Mathf.SmoothStep(0,1,(t-1.35f-k*.63f)*1.4f);
                float radius=(12+u*82)*(1-gather);
                float angle=a+u*2.2f+t*(.5f+gather);
                Vector2 dir=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                tr.anchoredPosition=lampRoots[k].anchoredPosition+dir*radius;
                float opacity=light*Mathf.Sin(u*Mathf.PI);
                float len=6+gather*22;
                if(age>=0){
                    float wave=Mathf.Clamp01((age-k*.14f)/1.82f);
                    float spread=1-Mathf.Pow(1-wave,3);
                    float reach=spread*(420-k*72+32*Mathf.Sin(5*a));
                    tr.anchoredPosition=new Vector2(0,155)+dir*reach+forest.soulQuake;
                    opacity=(1-wave)*(1-wave);
                    len=8+36*spread;
                    angle+=1.5708f;
                }
                tr.localRotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg);
                tr.sizeDelta=im.sprite!=null?Vector2.one*(32+42*gather):new Vector2(len,2.6f);
                im.color=new Color(1,.64f+.15f*k,.24f+.17f*k,opacity*.9f);
            }
            if(!crest&&age>.46f){crest=true;OnVerificationMilestone?.Invoke("soul-wave");}
            forest.soulFormation=form;
            forest.soulDescent=descend;
            if(!lit&&t>3.48f){lit=true;OnVerificationMilestone?.Invoke("soul-lamps");}
            if(!merged&&t>7.18f){
                merged=true;
                PlaySfx(forest,CreateLampChime(784),.55f);
                OnVerificationMilestone?.Invoke("soul-formed");
            }
            masterGroup.alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(8.25f,9.8f,t));
            yield return null;
        }
        if(this==null||forest==null)yield break;
        masterGroup.alpha=0;
        forest.SetRescueCutsceneActorAlphas(false,1,0);
        forest.ReceiveFatherSoul();
        DongbaAutoPlayIndicator.SetExternalAutoPlay(this,false);
        if(activeInstance==this)activeInstance=null;
        Destroy(gameObject);
    }
}
public partial class ObliqueForest {
    enum SoulPhase { None, Summoning, Carried, Settling, Farewell, Resting, Departed }
    SoulPhase soulPhase;
    Sprite soulGlyph;
    SpriteRenderer soulImage;
    internal float soulFormation,soulDescent;
    float burialAge;
    internal Vector2 soulQuake;
    Material soulPaper;
    int soulReleaseFrame;
    Vector3 burialStart;
    const float HearthSoulHeight=1.28f;
    // The open room is below the lintel, between the two posts of the house glyph.
    Vector3 HomeSoulPoint(Vector3 up)=>storyHome.position+up*.72f;
    // Printed p.309 (PDF 381), the isolated 魂 in the gloss for 招魂.
    Sprite SoulGlyph=>soulGlyph!=null?soulGlyph:soulGlyph=Resources.Load<Sprite>("ApprovedArt/soul_309");
    bool NeedsSoulBurial=>RestorationOfferingActive&&(soulPhase==SoulPhase.Carried||soulPhase==SoulPhase.Settling);
    void ClearSoul(){
        if(soulPaper!=null)Destroy(soulPaper);
        soulPaper=null;soulQuake=Vector2.zero;
        if(soulImage!=null){soulImage.gameObject.SetActive(false);Destroy(soulImage.gameObject);}
        soulImage=null;soulPhase=SoulPhase.None;
        soulFormation=soulDescent=burialAge=0;soulReleaseFrame=-1;
    }
    internal void ReceiveFatherSoul(){
        soulPhase=SoulPhase.Carried;
        BeginManualStoryDialogue(new[]{
            "Gaolequ: Dad? Can you hear me?",
            "Father: I heard you the first time you called.",
            "Gaolequ: Then why didn't you answer?",
            "Father: I couldn't find my way back. Then you lit the lamps.",
            "Father: Your turn to lead the way, son. Take me home."},()=>{
            homewardPhase=HomewardPhase.Walking;
        });
        if(!homewardPreview&&!storySaveLoading)SaveStoryCheckpoint(DongbaStorySave.RestorationNode);
    }
    void BeginSoulBurial(){
        facing=HearthPosition.x<Feet.x?-1:1;
        heading=Vector3.right*facing;
        CompletePlayerTurnForAttack();
        playerMotion.Care();
        burialAge=0;
        burialStart=soulImage!=null?soulImage.transform.position:Feet+Vector3.up;
        soulPhase=SoulPhase.Settling;
        PlayForestSfx("wood_0",HearthPosition,.2f);
    }
    void TickSoulBurial(float dt){
        burialAge+=dt;
        if(burialAge<1.55f)return;
        soulPhase=SoulPhase.Farewell;
        BeginManualStoryDialogue(new[]{
            "Father: My son, lay down the axe.",
            "Father: I'll wait inside. Go see where we cut those trees. Plant some in their place."
        },()=>{
            soulPhase=SoulPhase.Resting;
            soulReleaseFrame=Time.frameCount;
            // Father stays in the house until the restored forest answers.
        });
    }
    void DepartFatherSoul(){
        if(soulPhase!=SoulPhase.Resting)return;
        soulPhase=SoulPhase.Departed;
        if(soulImage!=null)soulImage.gameObject.SetActive(false);
    }
    void UpdateSoulPose(){
        if(RescueFatherCutscene.Guiding!=null&&soulPhase==SoulPhase.Summoning)RescueFatherCutscene.Guiding.Pose(body,playerImage,cam,XRTrackingControlsCamera,XRTrackingControlsCamera?XRStageWidth:0);
        if(soulPhase==SoulPhase.None||soulPhase==SoulPhase.Departed)return;
        if(!HomewardReelActive&&!IsRestorationEnding){ClearSoul();return;}
        if(soulImage==null){
            var glyph=SoulGlyph;
            if(glyph==null){Debug.LogError("Missing soul glyph from dictionary p.309");return;}
            var node=new GameObject("Father's soul / 魂");
            node.transform.SetParent(player.parent,false);
            soulImage=node.AddComponent<SpriteRenderer>();
            soulImage.sprite=glyph;
        }
        soulImage.gameObject.layer=playerImage.gameObject.layer;
        soulImage.sortingLayerID=playerImage.sortingLayerID;
        soulImage.sortingOrder=HomewardPaperVisible?k_reelActorSortingOrder+1:DepthOrder(-12f)+5;
        float height=playerImage.sprite.bounds.size.y*Mathf.Abs(body.localScale.y);
        var right=XRTrackingControlsCamera?Vector3.right:cam.transform.right;
        var up=XRTrackingControlsCamera?Vector3.up:cam.transform.up;
        // Follow the hand through the paper-to-forest scale change and walking tilt.
        float hover=.012f*Mathf.Sin(clock*2.35f);
        float side=HomewardPaperVisible?-1:(facing<0?-1:1);
        Vector3 position=body.position+height*(body.right*(side*.585f)+body.up*(.44f+hover));
        float size=height*.61f,alpha=1;
        if(soulPhase==SoulPhase.Summoning){
            var origin=XRTrackingControlsCamera?XRStageCentre+Vector3.up*(XRStageWidth*155f/1600f):
                cam.ViewportToWorldPoint(new Vector3(.5f,.5f+155f/900f,cam.WorldToViewportPoint(body.position).z));
            position=Vector3.Lerp(origin,position,soulDescent);
            if(!XRTrackingControlsCamera)position+=(right*soulQuake.x+up*soulQuake.y)*height/290f;
            size*=Mathf.Lerp(1.7f,1,soulDescent)*Mathf.Lerp(.3f,1,soulFormation);
            alpha=soulFormation;
        }else if(soulPhase==SoulPhase.Settling||soulPhase==SoulPhase.Farewell||soulPhase==SoulPhase.Resting){
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(burialAge/1.55f));
            var destination=HomeSoulPoint(up);
            position=Vector3.Lerp(burialStart,destination,t)+up*(Mathf.Sin(t*Mathf.PI)*.28f);
            size=Mathf.Lerp(size,HearthSoulHeight,t);
            soulImage.sortingOrder=DepthOrder(-12f)+5;
            alpha=1-.04f*t;
            if(soulPhase==SoulPhase.Resting&&narrativeBeat==NarrativeBeat.RenewedForest){
                float a=narrativeBeatAge;
                float rise=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,3.9f,a));
                float west=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.15f,1.32f,a));
                position=Vector3.Lerp(position,HearthPosition-right*2.14f+up*.48f,west);
                position+=up*(rise*2.85f-.12f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(a/.84f)))-right*(.18f*Mathf.Sin(rise*Mathf.PI));
                size*=1+.12f*Mathf.Sin(rise*Mathf.PI)-.26f*rise;
                alpha*=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.25f,3.9f,a));
                if(a>=3.9f){
                    DepartFatherSoul();
                    return;
                }
            }
        }
        // A centre-pivot glyph must clear the depth-writing paper even at its lowest bob.
        // Move along the view ray so the orthographic footprint never jumps.
        if(!HomewardPaperVisible&&soulPhase!=SoulPhase.Summoning){
            var liftAxis=XRTrackingControlsCamera?Vector3.up:-cam.transform.forward;
            if(liftAxis.y<.1f)liftAxis=Vector3.up;
            float clearance=.56f*size*Mathf.Abs(up.y)+.09f;
            if(position.y<clearance)position+=liftAxis*((clearance-position.y)/liftAxis.y);
        }
        var tr=soulImage.transform;
        tr.position=position;tr.rotation=XRTrackingControlsCamera?Quaternion.identity:billboard;
        tr.localScale=Vector3.one*(size/soulImage.sprite.bounds.size.y);
        if(soulPaper==null){
            soulPaper=new Material(Resources.Load<Shader>("ReelPlayerInk"));
            soulPaper.SetFloat("_GlyphEnvelope",2);
            soulPaper.SetVector("_GlyphSize",Vector4.zero);
            soulImage.sharedMaterial=soulPaper;
        }
        if(soulPaper!=null){
            // The lamps alone carry gold. Follow the same paper reveal as Gaolequ.
            bool ritual=soulPhase==SoulPhase.Summoning;
            float cut=HomewardRevealing?1-HomewardRevealEase:HomewardPaperVisible?1:0;
            soulPaper.SetFloat("_GlyphEnvelope",ritual?3:2);
            soulPaper.SetFloat("_Blend",ritual?soulDescent:cut);
            if(reelPlayerInk!=null&&HomewardReelActive){
                soulPaper.SetTexture("_PaperTex",reelPlayerInk.GetTexture("_PaperTex"));
                soulPaper.SetFloat("_PaperDecline",reelPlayerInk.GetFloat("_PaperDecline"));
            }
        }
        soulImage.color=new Color(1,1,1,alpha);
    }
}
}
