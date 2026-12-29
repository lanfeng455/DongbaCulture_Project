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
    GameObject whiteStone;
    bool answering;
    Vector3 author;
    readonly float[] arrival=new float[2];
    readonly Vector3[] contact=new Vector3[2];
    internal int Delivered=>delivered;
    readonly Rigidbody[] stones=new Rigidbody[2];
    readonly int[] groups=new int[2];
    readonly RawImage[] marks=new RawImage[7];
    // Back to front: cast shadow, carved edge, light on the upper lip.
    readonly RawImage[,] relief=new RawImage[5,7];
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
        if((group&20)==20)return zh?"还是那把斧头……这一次，你却用它分开了一颗板栗。":"The very same axe… This time you used it to split a chestnut.";
        if((group&11)==11)return zh?"你解开了两条蛇，又帮松鼠拾了松子。难怪它们愿意帮你。":"You freed the snakes and gathered nuts for the squirrel. No wonder they helped you.";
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
        whiteStone=stone;
        author=gate.transform.position;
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
        for(int i=0;i<7;i++){
            if((Mask&(1<<i))==0)continue;
            if(i<5){
                for(int layer=0;layer<7;layer++){
                    var part=relief[i,layer]=Brush(scrollCanvas,0,0);
                    part.rectTransform.anchorMin=part.rectTransform.anchorMax=Vector2.zero;
                    Fit(part,Glyph(i),66,62);
                    part.color=Color.clear;
                }
            }
            var image=marks[i]=Brush(scrollCanvas,0,0);
            image.name="Witness "+Chinese[i];
            image.rectTransform.anchorMin=image.rectTransform.anchorMax=Vector2.zero;
            Fit(image,Glyph(i),i>=5?95:66,i>=5?83:62);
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
        receiver.SetShuGroupCount(groups[1]==0?1:2);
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
        int lane=item==whiteStone?0:1;
        int group=groups[lane];
        contact[lane]=stones[lane].position+Vector3.up;
        delivered|=group;
        var forest=FindFirstObjectByType<ObliqueForest>(FindObjectsInactive.Include);
        if(forest!=null)forest.ShownToShu=delivered;
        if(!receiver.IsCompleted)_=Respond(group);
        else lastGroup=group;
    }
    int lastGroup;
    async Awaitable Respond(int group){
        answering=Presenting=true;
        try{await Speak("Shu",Reply(group,true),Reply(group,false));}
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
    void LateUpdate(){
        if(!receiver || !stage || disperse>=1)return;
        float dt=Time.deltaTime;
        lossReveal=Mathf.Min(1,lossReveal+dt*1.45f);
        if(appear>0)appear=Mathf.Min(1,appear+dt*1.5f);
        if(dissolving)disperse=Mathf.Min(1,disperse+dt*2);
        var target=receiver.transform.position;
        float scale=scrollCanvas.GetComponent<Canvas>().scaleFactor;
        for(int i=5;i<7;i++)if(marks[i]){
            var tip=target+Vector3.up*(.65f+2.7f*lossReveal)+Vector3.right*((i-5.5f)*1.8f*lossReveal);
            Place(i,tip,0,lossReveal,Accent,scale);
        }
        for(int lane=0;lane<2;lane++){
            int bits=groups[lane];
            if(bits==0)continue;
            bool received=(delivered&bits)!=0;
            var body=stones[lane];
            if(!body)continue;
            var pos=body.position;
            if(!received && !body.isKinematic){
                // A shallow track keeps a sideways push from wedging a sign behind the fire.
                var home=lanes[lane];
                pos.z=home.z;
                pos.x=Mathf.Clamp(pos.x,target.x,home.x+.45f);
                body.position=pos;
            }
            if(received){
                arrival[lane]=Mathf.Min(1,arrival[lane]+dt*2);
                float t=Mathf.SmoothStep(0,1,arrival[lane]);
                pos=Vector3.Lerp(contact[lane],target+new Vector3(-3.48f,lane==0?1.68f:-.49f,0),t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*2);
            }
            else pos=Vector3.Lerp(author,pos,Mathf.SmoothStep(0,1,appear))+Vector3.up*(1.48f+.07f*Mathf.Sin(Time.time*3));
            int count=0;
            for(int i=0;i<5;i++)if((bits&(1<<i))!=0)count++;
            int n=0;
            for(int i=0;i<5;i++)if((bits&(1<<i))!=0 && marks[i]){
                float lift=received?Mathf.SmoothStep(0,1,arrival[lane]):0;
                float spacing=Mathf.Lerp(72,88,lift);
                float offset=(n++-(count-1)*.5f)*spacing;
                Place(i,pos,offset,appear,Color.Lerp(Ink,new Color(.105f,.42f,.30f),lift),scale);
                if(received)RaiseInk(i,lift);
            }
        }
    }
    void RaiseInk(int i,float lift){
        var face=marks[i];
        var rect=face.rectTransform;
        float pulse=Mathf.Sin(Time.time*1.65f+i*.42f);
        float depth=lift*(1-disperse);
        rect.anchoredPosition+=Vector2.up*(depth*2.3f*pulse);
        rect.localScale*=1+lift*.23f;
        var edge=new Vector2(2.6f,-4.1f)*depth;
        for(int layer=0;layer<7;layer++){
            var part=relief[i,layer];
            var r=part.rectTransform;
            r.localScale=rect.localScale;
            Vector2 delta;
            Color tint;
            if(layer<2){
                delta=new Vector2(6+layer,-10-layer*2-pulse*1.6f)*depth;
                tint=new Color(.13f,.10f,.055f,layer==0?.21f:.11f);
            }else if(layer==6){
                delta=-edge*.23f;
                tint=new Color(.76f,.9f,.62f,.94f);
            }else{
                delta=edge*((6-layer)*.25f);
                tint=Color.Lerp(new Color(.025f,.105f,.085f),new Color(.05f,.27f,.20f),(layer-2)/3f);
            }
            r.anchoredPosition=rect.anchoredPosition+delta;
            tint.a*=depth;
            part.color=tint;
        }
    }
    void Place(int i,Vector3 position,float offset,float t,Color c,float scale){
        var p=(Vector2)stage.WorldToScreenPoint(position)/scale;
        var m=marks[i];
        m.rectTransform.anchoredPosition=p+new Vector2(offset,24*(1-t));
        m.rectTransform.localScale=Vector3.one*(.6f+.4f*t);
        c.a=t*(1-disperse);
        m.color=c;
    }
}
}