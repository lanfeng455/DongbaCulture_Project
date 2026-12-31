using UnityEngine;
using UnityEngine.UI;
using Ivan.Puzzle;
using Ivan.Scroll;
using static DongbaPrototype.DongbaUIStyle;

namespace DongbaPrototype {
// Project the interpolated ink only after the camera has followed the player.
[DefaultExecutionOrder(2000)]
public sealed partial class MemoryScroll {
    public bool Presenting {get;private set;}
    public bool HasSigns => Mask!=0;
    RectTransform scrollCanvas;
    PushCollector receiver;
    readonly GameObject[] carriers=new GameObject[5];
    bool answering;
    readonly float[] arrival=new float[5];
    const float InkHeight=.86f;
    int totalSigns;
    float lossAlpha=1;
    static readonly Color PushInk=new Color(.74f,.23f,.055f,1f);
    readonly Vector3[] previousPosition=new Vector3[5];
    readonly float[] pushedUntil=new float[5];
    internal bool RestingInk(int id)=>marks[id] && marks[id].color==Ink;
    internal bool PushVisible(int id)=>marks[id] && marks[id].color.r>.65f && marks[id].color.g<.3f && marks[id].color.a>.8f;
    readonly Vector3[] touch=new Vector3[5];
    internal float LossAlpha=>lossAlpha;
    internal bool Offering=>receiver && receiver.Count<2;
    internal int SignCount=>totalSigns;
    internal int ReceivedSigns=>receiver?Mathf.Max(0,receiver.Count-2):0;
    // Both push lanes meet at the visible figure, above the original offering trigger.
    static Vector3 ShuHands(Vector3 target)=>target+new Vector3(.82f,-.16f,0);
    internal int Delivered=>delivered;
    readonly Rigidbody[] stones=new Rigidbody[5];
    readonly int[] groups=new int[5];
    readonly RawImage[] marks=new RawImage[7];
    readonly Vector3[] lanes=new Vector3[5];
    Camera stage;
    int delivered;
    float appear,lossReveal,disperse;
    bool dissolving;
    public bool Exchanging=>receiver!=null && !Offering && laidOut && !receiver.IsCompleted;
    public bool Answered=>delivered!=0;
    internal bool ExchangeComplete=>receiver && receiver.IsCompleted;
    internal static MemoryScroll ForShu(StorySequencePlayer sequence){
        if(sequence.gameObject.scene.name!=NativeBeatExit.ShuScene || MRPuzzleInput.Active)return null;
        foreach(var root in sequence.gameObject.scene.GetRootGameObjects())
            if(root.TryGetComponent<MemoryScroll>(out var s) && s.record!=null)return s;
        return null;
    }

