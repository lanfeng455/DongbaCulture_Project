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
    // Both push lanes meet at the visible figure, above the original offering trigger.
    static Vector3 ShuHands(Vector3 target)=>target+new Vector3(.82f,-.16f,0);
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
    const int ForestSigns=(1<<(int)Sign.Divide)|(1<<(int)Sign.See);
    const int AnimalSigns=(1<<(int)Sign.Separate)|(1<<(int)Sign.Hear)|(1<<(int)Sign.Pick);
    internal static int Group(int mask,int lane){
        int axe=mask&ForestSigns,care=mask&AnimalSigns;
        return lane==0?(axe!=0?axe:care):(axe!=0?care:0);
    }
    internal static string Reply(int group,bool zh){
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
        await Speak("Shu",Reply(sign,true),Reply(sign,false));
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
        if((Mask&96)==96)
            await Speak("Shu","那天，我就在林子里。树倒下的声音，猎物逃跑的脚步声……我都记得。","I was there in the forest. I remember the trees falling, the sound of animals running away…");
        else if((Mask&32)!=0)
            await Speak("Shu","那天，我就在林子里。那一声声斧响，我都记得。","I was there in the forest. I remember every blow of the axe.");
        else if((Mask&64)!=0)
            await Speak("Shu","那天，我就在林子里。我听见它们拼命逃跑的脚步声。","I was there in the forest. I heard the animals running for their lives.");
        else await Speak("Shu","那天我就在林子里。一路走来，你又看见了什么？","I was there in the forest. What else did you see on the way here?");
        if(!this || !receiver)return;
        await Speak("Shu","白石……还有这片栗叶。黑熊和白猪怎么都肯替你说话？","A white stone… And a chestnut leaf. Why would both the bear and the boar speak for you?");
        if(!this || !receiver)return;
        lossReveal=Mathf.Max(lossReveal,1.83f);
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
        arrival[sign]=-.32f;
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
            await Remember(group);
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
        await Remember(lastGroup);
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
        lossReveal=Mathf.Min(3f,lossReveal+dt);
        if(appear>0)appear=Mathf.Min(1,appear+dt*1.5f);
        if(dissolving)disperse=Mathf.Min(1,disperse+dt*2);
        var target=receiver.transform.position;
        float scale=scrollCanvas.GetComponent<Canvas>().scaleFactor;
        // Both accusations start at the same point where Shu receives the answers.
        var hands=ShuHands(target);
        for(int i=5;i<7;i++)if(marks[i]){
            float delay=i==6 && marks[5] ? .38f : 0;
            float age=Mathf.Max(0,lossReveal-delay);
            float travel=Mathf.SmoothStep(0,1,(age-.08f)/1.2f);
            float fade=Mathf.SmoothStep(1,0,(age-1.45f)/.58f);
            float drift=(i==5?-85f:45f)*travel;
            Place(i,hands,drift,Mathf.Clamp01(age/.14f)*fade,Accent,scale,168f*travel+26f*(1-fade));
        }
        for(int lane=0;lane<2;lane++){
            int bits=groups[lane];
            if(bits==0)continue;

            int pending=bits&~delivered;
            int active=pending & -pending;
            var body=stones[lane];
            bool ready=active!=0 && carriers[lane].activeInHierarchy;
            if(ready && !body.isKinematic){
                var pos=body.position;
                pos.z=lanes[lane].z;
                pos.x=Mathf.Clamp(pos.x,target.x,lanes[lane].x+.45f);
                body.position=pos;
            }
            for(int i=0;i<5;i++){
                int bit=1<<i;
                if((bits&bit)==0)continue;
                if((delivered&bit)!=0){
                    arrival[i]=Mathf.Min(1,arrival[i]+dt*2);
                    float t=Mathf.SmoothStep(0,1,arrival[i]);
                    var inkColor=Color.Lerp(Ink,new Color(.105f,.42f,.30f),Mathf.Clamp01(1+arrival[i]*3));
                    Place(i,hands,0,appear*(1-t),inkColor,scale);
                }else if(ready && bit==active){
                    var home=lanes[lane];
                    float push=Mathf.InverseLerp(home.x,target.x+1.35f,body.position.x);
                    var position=Vector3.Lerp(home+Vector3.up*InkHeight,ShuHands(target),push);
                    position.x+=Mathf.Max(0,body.position.x-home.x);
                    Place(i,position,0,appear,Ink,scale);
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