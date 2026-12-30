using UnityEngine;
using UnityEngine.UI;
using Ivan.Puzzle;
using Ivan.Scroll;
using static DongbaPrototype.DongbaUIStyle;

namespace DongbaPrototype {
public sealed partial class MemoryScroll {
    public bool Presenting {get;private set;}
    public bool HasSigns => Mask!=0;
    RectTransform scrollCanvas;
    PushCollector receiver;
    readonly GameObject[] carriers=new GameObject[2];
    bool answering;
    readonly float[] arrival=new float[5];
    const float InkHeight=1.88f;
    readonly Vector3[] contact=new Vector3[5];
    internal int Delivered=>delivered;
    readonly Rigidbody[] stones=new Rigidbody[2];
    readonly int[] groups=new int[2];
    readonly RawImage[] marks=new RawImage[7];
    readonly Vector3[] lanes=new Vector3[2];
    Camera stage;
    int delivered;
    float appear,lossReveal,disperse;
    bool dissolving;
    public bool Exchanging=>receiver!=null && groups[0]!=0 && !receiver.IsCompleted;
    public bool Answered=>delivered!=0;
    internal static MemoryScroll ForShu(StorySequencePlayer sequence){
        if(sequence.gameObject.scene.name!=NativeBeatExit.ShuScene || MRPuzzleInput.Active)return null;
        foreach(var root in sequence.gameObject.scene.GetRootGameObjects())
            if(root.TryGetComponent<MemoryScroll>(out var s) && s.record!=null)return s;
        return null;
    }

    // Keep the stone and grain colliders, their push sounds and the scene's original completion event.
    internal static int Group(int mask,int lane){
        int axe=mask&20,care=mask&11;
        return lane==0?(axe!=0?axe:care):(axe!=0?care:0);
    }
    internal static string Reply(int group,bool zh){
        if((group&4)!=0)return zh?"还是那把斧头。这回，你把一颗板栗分给了黑熊和白猪。":"The same axe. This time you split a chestnut for the bear and the boar.";
        if((group&1)!=0)return zh?"那两条蛇缠得那么紧，你还肯停下来，替它们解开。":"Those two snakes were tangled tight. You stopped to set them free.";
        if((group&8)!=0)return zh?"松鼠跟我说，你把散落的松子都拾了回来。":"The squirrel told me you gathered the fallen nuts.";
        if((group&2)!=0)return zh?"你听进了白狐的话。":"You listened to the white fox.";
        return zh?"神鸟借你双眼，你才看见雾里的路。":"The sacred bird lent you its eyes. Then you saw the path.";
    }
    static async Awaitable Speak(string who,string zh,string en){
        var d=DialogueDisplay.Instance;
        if(d==null || CurrentSceneSkip.Executing)return;
        d.PlayBilingualLine(who,en,zh,true);
        await d.WaitUntilPlaybackStopsAsync();
        if(d!=null)d.HideDialogue();
    }
    internal async Awaitable BeginExchange(){
        if(receiver!=null)return;
        var gate=FindFirstObjectByType<NativeBeatExit>();
        var stone=GameObject.Find("白石");
        var grain=GameObject.Find("金粮");
        if(gate==null || !stone || !grain)return;
        stones[0]=stone.GetComponentInChildren<Rigidbody>();
        stones[1]=grain.GetComponentInChildren<Rigidbody>();
        stage=Camera.main;
        if(!stones[0] || !stones[1] || !stage || !gate.Offerings)return;
        receiver=gate.Offerings;
        carriers[0]=stone;carriers[1]=grain;
        DialogueDisplay.Instance?.HideDialogue();
        Presenting=true;
        var target=receiver.transform.position;
        var from=new[]{stones[0].position,stones[1].position};
        foreach(var body in stones){body.isKinematic=true;body.detectCollisions=false;}
        // Both gifts travel together. Empty chapter starts can still follow the original conversation.
        for(float t=0;t<1 && !CurrentSceneSkip.Executing;t+=Time.deltaTime/1.1f){
            for(int i=0;i<2;i++){
                var end=target+new Vector3(2.05f,0,i==0?1.45f:-1.45f);
                stones[i].position=Vector3.Lerp(from[i],end,Mathf.SmoothStep(0,1,t))+Vector3.up*Mathf.Sin(t*Mathf.PI);
            }
            await Awaitable.NextFrameAsync();
            if(!this || !receiver) return;
        }
        lossReveal=0;
        for(int lane=0;lane<2;lane++)MakeGuide(lane);
        for(int i=0;i<7;i++){
            if((Mask&(1<<i))==0)continue;
            var image=marks[i]=Brush(scrollCanvas,0,0);
            image.name="Witness "+Chinese[i];
            image.rectTransform.anchorMin=image.rectTransform.anchorMax=Vector2.zero;
            var glyph=Glyph(i);
            if(i>=5)Fit(image,glyph,95,83);
            else if(glyph){
                var b=inkBounds[i];
                image.texture=glyph;
                image.uvRect=new UnityEngine.Rect((float)b.x/glyph.width,(float)b.y/glyph.height,
                    (float)b.width/glyph.width,(float)b.height/glyph.height);
                image.rectTransform.sizeDelta=new Vector2(Mathf.Min(76f,56f*b.width/b.height),56f);
            }
            image.color=Color.clear;
        }
        if((Mask&31)==0){
            if((Mask&96)!=0)await Speak("Shu","那天，我就在林子里。你们做过的事，我都记得。","I was there in the forest. I remember what you did.");
            if(!this || !receiver)return;
            dissolving=true;
            receiver.AcceptShuGift(stone);
            receiver.AcceptShuGift(grain);
            Presenting=false;
            return;
        }
        for(int i=0;i<2;i++){
            groups[i]=Group(Mask,i);
            var b=stones[i];
            foreach(var r in (i==0?stone:grain).GetComponentsInChildren<Renderer>())r.enabled=false;
            lanes[i]=target+new Vector3(3.65f,-target.y+from[i].y,i==0?1.55f:-1.55f);
            b.position=lanes[i];
            if(groups[i]==0)grain.SetActive(false);
        }
        int required=0;
        for(int bits=Mask&31;bits!=0;bits&=bits-1)required++;
        receiver.SetShuGroupCount(required);
        receiver.ReceivedItem+=Received;
        await Speak("Shu",(Mask&96)!=0?"那天，我就在林子里。你们做过的事，我都记得。":"那天我就在林子里。一路走来，你又看见了什么？",
            (Mask&96)!=0?"I was there in the forest. I remember what you did.":"I was there in the forest. What else did you see on the way here?");
        if(!this || !receiver)return;
        await Speak("Shu","白石，还有我给它们的金粮……它们怎么舍得给你？","A white stone, and the grain I gave them… Why would they part with it?");
        if(!this || !receiver)return;
        lossReveal=1;
        appear=.01f;
        await Speak("Gao","来这里的路上，我也遇见了它们。","I met them on my way here, too.");
        if(!this || !receiver)return;
        foreach(var b in stones)if(b.gameObject.activeSelf){b.constraints|=RigidbodyConstraints.FreezePositionZ;b.isKinematic=false;b.detectCollisions=true;}
        Presenting=false;
    }