    // Journal categories for legacy save checks.
    const int ForestSigns=(1<<(int)Sign.Divide)|(1<<(int)Sign.See);
    const int AnimalSigns=(1<<(int)Sign.Separate)|(1<<(int)Sign.Hear)|(1<<(int)Sign.Pick);
    internal static int Group(int mask,int lane){
        int axe=mask&ForestSigns,care=mask&AnimalSigns;
        return lane==0?(axe!=0?axe:care):(axe!=0?care:0);
    }
    internal static string Reply(int group,bool zh,int received=1){
        if(received>=3)switch(group){
            case 1:return zh?"你急着赶路，还肯停下来送两条蛇回家。":"You were in a hurry, yet you stopped to help both snakes home.";
            case 2:return zh?"白狐那句话，你一路都记着呢。":"You carried the fox's words all this way.";
            case 4:return zh?"黑熊和白猪的孩子，都吃上栗子了？":"Did the bear cubs and the piglets all get some chestnut?";
            case 8:return zh?"赶着来找你爹，还惦着松鼠怎么过冬。":"Even in your hurry to find your father, you thought of the squirrel's winter.";
            case 16:return zh?"神鸟借你眼睛的时候，你看见了什么？":"What did you see through the sacred bird's eyes?";
        }
        switch(group){
            case 1:return zh?"两条蛇缠在一起，挡了你的路。你怎么没动斧头？":"Two snakes blocked your path. Why didn't you reach for your axe?";
            case 2:return zh?"白狐问过你一句话。还记得吗？":"The white fox asked you a question. Do you remember it?";
            case 4:return zh?"黑熊和白猪都说，那天它们听见了斧响。":"The bear and the boar both remember the sound of an axe.";
            case 8:return zh?"松鼠说，你还停下来替它找松子。那时你不急着赶路了？":"The squirrel says you searched the grass for its nuts. Weren't you in a hurry?";
            case 16:return zh?"神鸟把眼睛借给你，雾就散了？":"When the sacred bird lent you its eyes, did the mist lift?";
            default:return string.Empty;
        }
    }
    internal static string RecallAnswer(int group,bool zh){
        switch(group){
            case 1:return zh?"我只想过去。它们也想回家。":"I just wanted to get past. They wanted to get home.";
            case 2:return zh?"“杀一条蛇，也能过去吧？”……爹教我认路，它教我给别人留路。":"“Wouldn't killing one snake have cleared your path?” Dad taught me to find my way. The fox taught me to make way.";
            case 4:return zh?"嗯。这一斧下去，板栗分成了两半。两家的崽都有吃的了。":"Yes. One stroke split the chestnut in two. Both families could feed their young.";
            case 8:return zh?"急啊。可它一冬天的口粮，都散在那儿了。":"I was. But its whole winter was scattered in that grass.";
            case 16:return zh?"……松鼠说，它根本没看见雾。原来路一直都在。":"The squirrel said it saw no mist at all. The path had been there all along.";
            default:return string.Empty;
        }
    }
    async Awaitable Remember(int sign){
        await Speak("Shu",Reply(sign,true,ReceivedSigns),Reply(sign,false,ReceivedSigns));
        if(!this || !receiver || CurrentSceneSkip.Executing)return;
        await Speak("Gao",RecallAnswer(sign,true),RecallAnswer(sign,false));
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
        for(int i=0;i<2;i++){
            var body=stones[i];
            lanes[i]=new Vector3(target.x+3.8f,body.position.y,target.z+(i==0?1.55f:-1.55f));
            body.transform.position=body.position=lanes[i];
            previousPosition[i]=lanes[i];
            var feedback=carriers[i].GetComponentInChildren<PushableRock>();
            if(feedback)feedback.SetPushColor(PushInk);
            body.linearVelocity=Vector3.zero;
            body.constraints|=RigidbodyConstraints.FreezePositionZ;
            // One straight contact face per lane. Rounded gift colliders previously let the player slide past the ink.
            foreach(var old in body.GetComponentsInChildren<Collider>())if(!old.isTrigger)old.enabled=false;
            // As in DioramaObstacle, separate the ground contact from the tilted artwork.
            var anchor=new GameObject("Shu push face").transform;
            anchor.gameObject.layer=body.gameObject.layer;
            anchor.SetParent(body.transform,false);
            anchor.rotation=Quaternion.identity;
            faces[i]=anchor.gameObject.AddComponent<BoxCollider>();
            var sprite=feedback?feedback.GetComponent<SpriteRenderer>():null;
            if(!sprite)sprite=body.GetComponentInChildren<SpriteRenderer>();
            if(sprite && sprite.sprite){
                var bounds=sprite.bounds;
                var size=stage.WorldToScreenPoint(bounds.max)-stage.WorldToScreenPoint(bounds.min);
                FitFace(i,new Vector2(Mathf.Abs(size.x),Mathf.Abs(size.y)),Mathf.Clamp(bounds.center.x-body.transform.position.x,-.3f,.3f));
            }else FitFace(i,new Vector2(52,40));
            body.isKinematic=true;

        }
        for(int bits=Mask&31;bits!=0;bits&=bits-1)totalSigns++;
        receiver.SetShuGroupCount(2+totalSigns);
        receiver.ReceivedItem+=Received;
        lossReveal=0;
        for(int i=0;i<7;i++){
            if(i<5 && (Mask&(1<<i))==0)continue;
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
        await Speak("Shu","那天，我就在林子里。你们伐过的树，猎过的兽，我都记得。","I was in the forest that day. I remember the trees you felled and the animals you hunted.");
        if(!this || !receiver)return;
        for(int i=0;i<2;i++){
            stones[i].transform.position=stones[i].position=lanes[i];
            stones[i].isKinematic=false;
        }
        Physics.SyncTransforms();
        Presenting=false;
    }

    internal const float InkPassage=1.85f;
    internal const float OuterInkX=7.45f;
    async Awaitable Unfold(){
        answering=Presenting=true;
        // The collector deactivates the second gift after the callback.
        await Awaitable.NextFrameAsync();
        if(!this || !receiver)return;
        await Speak("Shu","白石……还有这片栗叶。黑熊和白猪怎么都肯替你说话？","A white stone… And a chestnut leaf. Why would both the bear and the boar speak for you?");
        if(!this || !receiver)return;
        lossReveal=Mathf.Max(lossReveal,1.83f);
        appear=.01f;
        await Speak("Gao","来这里的路上，我也遇见了它们。","I met them on my way here, too.");
        if(!this || !receiver)return;
        // Leave a central return path and a clear approach behind every sign.
        int slot=0;
        for(int i=0;i<5;i++){
            if((Mask&(1<<i))==0)continue;
            float row=slot-(totalSigns-1)*.5f;
            // Three near signs and two in the gaps behind them. Each has its own straight path.
            float x=totalSigns<3?5.2f:((slot&1)==0?4.35f:OuterInkX);
            slot++;
            float z;
            if((totalSigns&1)==0)z=InkPassage+row*1.80f+Mathf.Sign(row)*.52f;
            // Keep the feather clear of the suspended father and the lowest row above the mountains.
            else z=InkPassage+(row>=0?1.17f+row*1.58f:.63f+row*1.80f);
            var p=receiver.transform.position+new Vector3(x,0,z);
            p.y=0;
            var token=new GameObject("Shu ink "+i);
            token.layer=faces[0].gameObject.layer;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(token,receiver.gameObject.scene);
            token.transform.position=lanes[i]=p;
            carriers[i]=token;
            groups[i]=1<<i;
            previousPosition[i]=p;
            pushedUntil[i]=0;
            faces[i]=token.AddComponent<BoxCollider>();
            var body=stones[i]=token.AddComponent<Rigidbody>();
            token.AddComponent<PushableRock>();
            // Ink should stop near the point of release, even between neighbouring rows.
            body.linearDamping=32f;
            body.mass=.75f;
            FitInk(i,i,scrollCanvas.GetComponent<Canvas>().scaleFactor);
        }
        laidOut=true;
        answering=Presenting=false;
    }
    readonly BoxCollider[] faces=new BoxCollider[5];
    // Use the artwork width like the chestnut puzzle. The ink is canvas-sized,
    // so its footprint must be projected onto the ground, not inherited from the gift.
    readonly Vector2[] giftPixels=new Vector2[5];
    readonly float[] giftOffsets=new float[5];
    void FitFace(int lane,Vector2 pixels,float offsetX=0){
        var box=faces[lane];
        var p=stones[lane].position;
        var origin=stage.WorldToScreenPoint(p);
        float dx=Mathf.Abs(stage.WorldToScreenPoint(p+Vector3.right).x-origin.x);
        float dz=Mathf.Abs(stage.WorldToScreenPoint(p+Vector3.forward).y-origin.y);
        float width=Mathf.Clamp(pixels.x/Mathf.Max(dx,1),.55f,1.75f);
        float depth=Mathf.Clamp(pixels.y/Mathf.Max(dz,1)*.76f,.68f,1.32f);
        // Parent artwork can keep swaying and scaling after the exchange starts.
        if(Offering){giftPixels[lane]=pixels;giftOffsets[lane]=offsetX;}
        if(Quaternion.Angle(box.transform.rotation,Quaternion.identity)>.01f)
            box.transform.rotation=Quaternion.identity;
        var s=box.transform.lossyScale;
        var center=box.transform.InverseTransformVector(new Vector3(offsetX,.8f,0));
        var size=new Vector3(width/Mathf.Abs(s.x),1.6f/Mathf.Abs(s.y),depth/Mathf.Abs(s.z));
        if((box.center-center).sqrMagnitude>1e-8f)box.center=center;
        if((box.size-size).sqrMagnitude>1e-8f)box.size=size;
    }
    void FitInk(int lane,int sign,float scale){
        FitFace(lane,marks[sign].rectTransform.rect.size*scale);
    }
    bool laidOut;
    internal Rigidbody InkBody(int sign)=>laidOut && groups[sign]!=0 && (delivered&(1<<sign))==0?stones[sign]:null;
    void Received(GameObject item){
        if(receiver.Count<=2){
            if(receiver.Count==2 && totalSigns>0)_=Unfold();
            return;
        }
        int sign=System.Array.IndexOf(carriers,item);
        if(sign<0)return;
        DongbaStoryBgm.Recall(sign);
        int group=1<<sign;
        touch[sign]=stones[sign].transform.position+Vector3.up*InkHeight;
        arrival[sign]=-.32f;
        delivered|=group;
        var forest=FindFirstObjectByType<ObliqueForest>(FindObjectsInactive.Include);
        if(forest!=null)forest.ShownToShu=delivered;
        if(!receiver.IsCompleted)_=Respond(group);
        else lastGroup=group;
    }
    int lastGroup;
    async Awaitable Respond(int group){
        answering=Presenting=true;
        try{
            await Remember(group);
        }
        finally{if(this)answering=Presenting=false;}
    }
    internal bool ReadingHearthAnswer {get;private set;}
    internal async Awaitable Conclude(){
        while(this && answering)await Awaitable.NextFrameAsync();
        if(!this)return;
        Presenting=true;
        if(lastGroup!=0)await Remember(lastGroup);
        if(!this)return;
        recalling=true;
        foreach(var root in gameObject.scene.GetRootGameObjects())
            if(root.GetComponentInChildren<DynamicMask>() is DynamicMask mask)mask.RememberForest();
        await Speak("Shu","那天，你和你爹扛着猎物回了家。后来呢？","That day you and your father carried your catch home. What happened then?");
        if(!this)return;
        await Speak("Gao","那时候，我只想着早点回家。","Back then, all I could think about was getting home.");
        if(!this)return;
        await Speak("Gao","后来爹不在了。我天天守着火塘，等他回来。","Then Dad was gone. Every day I sat by the fire, waiting for him.");
        if(!this)return;
        await Speak("Gao","我才知道，等一个人回来，要等那么久。","I never knew how long it could take to wait for someone.");
        if(!this)return;
        ReadingHearthAnswer=true;
        var tail=DongbaStoryBgm.PauseBeforeVoice(this);
        try{
            await Speak("Gao","那天我们猎走的那些兽……也有谁在等它们回家吧。","The animals we took that day… Someone must have been waiting for them to come home, too.");
        }finally{ReadingHearthAnswer=false;}
        await tail;
    }
    internal async Awaitable ReleaseFather(){
        recalling=false;
        DongbaStoryBgm.Recognize();
        foreach(var root in gameObject.scene.GetRootGameObjects())
            if(root.GetComponentInChildren<DynamicMask>() is DynamicMask lightMask)lightMask.OpenHearth();
        dissolving=true;
        float released=Time.time;
        await Speak("Shu","高勒趣，带你爹回家吧。","Gaolequ, take your father home.");
        // The standing father appears 1.5 s into the authored drop.
        while(this && !CurrentSceneSkip.Executing && Time.time-released<2f)await Awaitable.NextFrameAsync();
        if(this)Presenting=false;
    }
    bool recalling;
    float ghostInk;
    void LateUpdate(){
        if(!receiver || !stage || disperse>=1)return;
        float dt=Time.deltaTime;
        lossReveal=Mathf.Min(3f,lossReveal+dt);
        if(appear>0)appear=Mathf.Min(1,appear+dt*1.5f);
        if(dissolving)disperse=Mathf.Min(1,disperse+dt*2);
        var target=receiver.transform.position;
        float scale=scrollCanvas.GetComponent<Canvas>().scaleFactor;
        // Both accusations start at the same point where Shu receives the answers.
        var hands=ShuHands(target);
        float strength=totalSigns>0?1f-(float)ReceivedSigns/totalSigns:1f;
        lossAlpha=Mathf.MoveTowards(lossAlpha,strength,dt/(.6f*Mathf.Max(1,totalSigns)));
        ghostInk=Mathf.MoveTowards(ghostInk,recalling?.31f:0,dt*.22f);
        for(int i=5;i<7;i++)if(marks[i]){
            float delay=i==6 && marks[5] ? .38f : 0;
            float age=Mathf.Max(0,lossReveal-delay);
            float travel=Mathf.SmoothStep(0,1,(age-.08f)/1.2f);
            float phase=Time.time*14f+i*3;
            float shake=travel*lossAlpha;
            float drift=(i==5?-92f:38f)*travel+shake*(1.9f*Mathf.Sin(phase)+.8f*Mathf.Sin(phase*1.7f));
            Place(i,hands,drift,Mathf.Clamp01(age/.14f)*Mathf.Max(lossAlpha,ghostInk),recalling || dissolving?Ink:Accent,scale,158f*travel+shake*1.6f*Mathf.Cos(phase*1.34f));
        }
        if(!Offering && !laidOut)return;
        for(int lane=0;lane<(Offering?2:5);lane++){
            int bits=groups[lane];
            if(!Offering && bits==0)continue;

            int pending=bits&~delivered;
            int active=pending & -pending;
            var body=stones[lane];
            bool ready=(Offering || active!=0) && carriers[lane].activeInHierarchy;
            if(ready && !body.isKinematic){
                var pos=body.position;
                if(Offering){
                    pos.z=lanes[lane].z;
                    pos.x=Mathf.Clamp(pos.x,target.x,lanes[lane].x+.45f);
                }else{
                    // Leave room to walk around a displaced sign and push it back.
                    pos.z=Mathf.Clamp(pos.z,target.z-4.5f,target.z+9f);
                    pos.x=Mathf.Clamp(pos.x,target.x,target.x+OuterInkX+3f);
                }
                if(body.position!=pos)body.position=pos;
                var delta=pos-previousPosition[lane];
                if(delta.x*delta.x+delta.z*delta.z>1e-7f)pushedUntil[lane]=Time.time+.14f;
                previousPosition[lane]=pos;
                if(!Offering && !answering && pos.x<=target.x+1.78f){
                    receiver.AcceptShuGift(carriers[lane]);
                    ready=false;
                }
            }
            if(Offering){
                if(ready)FitFace(lane,giftPixels[lane],giftOffsets[lane]);
                continue;
            }
            for(int i=0;i<5;i++){
                int bit=1<<i;
                if((bits&bit)==0)continue;
                if((delivered&bit)!=0){
                    arrival[i]=Mathf.Min(1,arrival[i]+dt*1.35f);
                    float t=Mathf.SmoothStep(0,1,arrival[i]);
                    var inkColor=new Color(.105f,.42f,.30f);
                    Place(i,Vector3.Lerp(touch[i],hands,Mathf.SmoothStep(0,1,Mathf.Clamp01(1+arrival[i]*3.125f))),0,appear*(1-t),inkColor,scale);
                }else if(ready && bit==active){
                    FitInk(lane,i,scale);
                    var position=body.transform.position+Vector3.up*InkHeight;
                    bool pushing=Time.time<pushedUntil[lane];
                    Place(i,position,0,appear,pushing?PushInk:Ink,scale);
                }
            }
        }
    }
    void Place(int i,Vector3 position,float offset,float t,Color c,float scale,float rise=0){
        var p=(Vector2)stage.WorldToScreenPoint(position)/scale;
        var m=marks[i];
        m.rectTransform.anchoredPosition=p+new Vector2(offset,rise);
        // Only the row anchor follows the scene. Ink fades at its native UI size.
        c.a=t*(1-disperse);
        m.color=c;
    }
}
}