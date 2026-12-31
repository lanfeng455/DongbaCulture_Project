using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Ivan.Puzzle;
using Ivan.Scroll;
using Ivan.Diorama;
namespace DongbaPrototype { public partial class ObliqueForest {
    static void AddedMove(bool mr,Keyboard keyboard,bool moving){
#if UNITY_EDITOR
        if(mr){MRPuzzleInput.TestMove=moving?Vector2.right:Vector2.zero;return;}
#endif
        if(keyboard!=null)InputSystem.QueueStateEvent(keyboard,moving?new KeyboardState(Key.D):new KeyboardState());
    }
    IEnumerator AddedWait(Func<bool> condition,float timeout=30){float until=Time.realtimeSinceStartup+timeout;while(!condition()&&Time.realtimeSinceStartup<until)yield return null;}
    int recalledAnswers,recallCount;
    static string SpokenWords(string line){
        // DialogueDisplay.FormatLine prefixes the localized speaker and markup.
        int end=line.IndexOf("</size>\n",StringComparison.Ordinal);
        return end<0?line:line.Substring(end+8);
    }
    IEnumerator InspectMemoryLine(int bit,bool question){
        var panel=DialogueDisplay.Instance;
        string file=(question?"ask-":"recall-")+bit;
        var locale=DongbaLanguage.Current;
        yield return SecondShot(file);
        try{
            DongbaLanguage.Set(DongbaLanguage.Chinese?DongbaLocale.English:DongbaLocale.Chinese,false);
            yield return null;
            string translated=question?MemoryScroll.Reply(bit,DongbaLanguage.Chinese,FindFirstObjectByType<NativeBeatExit>().Offerings.Count-2):MemoryScroll.RecallAnswer(bit,DongbaLanguage.Chinese);
            SecondAssert(SpokenWords(panel.SubtitleText.text)==translated && !panel.SubtitleText.isTextTruncated,"Alternate language fits "+file);
            yield return SecondShot(file+"-translated");
        }finally{DongbaLanguage.Set(locale,false);}
    }
    static bool RecordingRise=>Array.IndexOf(Environment.GetCommandLineArgs(),"--record-climax")>=0;
    ChapterVideoCapture riseFilm;
    IEnumerator FinishAuthoredDialogue(){
        float until=Time.realtimeSinceStartup+(riseFilm?50:30);
        float quiet=0;
        string previousLine=null;
        while(Time.realtimeSinceStartup<until){
            bool running=false;foreach(var s in FindObjectsByType<StorySequencePlayer>(FindObjectsSortMode.None))running|=s.SequenceRunning;
            if(!running&&(DialogueDisplay.Instance==null||!DialogueDisplay.Instance.IsPlaying)&&!CurrentSceneSkip.Executing)break;
            if(SceneManager.GetActiveScene().name==NativeBeatExit.ShuScene && Array.IndexOf(Environment.GetCommandLineArgs(),"--exchange-dialogue-check")>=0){
                if(DongbaStoryBgm.Ensure(this).ScoreAtRest)quiet+=Time.deltaTime;
                var panel=DialogueDisplay.Instance;
                if(panel!=null && panel.AcceptsManualAdvance){
                    if(riseFilm){yield return null;while(panel.IsTyping)yield return null;}
                    else panel.CompleteCurrentLine();
                    yield return new WaitForSecondsRealtime(.16f);
                    var line=SpokenWords(panel.SubtitleText.text);
                    if(line.Contains("带你爹回家吧")){
                        SecondAssert(previousLine!=null && previousLine.Contains("等它们回家吧"),"Recognition answers Gao directly");
                        float fade= DongbaStoryBgm.Ensure(this).LastFadeDuration;
                        SecondAssert(fade>=2.39f && fade<2.5f,"Long score fade under Gao's answer "+fade);
                        SecondAssert(quiet>=.56f && quiet<.9f,"Score fully silent before recognition "+quiet);
                        yield return new WaitForSecondsRealtime(.6f);
                        SecondAssert(DongbaStoryBgm.Ensure(this).PlayingCue(MusicScene.Vocal),"Voice on recognition");
                        var drop=FindFirstObjectByType<FatherDropAnimation>();
                        SecondAssert(drop && drop.BindingReleased,"Father released with the vocal");
                        yield return SecondShot("recognition");
                    }
                    previousLine=line;
                    if(riseFilm)yield return new WaitForSecondsRealtime(line.Contains("带你爹回家吧")?1.35f:Mathf.Clamp(line.Length*.035f,.55f,1.25f));
                    for(int bit=1;bit<=16;bit<<=1){
                        if(line==MemoryScroll.RecallAnswer(bit,DongbaLanguage.Chinese)){
                            recallCount++;recalledAnswers|=bit;
                            if(!riseFilm)yield return InspectMemoryLine(bit,false);
                        }
                    }
                    if(line.Contains("只放一个人"))SecondAssert(false,"Unexpected second bargain");
                    string beat=line.Contains("这些年")?"years":line.Contains("只放一个人")?"choice":
                        line.Contains("谁去照看")?"release":line.Contains("脚底下轻飘飘")?"unsteady":
                        line.Contains("跟着你的脚印")?"footsteps":line.Contains("魂散在山里")?"soul":null;
                    if(beat!=null)yield return SecondShot("story-"+beat);
                    if(line.Contains("就在林子里") || line.Contains("来这里的路上") || line.Contains("等一个人回来") || line.Contains("那些小崽")){
                        if(line.Contains("就在林子里")){
                            yield return SecondShot("shu-ink-source");
                            yield return new WaitForSecondsRealtime(.38f);
                            yield return SecondShot("shu-ink-flight");
                        }
                        yield return new WaitForSecondsRealtime(.8f);
                        yield return SecondShot(line.Contains("就在林子里")?"shu-accuses":line.Contains("等一个人回来")?"shu-hearth":line.Contains("那些小崽")?"shu-vow":"shu-answer");
                    }
                    yield return PressStoryKey(Key.Enter);
                }
            }else if(CurrentSceneSkip.Available&&!CurrentSceneSkip.Executing)FindFirstObjectByType<CurrentSceneSkip>()?.Skip();
            yield return null;
        }
    }
    static StorySequencePlayer AddedSequence(string name){foreach(var s in FindObjectsByType<StorySequencePlayer>(FindObjectsInactive.Include,FindObjectsSortMode.None))if(s.name==name)return s;return null;}
    static void PutBody(Rigidbody body,Vector3 point){body.linearVelocity=Vector3.zero;body.position=point;body.transform.position=point;Physics.SyncTransforms();}
    IEnumerator EnterAddedSequence(string name,Action<bool,string> check){
        var s=AddedSequence(name);check(s!=null&&s.gameObject.activeInHierarchy,"Active authored Beat6 cue: "+name);if(s==null)yield break;
        var actor=FindFirstObjectByType<DioramaPlayerController>();var body=actor.GetComponent<Rigidbody>();
        var col=s.GetComponent<Collider>();var p=col!=null?col.bounds.center:s.transform.position;p.y=0;
        PutBody(body,p+Vector3.left*3);yield return new WaitForFixedUpdate();PutBody(body,p);yield return new WaitForFixedUpdate();
        yield return AddedWait(()=>s.HasFired,3);check(s.HasFired,"Walking into trigger fires "+name);
        yield return null;yield return FinishAuthoredDialogue();
    }
    IEnumerator GuidePointer(Mouse mouse,Vector2 location,bool held){
        InputSystem.QueueStateEvent(mouse,new MouseState{position=location}.WithButton(MouseButton.Left,held));
        yield return null;yield return null;
    }
    IEnumerator VerifyGuide(RescueFatherCutscene guide,Action<bool,string> check,Func<string,IEnumerator> shot){
        var mouse=Mouse.current??InputSystem.AddDevice<Mouse>();
        var target=guide.LampScreen(-1);
        var parking=target+new Vector2(196,-224);
        yield return GuidePointer(mouse,parking,false);
        yield return AddedWait(()=>guide.showTime>1.68f,4);
        check(guide.gathered==0&&!guide.handed,"Opening begins without player input");
        yield return shot("walk-approach");
        yield return AddedWait(()=>guide.pushFraction>.36f,7);
        yield return new WaitForEndOfFrame();
        Debug.Log($"Demo facing flip {playerImage.flipX} scale {body.lossyScale.x} time {guide.showTime}");
        check((playerImage.flipX?-1:1)*body.lossyScale.x>0,"First lamp pushed facing right");
        yield return shot("walk-push");
        var heldLamp=guide.LampScreen(2);
        yield return GuidePointer(mouse,heldLamp,true);
        yield return AddedWait(()=>guide.handed,7);
        Debug.Log($"Demo approach {guide.firstTravel}, push {guide.firstPush}, max return speed {guide.returnSpeed}");
        check(guide.firstTravel>1.95f&&guide.firstPush>=2.27f&&guide.returnSpeed<530,"Measured approach, push and return pacing");
        check(guide.handed&&guide.gathered==1,"Exactly one demonstration lamp");
        yield return shot("walk-handoff");
        yield return GuidePointer(mouse,heldLamp,false);
        yield return new WaitForSeconds(1.1f);
        check(guide.gathered==1&&Vector2.Distance(guide.LampScreen(2),heldLamp)<24,"Press before handoff cannot push on release");
        Vector2 old=guide.walker;
        yield return GuidePointer(mouse,parking+Vector2.left*285,false);
        yield return new WaitForSeconds(.55f);
        check(guide.walker.x<old.x-150&&guide.gathered==1,"Hero follows mouse without taking a second lamp");
        yield return shot("walk-follow");
        var right=guide.LampScreen(2);
        yield return GuidePointer(mouse,right,true);
        yield return GuidePointer(mouse,right+Vector2.down*164,true);
        yield return GuidePointer(mouse,right+Vector2.down*164,false);
        yield return new WaitForSeconds(.45f);
        check(guide.gathered==1&&Vector2.Distance(right,guide.LampScreen(2))<26,"Miss preserves demo and returns unseated lamp");
        yield return GuidePointer(mouse,right,false);
        yield return new WaitForSeconds(.72f);
        for(int j=1;j<=12;j++){
            yield return GuidePointer(mouse,Vector2.Lerp(right,target,j/12f),false);
            if(j==7){
                yield return new WaitForSeconds(.22f);
                yield return new WaitForEndOfFrame();
                Debug.Log($"Right facing flip {playerImage.flipX} scale {body.lossyScale.x}");
                check((playerImage.flipX?-1:1)*body.lossyScale.x<0,"Right lamp pushed facing left");
                yield return shot("walk-player-push");
            }
        }
        yield return AddedWait(()=>guide.gathered==2,3);
        check(guide.gathered==2,"Moving mouse inward pushes lamp without a click");
        yield return shot("walk-two");
        yield return PressStoryKey(Key.Digit3);
        check(guide.gathered==2,"Repeated lamp cannot count twice");
        var top=guide.LampScreen(1);
        yield return GuidePointer(mouse,top,true);
        yield return GuidePointer(mouse,Vector2.Lerp(top,target,.58f),true);
        yield return GuidePointer(mouse,target,true);
        yield return GuidePointer(mouse,target,false);
        yield return AddedWait(()=>guide.gathered==3,3);
        check(guide.gathered==3,"Drag final lamp into ring");
    }
    IEnumerator VerifyShu(Action<bool,string> check,Func<string,IEnumerator> shot){
        var gate=FindFirstObjectByType<NativeBeatExit>();
        var gifts=gate.Offerings;
        bool bilingual=true;
        foreach(var row in DialogueDisplay.Instance.Library.Entries)
            if(!string.IsNullOrWhiteSpace(row.chineseContent)&&string.IsNullOrWhiteSpace(row.content))bilingual=false;
        check(bilingual,"Fifth hill bilingual dialogue");
        yield return new WaitForSeconds(.8f);
        DialogueDisplay.Instance.CompleteCurrentLine();
        yield return new WaitForSeconds(.4f);
        yield return shot("shu-arrival");
        var label=FindFirstObjectByType<LocationLabelHUD>();
        check(label && label.CurrentLabel==(DongbaLanguage.Chinese?"第五座山":"Hill 5"),"Localized hill during arrival");
        check(GameObject.Find("Memory scroll")!=null,"Journal tab remains during dialogue");
        check(AddedSequence("Beat 7 Arrival").HasFired,"Arrival triggered");
        yield return FinishAuthoredDialogue();
        yield return EnterAddedSequence("Beat 7 CrossX Start",check);
        yield return new WaitForSeconds(1);
        yield return shot("shu-offering");
        var scroll=MemoryScroll.ForShu(AddedSequence("Beat 7 Father Reveal"));
        check(gifts && gifts.Count==0 && scroll && scroll.Offering,"Both gifts require a push");
        if(!gifts || !scroll)yield break;
        var conductor=FindFirstObjectByType<DongbaStoryBgm>();
        check(conductor!=null&&conductor.PlayingCue(MusicScene.Shu),"Shu music playing");

        var actor=FindFirstObjectByType<DioramaPlayerController>().GetComponent<Rigidbody>();
        var keyboard=Keyboard.current??InputSystem.AddDevice<Keyboard>();
        recallCount=recalledAnswers=0;
        int received=0;
        bool reverse=Array.IndexOf(Environment.GetCommandLineArgs(),"--reverse-ink")>=0;
        int expected=0;
        foreach(int index in reverse?new[]{-1,-2,4,0,3,1,2}:new[]{-2,-1,2,1,3,0,4}){
            if(RecordingRise && received==5 && !riseFilm){
                riseFilm=new GameObject("Recognition recording").AddComponent<ChapterVideoCapture>();
                riseFilm.Begin(SecondCheckFolder+"/climax");
                AudioListener.volume=1;
            }
            int round=index;
            string name=index<0?(index==-2?"白石":"金粮"):"Shu ink "+index;
            int pending=index<0?0:scroll.Mask&(1<<index);
            if(round>=0 && pending==0)continue;
            if(index>=0)for(int i=0;i<5;i++)
                check((scroll.InkBody(i)!=null)==((scroll.Mask&~expected&(1<<i))!=0),"Remaining ink "+i+" before "+index);
            yield return new WaitForSeconds(.15f);
            var gift=GameObject.Find(name);
            var rb=gift==null?null:gift.GetComponentInChildren<Rigidbody>();
            check(rb!=null&&!rb.isKinematic,"Physical ink group "+name);
            if(rb==null)yield break;
            if(index<0)check(Mathf.Abs(rb.position.z-gifts.transform.position.z-(index==-2?1.55f:-1.55f))<.05f,"Gift settled before approach "+index);
            Debug.Log($"Push start {actor.position} sign {rb.position} receiver {gifts.transform.position}");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--walk-to-ink-check")>=0){
                if(received>0){
                    float mid=gifts.transform.position.z+(index>=0?MemoryScroll.InkPassage:0);
                    float untilMid=Time.realtimeSinceStartup+2;
                    while(Mathf.Abs(actor.position.z-mid)>.14f && Time.realtimeSinceStartup<untilMid){
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(actor.position.z<mid?Key.W:Key.S));
                        yield return null;
                    }
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return new WaitForSeconds(.15f);
                }
                var goal=rb.position+Vector3.right*2;
                if(index>=0){
                    // Approach near signs via the aisle between columns.
                    goal.x=gifts.transform.position.x+(scroll.SignCount<3?7.1f:
                        rb.position.x-gifts.transform.position.x<6f?5.9f:MemoryScroll.OuterInkX+1.7f);
                }
                float end=Time.realtimeSinceStartup+5;
                while(Time.realtimeSinceStartup<end){
                    var diff=goal-actor.position;
                    if(Mathf.Abs(diff.x)<.2f && Mathf.Abs(diff.z)<.14f)break;
                    var direction=Mathf.Abs(diff.x)>=.2f?(diff.x>0?Key.D:Key.A):(diff.z>0?Key.W:Key.S);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(direction));
                    yield return null;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                check((goal-actor.position).magnitude<.4f,"Walk from scene to group "+name+" at "+actor.position);
            }else PutBody(actor,rb.position+Vector3.right*2);
            yield return new WaitForSeconds(.25f);
            if(round>=0){
                int waiting=0;
                while((pending&(1<<waiting))==0)waiting++;
                check(scroll.RestingInk(waiting),"Ink is black before pushing "+waiting);
            }
            var face=Array.Find(rb.GetComponentsInChildren<BoxCollider>(),b=>b.enabled&&!b.isTrigger);
            check(face && Array.FindAll(rb.GetComponentsInChildren<Collider>(),c=>c.enabled&&!c.isTrigger).Length==1,"One push face "+received);
            check(face && Mathf.Abs(face.bounds.center.z-rb.position.z)<.025f && face.bounds.size.z<=1.34f && Mathf.Abs(face.bounds.center.x-rb.position.x)<.05f,"Upright and aligned with lane "+received);
            if(face)Debug.Log($"Footprint {received} {face.bounds.size} center {face.bounds.center} player {actor.position}");
            yield return shot("aim-"+received);
            if(index>=0)check((rb.constraints&RigidbodyConstraints.FreezePositionZ)==0,"Vertical motion unlocked "+index);
            if(index==4 && Array.IndexOf(Environment.GetCommandLineArgs(),"--vertical-ink")>=0){
                IEnumerator WalkTo(Vector3 point){
                    float end=Time.realtimeSinceStartup+3;
                    while(Time.realtimeSinceStartup<end){
                        var diff=point-actor.position;
                        if(Mathf.Abs(diff.z)<.14f && Mathf.Abs(diff.x)<.14f)break;
                        var key=Mathf.Abs(diff.z)>=.14f?(diff.z>0?Key.W:Key.S):(diff.x>0?Key.D:Key.A);
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                        yield return null;
                    }
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return new WaitForSeconds(.14f);
                }
                var neighbours=new Vector3[4];
                for(int i=0;i<4;i++)if(scroll.InkBody(i))neighbours[i]=scroll.InkBody(i).position;
                foreach(int dir in new[]{-1,1}){
                    var side=rb.position-Vector3.forward*(dir*1.16f);
                    yield return WalkTo(side+Vector3.right*1.5f);
                    yield return WalkTo(side);
                    var start=rb.position;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(dir>0?Key.W:Key.S));
                    yield return AddedWait(()=>(rb.position.z-start.z)*dir>.55f,1.2f);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    check((rb.position.z-start.z)*dir>.5f && scroll.PushVisible(index),"Vertical push and orange "+dir+" from "+start+" to "+rb.position);
                    var release=rb.position;
                    // Process key-up before blocking the render thread with PNG encoding.
                    // Measure from the original release position, including the input frame.
                    yield return null;
                    check(!keyboard.wKey.isPressed && !keyboard.sKey.isPressed,"Release processed before capture "+dir);
                    yield return shot(dir>0?"ink-up":"ink-down");
                    yield return new WaitForSeconds(.55f);
                    check(Vector3.Distance(release,rb.position)<.35f && rb.linearVelocity.sqrMagnitude<.001f,"Stops close to release "+release+" at "+rb.position+" velocity "+rb.linearVelocity);
                    for(int i=0;i<4;i++)if(scroll.InkBody(i))
                        check(Vector3.Distance(neighbours[i],scroll.InkBody(i).position)<.04f && scroll.RestingInk(i),"Other ink stayed put "+i);
                    check((rb.position.z-start.z)*dir>.5f && gifts.Count==received && scroll.RestingInk(index),"Stays displaced without delivery "+dir);
                    yield return WalkTo(actor.position+Vector3.right*1.5f);
                }
                yield return WalkTo(rb.position+Vector3.right*1.5f);
            }
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--angled-ink")>=0){
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.A,received%2==0?Key.S:Key.W));
                yield return new WaitForSeconds(.09f);
            }
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.A));
            if(round>=0){
                int id=0;
                while((pending&(1<<id))==0)id++;
                yield return AddedWait(()=>scroll.PushVisible(id)||gifts.Count>received,4);
                check(scroll.PushVisible(id) && gifts.Count==received,"Ink changes while pushing "+id);
                yield return shot("pushing-"+id);
                // Compare the old fixed-step sample with the rendered glyph on the same frames.
                var mark=((UnityEngine.UI.RawImage[])SecondField(scroll,"marks"))[id];
                var cam=Camera.main;
                float endTime=Time.realtimeSinceStartup+4,rawBack=0,drawBack=0,maxError=0;
                float lastRaw=0,lastDraw=0,worldBack=0,lastWorld=0;
                int frames=0;
                var frameEnd=new WaitForEndOfFrame();
                while(gifts.Count==received && Time.realtimeSinceStartup<endTime){
                    yield return frameEnd;
                    if(gifts.Count!=received)break;
                    float raw=cam.WorldToScreenPoint(rb.position).x;
                    float drawn=mark.rectTransform.position.x;
                    float projected=cam.WorldToScreenPoint(rb.transform.position).x;
                    maxError=Mathf.Max(maxError,Mathf.Abs(drawn-projected));
                    if(frames++>0){
                        rawBack=Mathf.Max(rawBack,raw-lastRaw);
                        drawBack=Mathf.Max(drawBack,drawn-lastDraw);
                        worldBack=Mathf.Max(worldBack,rb.position.x-lastWorld);
                    }
                    lastRaw=raw;lastDraw=drawn;lastWorld=rb.position.x;
                }
                Debug.Log($"Ink motion {id} frames={frames} rawBack={rawBack:F3}px drawnBack={drawBack:F3}px error={maxError:F3}px physicsBack={worldBack:F5}");
                check(frames>=3 && maxError<.5f && drawBack<.75f && worldBack<.001f,"Continuous left push stays in sync "+id);
            }
            yield return AddedWait(()=>gifts.Count>received,5);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return shot("shu-contact-"+received);
            yield return new WaitForSeconds(.18f);
            yield return shot("shu-absorb-"+received);
            yield return new WaitForSeconds(.46f);
            Debug.Log($"Push end {actor.position} sign {rb.position}");
            check(gifts.Count==++received,"Walking left delivers memory group "+received);
            if(gifts.Count!=received)yield break;
            if(round<0){
                check(!scroll.Answered && (scroll.SignCount==0 || scroll.LossAlpha>.99f),"Gifts do not erase the accusations");
                yield return FinishAuthoredDialogue();
                if(received==2){
                    if(scroll.SignCount==0){
                        check(gifts.IsCompleted && !scroll.Answered,"No invented memories for empty journal");
                        check(conductor && conductor.PlayingCue(MusicScene.Vocal),"Recognition without invented memories");
                        yield break;
                    }
                    yield return AddedWait(()=>scroll.Exchanging && !scroll.Presenting,4);
                    check(scroll.Exchanging && !scroll.Presenting,"Memory phase follows both gifts");
                    yield return shot("ink-ready");
                }
                continue;
            }
            check(Mathf.Abs(scroll.LossAlpha-(1f-(received-2f)/scroll.SignCount))<.025f,"Loss fades with each memory "+scroll.LossAlpha);
            expected|=pending & -pending;
            check(scroll.Delivered==expected && ShownToShu==expected,"Exact delivered mask "+expected+" actual "+scroll.Delivered);
            if(!riseFilm)DialogueDisplay.Instance.CompleteCurrentLine();
            yield return new WaitForSeconds(.25f);
            check(conductor && conductor.Hearing(index),"Correct instrumental for "+index);
            if(riseFilm)while(DialogueDisplay.Instance.IsTyping)yield return null;
            int pushed=pending & -pending;
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--exchange-dialogue-check")>=0){
                check(SpokenWords(DialogueDisplay.Instance.SubtitleText.text)==MemoryScroll.Reply(pushed,DongbaLanguage.Chinese,received-2),"Shu asks about sign "+pushed);
                if(!riseFilm)yield return InspectMemoryLine(pushed,true);
            }
            yield return shot(gifts.IsCompleted?"memory-reply":"memory-step-"+received);
            yield return FinishAuthoredDialogue();
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--exchange-dialogue-check")>=0)
                check(recalledAnswers==expected && recallCount==received-2,"Only delivered memories answered through "+expected);
        }
        check(gifts.RequiredCount==received && gifts.IsCompleted && ShownToShu==(scroll.Mask&31),"Only delivered journey signs return home");
        yield return FinishAuthoredDialogue();
        yield return new WaitForSeconds(3.3f);
        yield return shot("shu-reunion");
        if(riseFilm){
            AudioListener.volume=0;
            yield return riseFilm.Finish();Destroy(riseFilm.gameObject);
        }
        check(conductor!=null&&conductor.PlayingCue(MusicScene.Vocal),"Reunion music playing");
        if(Array.Exists(Environment.GetCommandLineArgs(),a=>a.StartsWith("--exchange-mask=")))yield break;
        yield return EnterAddedSequence("Beat 7 Shu Thanks",check);
        yield return EnterAddedSequence("Beat 7 Left Boundary",check);
        yield return new WaitForSeconds(.6f);
        check(conductor!=null&&conductor.PlayingCue(MusicScene.Vocal),"Farewell music playing");
        yield return shot("shu-farewell");
        bool continuous=true,playedGuide=false;
        float deadline=Time.realtimeSinceStartup+55;
        while(reelPortalHost.IsBusy&&Time.realtimeSinceStartup<deadline){
            if(!playedGuide&&RescueFatherCutscene.Guiding!=null){
                playedGuide=true;
                yield return VerifyGuide(RescueFatherCutscene.Guiding,check,shot);
            }
            continuous&=conductor!=null&&conductor.CurrentCue==MusicScene.Vocal;
            yield return null;
        }
        check(continuous&&HomewardReelActive,"Farewell score held through blackout and return");
    }
    IEnumerator VerifyAddedBeat(bool sixth,bool mr,Keyboard keyboard,Action<bool,string> check,Func<string,IEnumerator> shot){
        string sceneName=sixth?"Beat_6 Bird God":"Beat_3 Fox 1";
        check(reelPortalHost.InLevel&&SceneManager.GetActiveScene().name==sceneName,"Route enters "+sceneName);
        var actor=FindFirstObjectByType<DioramaPlayerController>();var body=actor.GetComponent<Rigidbody>();var gate=actor.GetComponent<NativeBeatExit>();
        bool bilingual=true;foreach(var row in DialogueDisplay.Instance.Library.Entries)if(!string.IsNullOrWhiteSpace(row.chineseContent)&&string.IsNullOrWhiteSpace(row.content))bilingual=false;
        check(bilingual,"All authored spoken lines have English and Chinese in "+sceneName);
        foreach(var speaker in sixth?new[]{"松鼠","神鸟"}:new[]{"狐狸"}){
            object[] args={speaker,Color.white};var portrait=typeof(DialogueDisplay).GetMethod("ResolvePaperSpeakerGlyph",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(DialogueDisplay.Instance,args);
            check(portrait is Sprite,"Existing scene glyph supplies subtitle portrait: "+speaker);
        }
        check(gate!=null&&!gate.Ready,"Authored ending gates exit before puzzle completion: "+sceneName);
        check(NativeBeatExit.Blocks(actor.gameObject.scene,new Vector3(gate.ExitX+1,0,0),.24f),"Unsolved route cannot walk out of "+sceneName);
        if(!sixth){
            var puzzle=FindFirstObjectByType<Beat3Puzzle>();
            // Cross the authored introduction threshold, then run its real dialogue/events.
            PutBody(body,new Vector3(-104,0,0));yield return new WaitForSeconds(.3f);yield return FinishAuthoredDialogue();
            if(!(bool)SecondField(puzzle,"m_started")){PutBody(body,new Vector3(-92.5f,0,0));yield return new WaitForSeconds(.3f);yield return FinishAuthoredDialogue();}
            check((bool)SecondField(puzzle,"m_started"),"Fox conversation starts the high/low puzzle");
            if(mr)check(reelPortalHost.MRStage.SpatialCanvasCount>0,"Authored puzzle question has a world-positioned MR canvas");
            yield return new WaitForSeconds(1.1f);
            var foxClue=puzzle.GetComponent<Beat3CluePresentation>();
            check(foxClue!=null&&foxClue.HintAlpha>.95f,"Fox puzzle shows acquired high/low clue after introduction");
            var question=GameObject.Find("题目 Canvas");
            check(question!=null,"High/low puzzle retains its authored canvas and glyph targets");
            yield return shot("beat3-question"+(mr?"-mr":"-pc"));
            if(mr&&foxClue!=null){
                // A normal tabletop gaze intentionally leaves the fixed reading wall
                // above the view. Verify it by looking up, without moving the wall.
                yield return new WaitForSeconds(2.7f);
                var savedHead=cam.transform.rotation;bool wasChinese=DongbaLanguage.Chinese;
                var label=(UnityEngine.UI.Text)SecondField(foxClue,"text");
                cam.transform.LookAt(label.rectTransform.TransformPoint(label.rectTransform.rect.center));
                foreach(var lang in new[]{DongbaLocale.Chinese,DongbaLocale.English}){
                    DongbaLanguage.Set(lang,false);yield return null;yield return null;
                    var corners=new Vector3[4];label.rectTransform.GetWorldCorners(corners);bool fits=true;
                    foreach(var c in corners){var v=cam.WorldToViewportPoint(c);fits&=v.z>0&&v.x>0&&v.x<1&&v.y>0&&v.y<1;}
                    check(fits&&label.preferredHeight<=label.rectTransform.rect.height+1,"Looking up reveals readable fixed fox clue "+lang);
                    yield return shot("fox-clue-reading-"+lang);
                }
                DongbaLanguage.Set(wasChinese?DongbaLocale.Chinese:DongbaLocale.English,false);cam.transform.rotation=savedHead;
            }
            var white=(Transform)SecondField(puzzle,"m_whiteBody");var black=(Transform)SecondField(puzzle,"m_blackBody");
            var whiteSlot=(Beat4TriggerZone)SecondField(puzzle,"m_whiteSlot");var blackSlot=(Beat4TriggerZone)SecondField(puzzle,"m_blackSlot");
            check(whiteSlot.gameObject.scene==puzzle.gameObject.scene&&blackSlot.gameObject.scene==puzzle.gameObject.scene,"Runtime slots belong to Beat3 and unload with it");
            PutBody(white.GetComponent<Rigidbody>(),blackSlot.transform.position);PutBody(black.GetComponent<Rigidbody>(),whiteSlot.transform.position);yield return new WaitForSeconds(.3f);
            check(!puzzle.IsCompleted && white.gameObject.activeInHierarchy && black.gameObject.activeInHierarchy &&
                !white.GetComponent<Rigidbody>().isKinematic && !black.GetComponent<Rigidbody>().isKinematic,"Reversed signs remain pushable");
            PutBody(black.GetComponent<Rigidbody>(),(whiteSlot.transform.position+blackSlot.transform.position)*.5f);
            var initialSize=white.localScale;
            PutBody(white.GetComponent<Rigidbody>(),whiteSlot.transform.position+Vector3.right*.8f);
            yield return new WaitForSeconds(.23f);
            check(white.localScale.sqrMagnitude<initialSize.sqrMagnitude && white.gameObject.activeInHierarchy &&
                !white.GetComponent<Rigidbody>().detectCollisions,"First sign shrinks and stops blocking");
            yield return shot("beat3-absorbing"+(mr?"-mr":"-pc"));
            yield return new WaitForSeconds(.45f);
            check(!white.gameObject.activeInHierarchy && black.gameObject.activeInHierarchy && !puzzle.IsCompleted,"Only white absorbed, puzzle stays open");
            yield return shot("beat3-white-received"+(mr?"-mr":"-pc"));
            var foxProbe=FoxBlockingProbe.Begin(actor);
            PutBody(black.GetComponent<Rigidbody>(),blackSlot.transform.position);yield return new WaitForSeconds(.68f);
            check(!white.gameObject.activeInHierarchy && !black.gameObject.activeInHierarchy,"Both signs disappear after matching");
            check(puzzle.IsCompleted&&reelPortalHost.InLevel&&!gate.Ready,"Correct real colliders solve but keep the closing fox scene running");
            yield return shot("beat3-correct-positions"+(mr?"-mr":"-pc"));
            float reelBefore=JourneyReelProgress;
            yield return FinishAuthoredDialogue();
            foxProbe.Report(check);
            if(!mr){
                yield return AddedWait(()=>reelPortalHost.FoxBlend>.36f,18);
                yield return shot("fox-path");
            }
            yield return AddedWait(()=>reelPortalHost.InLevel&&!reelPortalHost.DirectContinuationActive&&SceneManager.GetActiveScene().name=="Beat_4 Bear and Pig",30);
            check(reelPortalHost.InLevel&&SceneManager.GetActiveScene().name=="Beat_4 Bear and Pig"&&!SceneManager.GetSceneByName("Beat_3 Fox 1").isLoaded,"Fox closing dialogue directly enters feeding scene without walking to another exit");
            if(!mr)check(reelPortalHost.FoxWalk>.5f && reelPortalHost.LastPositionErrorPixels<2,"Continuous walk into chestnut pass, metres "+reelPortalHost.FoxWalk+" error px "+reelPortalHost.LastPositionErrorPixels);
            check(JourneyReelNextDestinationIndex==2&&Mathf.Abs(JourneyReelProgress-reelBefore)<.01f,"Direct continuation preserves reel position and advances only internal scene index");
            check(!gameObject.activeInHierarchy,"Forest/reel source stays inactive through the internal scene change");
            yield return shot("fox-direct-feeding"+(mr?"-mr":"-pc"));yield break;
        }else{
            int arrivalSigns=FindFirstObjectByType<MemoryScroll>().Mask&24;
            var arrival=FindFirstObjectByType<Beat6Arrival>();float arrivalX=body.position.x;
            yield return AddedWait(()=>arrival!=null&&arrival.HasStarted,8);
            DialogueDisplay.Instance.CompleteCurrentLine();yield return new WaitForSecondsRealtime(.65f);
            check(arrival!=null&&arrival.HasStarted&&(DialogueDisplay.Instance.SubtitleText.text.Contains("第四座山")||DialogueDisplay.Instance.SubtitleText.text.ToLowerInvariant().Contains("fourth")),"Fourth-hill line begins on arrival without player walking");
            yield return shot("beat6-arrival"+(mr?"-mr":"-pc"));yield return FinishAuthoredDialogue();
            check(arrival.HasFinished&&Mathf.Abs(body.position.x-arrivalX)<.15f,"Arrival dialogue releases control without scripted travel");
            if(MemoryRouteCheck && !mr){
                yield return AddedWait(()=>!DialogueDisplay.Instance.PaperOnScreen,4);
                yield return new WaitForSecondsRealtime(.32f);
                yield return PressStoryKey(Key.G);
                yield return new WaitForSecondsRealtime(.36f);
                check(MemoryScroll.Reading && Time.timeScale==0,"Read full scroll inside a puzzle");
                if(MemoryScroll.Reading){
                    yield return shot("reader-full");
                    for(int i=0;i<7;i++)yield return PressStoryKey(Key.RightArrow);
                    yield return new WaitForSecondsRealtime(.35f);
                    yield return shot("reader-wrap");
                    check(ClickMemoryArea("Read 2"),"Choose the chestnut entry in a puzzle");
                    yield return new WaitForSecondsRealtime(.35f);
                    yield return shot("reader-chestnut");
                    check(ClickMemoryArea("Listen"),"Play chestnut music");
                    yield return new WaitForSecondsRealtime(.4f);
                    check(DongbaStoryBgm.Ensure(this).Hearing(2),"Chestnut page music");
                    yield return PressStoryKey(Key.Escape);
                    yield return new WaitForSecondsRealtime(.3f);
                    check(!MemoryScroll.Reading && Time.timeScale>0 && !DongbaInterface.GameplayBlocked,"Resume puzzle after reading");
                }
            }
            var delivered=AddedSequence("Beat 6 Nuts Delivered");
            PutBody(body,new Vector3(77.5f,0,0));yield return new WaitForSeconds(.3f);
            check(!delivered.HasFired,"Walking past delivery area cannot bypass three pine nuts");
            yield return EnterAddedSequence("Beat 6 Fog Approach",check);
            yield return EnterAddedSequence("Beat 6 Squirrel Meeting",check);
            yield return shot("beat6-squirrel"+(mr?"-mr":"-pc"));
            PushCollector collector=null;foreach(var c in FindObjectsByType<PushCollector>(FindObjectsSortMode.None))if(c.RequiredCount==3)collector=c;
            var nuts=new System.Collections.Generic.List<PushCollectible>();foreach(var n in FindObjectsByType<PushCollectible>(FindObjectsSortMode.None))if(n.Kind=="Nut")nuts.Add(n);
            check(collector!=null&&nuts.Count==3,"Squirrel encounter exposes three distinct pine nuts");
            if(collector==null||nuts.Count!=3)yield break;
            PutBody(body,new Vector3(60,0,-5));
            var squirrelBounce=collector.GetComponent<DoTweenPlayer>();
            for(int i=0;i<nuts.Count;i++){
                var rb=nuts[i].GetComponentInParent<Rigidbody>()??nuts[i].GetComponentInChildren<Rigidbody>();
                PutBody(rb,collector.GetComponent<Collider>().bounds.center);yield return new WaitForFixedUpdate();yield return new WaitForSeconds(.3f);
                check(collector.Count==i+1,"Actual nut trigger counts unique nut "+(i+1));
                check(squirrelBounce!=null&&squirrelBounce.PlayCount==i+1,"Squirrel bounce feedback triggers on pine nut "+(i+1));
                if(i<2)check(!delivered.HasFired&&!gate.Ready && (FindFirstObjectByType<MemoryScroll>().Mask&24)==arrivalSigns,"Partial delivery cannot award Pick or advance to bird");
            }
            var beat6Cam=FindFirstObjectByType<Beat6CameraTransition>();
            check(beat6Cam!=null,"Beat 6 smooth camera transition controller is active");
            yield return FinishAuthoredDialogue();check(delivered.HasFired,"Third nut starts authored thanks and bird reveal");
            var squirrelBook=FindFirstObjectByType<MemoryScroll>();
            yield return AddedWait(()=>(squirrelBook.Mask&8)!=0,9);
            check((squirrelBook.Mask&24)==(arrivalSigns|8) && squirrelBook.LandscapeFade<.01f,"Squirrel records Pick and clears the wash before bird meeting");
            yield return shot("squirrel-journal");
            yield return EnterAddedSequence("Beat 6 Bird Meeting",check);
            yield return EnterAddedSequence("Beat 6 Bird Approach",check);
            yield return shot("beat6-bird-eye"+(mr?"-mr":"-pc"));
            check((FindFirstObjectByType<MemoryScroll>().Mask&24)==(arrivalSigns|8),"Pick remains alone until the fog clears");
            yield return EnterAddedSequence("Beat 6 Fog Cleared",check);yield return AddedWait(()=>gate.Ready,15);
            var journal=FindFirstObjectByType<MemoryScroll>();
            var landscape=(UnityEngine.UI.Image)SecondField(journal,"wash");
            check((journal.Mask&24)==24 && (!landscape || !landscape.enabled),"Both signs recorded and landscape restored before exit");
            var fog=FindFirstObjectByType<FadeOutGroup>();check(fog.HasFinished,"Exit waits until actual fog sprites finish fading");
        }
        check(gate.Ready&&reelPortalHost.InLevel&&!gate.HasExited,"Completed ending restores control and waits for eastward walking");
        yield return shot("beat"+(sixth?6:3)+"-exit-ready"+(mr?"-mr":"-pc"));
        yield return new WaitForSecondsRealtime(.8f);
        check(reelPortalHost.InLevel&&!gate.HasExited,"Standing still after final bird dialogue does not return to reel");
        if(sixth)PutBody(body,new Vector3(gate.ExitX-8,0,0));
        float until=Time.realtimeSinceStartup+15;
        while(reelPortalHost.InLevel&&Time.realtimeSinceStartup<until){AddedMove(mr,keyboard,true);yield return null;}
        AddedMove(mr,keyboard,false);
        if(sixth){
            var music=FindFirstObjectByType<DongbaStoryBgm>();
            bool direct=true;float deadline=Time.realtimeSinceStartup+15;
            while(!reelPortalHost.InLevel&&Time.realtimeSinceStartup<deadline){
                direct&=music!=null&&(music.CurrentCue==MusicScene.Bird||music.CurrentCue==MusicScene.Shu);
                yield return null;
            }
            check(direct,"Bird to Shu without a stray scroll cue");
            check(SceneManager.GetActiveScene().name==NativeBeatExit.ShuScene,"Bird exit enters fifth hill");
            if(SceneManager.GetActiveScene().name!=NativeBeatExit.ShuScene)yield break;
            yield return VerifyShu(check,shot);
        }
        yield return AddedWait(()=>!reelPortalHost.IsBusy,25);
        check(!reelPortalHost.InLevel&&!reelPortalHost.IsBusy&&!SceneManager.GetSceneByName(sceneName).isLoaded,"Actual eastward exit returns and unloads "+sceneName);
    }
}}