    void Received(GameObject item){
        int lane=item==carriers[0]?0:1;
        int remaining=groups[lane]&~delivered;
        if(remaining==0)return;
        int group=remaining & -remaining;
        int sign=0;
        while((1<<sign)!=group)sign++;
        contact[sign]=stones[lane].position+Vector3.up*InkHeight;
        delivered|=group;
        var forest=FindFirstObjectByType<ObliqueForest>(FindObjectsInactive.Include);
        if(forest!=null)forest.ShownToShu=delivered;
        if(!receiver.IsCompleted)_=Respond(group,lane);
        else lastGroup=group;
    }
    int lastGroup;
    async Awaitable Respond(int group,int lane){
        answering=Presenting=true;
        try{
            await Speak("Shu",Reply(group,true),Reply(group,false));
            await Awaitable.NextFrameAsync();
            if(!this || !receiver || receiver.IsCompleted || (groups[lane]&~delivered)==0)return;
            var carrier=carriers[lane];
            var body=stones[lane];
            receiver.RearmShuSign(carrier);
            carrier.SetActive(true);
            body.position=lanes[lane];
            body.linearVelocity=Vector3.zero;
            body.angularVelocity=Vector3.zero;
        }
        finally{if(this)answering=Presenting=false;}
    }
    internal async Awaitable Conclude(){
        while(this && answering)await Awaitable.NextFrameAsync();
        if(!this)return;
        Presenting=true;
        await Speak("Shu",Reply(lastGroup,true),Reply(lastGroup,false));
        if(!this)return;
        await Speak("Shu","可那些倒下的树呢？那些再也回不了家的生灵呢？","And the fallen trees? What of the animals that never made it home?");
        if(!this)return;
        await Speak("Gao","我在火塘边等爹的时候……它们的孩子，也在等吧。","When I was waiting by the fire for Dad… their little ones must have been waiting too.");
        if(!this)return;
        await Speak("Gao","回去以后，我会把树一棵棵种回来。那些小崽，我也会照看。","When I get home, I'll replant the trees, one by one. I'll look after the little ones, too.");
        if(!this)return;
        dissolving=true;
        Presenting=false;
    }
    const float PrintX=1.82f;
    readonly RawImage[] prints=new RawImage[2];
    readonly RawImage[,] pointers=new RawImage[2,3];
    void MakeGuide(int lane){
        var print=prints[lane]=Brush(scrollCanvas,0,0);
        print.name="Shu receiving mark";
        print.rectTransform.anchorMin=print.rectTransform.anchorMax=Vector2.zero;
        print.gameObject.SetActive(false);
        for(int k=0;k<3;k++){
            var stroke=pointers[lane,k]=Brush(print.transform,0,0);
            stroke.rectTransform.anchorMin=stroke.rectTransform.anchorMax=new Vector2(.5f,.5f);
            stroke.rectTransform.localRotation=Quaternion.Euler(0,0,k==0?0:k==1?35:-35);
        }
    }
    void Guide(int lane,RawImage source,Vector3 target,float scale){
        var print=prints[lane];
        var end=lanes[lane]+Vector3.up*InkHeight;
        end.x=target.x+PrintX;
        var p=(Vector2)stage.WorldToScreenPoint(end)/scale;
        float width=source.rectTransform.sizeDelta.x;
        float distance=source.rectTransform.anchoredPosition.x-p.x;
        float pulse=.5f+.5f*Mathf.Sin(Time.unscaledTime*3);
        print.texture=source.texture;
        print.uvRect=source.uvRect;
        print.rectTransform.sizeDelta=source.rectTransform.sizeDelta;
        print.rectTransform.anchoredPosition=p;
        print.color=new Color(.04f,.40f,.27f,.42f+.13f*pulse);
        float gap=distance-width-5;
        float length=Mathf.Min(32,gap);
        float tip=(distance-length)*.5f+1-2*pulse;
        for(int k=0;k<3;k++){
            var stroke=pointers[lane,k];
            stroke.color=new Color(.04f,.34f,.22f,Mathf.Clamp01((gap-7)/7)*.9f);
            stroke.rectTransform.sizeDelta=new Vector2(k==0?Mathf.Max(0,length):13,3);
            stroke.rectTransform.anchoredPosition=new Vector2(tip+(k==0?length*.5f:5),k==0?0:k==1?3.5f:-3.5f);
        }
    }
    void LateUpdate(){
        if(!receiver || !stage || disperse>=1)return;
        float dt=Time.deltaTime;
        lossReveal=Mathf.Min(1,lossReveal+dt*1.45f);
        if(appear>0)appear=Mathf.Min(1,appear+dt*1.5f);
        if(dissolving)disperse=Mathf.Min(1,disperse+dt*2);
        var target=receiver.transform.position;
        float scale=scrollCanvas.GetComponent<Canvas>().scaleFactor;
        for(int i=5;i<7;i++)if(marks[i]){
            var tip=target+Vector3.up*4.15f;
            Place(i,tip,(i-5.5f)*112,lossReveal,Accent,scale);
        }
        for(int lane=0;lane<2;lane++){
            int bits=groups[lane];
            if(bits==0)continue;

            int pending=bits&~delivered;
            int active=pending & -pending;
            var body=stones[lane];
            bool ready=active!=0 && carriers[lane].activeInHierarchy;
            bool guiding=ready && !Presenting && !IsOpen && !dissolving && !body.isKinematic;
            if(prints[lane].gameObject.activeSelf!=guiding)prints[lane].gameObject.SetActive(guiding);
            if(ready && !body.isKinematic){
                var pos=body.position;
                pos.z=lanes[lane].z;
                pos.x=Mathf.Clamp(pos.x,target.x,lanes[lane].x+.45f);
                body.position=pos;
                // The visible print is the finish line, ahead of the original NPC trigger.
                if(guiding && pos.x<=target.x+PrintX){
                    receiver.AcceptShuGift(carriers[lane]);
                    prints[lane].gameObject.SetActive(false);
                    ready=false;
                }
            }
            int count=0;
            for(int b=bits;b!=0;b&=b-1)count++;
            int slot=0;
            for(int i=0;i<5;i++){
                int bit=1<<i;
                if((bits&bit)==0)continue;
                float offset=(slot++-(count-1)*.5f)*92f;
                if((delivered&bit)!=0){
                    arrival[i]=Mathf.Min(1,arrival[i]+dt*2);
                    float t=Mathf.SmoothStep(0,1,arrival[i]);
                    var end=target+new Vector3(-4.1f,lane==0?1.68f:-.49f,0);
                    Place(i,Vector3.Lerp(contact[i],end,t),offset*t,appear,Color.Lerp(Ink,new Color(.105f,.42f,.30f),t),scale);
                }else if(ready && bit==active){
                    Place(i,body.position+Vector3.up*InkHeight,0,appear,Ink,scale);
                    if(guiding)Guide(lane,marks[i],target,scale);
                }
            }
        }
    }
    void Place(int i,Vector3 position,float offset,float t,Color c,float scale){
        var p=(Vector2)stage.WorldToScreenPoint(position)/scale;
        var m=marks[i];
        m.rectTransform.anchoredPosition=p+Vector2.right*offset;
        // Only the row anchor follows the scene. Ink fades at its native UI size.
        c.a=t*(1-disperse);
        m.color=c;
    }
}
}