using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
namespace DongbaPrototype {public sealed partial class JourneyLinksPreview {
    IEnumerator CheckLinks(){
        const string folder="Verification/journey-links";Directory.CreateDirectory(folder);var report=new StringBuilder();bool pass=true;
        void Check(bool ok,string message){pass&=ok;report.AppendLine((ok?"PASS ":"FAIL ")+message);Debug.Log((ok?"PASS ":"FAIL ")+message);}
        Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Exception||t==LogType.Error){pass=false;report.AppendLine("FAIL Runtime: "+m);}};
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;var keyboard=InputSystem.AddDevice<Keyboard>();keyboard.MakeCurrent();
        Screen.SetResolution(1278,718,false);yield return new WaitForSecondsRealtime(.2f);Screen.SetResolution(1280,720,false);yield return new WaitForSecondsRealtime(.3f);
        bool Shot(string name){
            var frame=ScreenCapture.CaptureScreenshotAsTexture();float lo=1,hi=0;
            for(int y=1;y<8;y++)for(int x=1;x<12;x++){var c=frame.GetPixel(x*frame.width/12,y*frame.height/8);float v=Mathf.Max(c.r,Mathf.Max(c.g,c.b));lo=Mathf.Min(lo,v);hi=Mathf.Max(hi,v);}
            File.WriteAllBytes(folder+"/"+name+".png",frame.EncodeToPNG());Destroy(frame);return hi>.1f&&hi-lo>.03f;
        }
        DongbaLanguage.Set(DongbaLocale.Chinese,false);float previous=source.JourneyReelProgress;
        string[] scenes={"Beat_2_Cleansing_Impurity","Beat_3 Fox 1","Beat_4 Bear and Pig","Beat_5 Walkthrough Hills","Beat_6 Bird God"};
        for(int i=0;i<scenes.Length;i++){
            var host=FindFirstObjectByType<ReelPortalHost>();
            float until=Time.realtimeSinceStartup+65;
            while((host==null||!host.InLevel)&&Time.realtimeSinceStartup<until){InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));yield return null;host=FindFirstObjectByType<ReelPortalHost>();}
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
            Check(host!=null&&host.InLevel&&SceneManager.GetActiveScene().name==scenes[i],"Real keyboard reel travel enters "+scenes[i]);
            if(host==null||!host.InLevel)break;
            yield return new WaitForSecondsRealtime(1);Canvas.ForceUpdateCanvases();
            Check(actionLabel.preferredHeight<=actionLabel.rectTransform.rect.height+1,"Preview action fits in normal view, beat "+i);
            yield return new WaitForEndOfFrame();Check(Shot("beat-"+i),"Actual level frame is rendered, not a blank capture "+i);
            next.onClick.Invoke();until=Time.realtimeSinceStartup+48;
            if(i==1||i==3){
                while((!host.InLevel||SceneManager.GetActiveScene().name!=scenes[i+1]||host.DirectContinuationActive)&&Time.realtimeSinceStartup<until)yield return null;
                Check(host.InLevel&&SceneManager.GetActiveScene().name==scenes[i+1],"Direct continuation enters "+scenes[i+1]+" without reel interlude");
                Check(source.JourneyReelNextDestinationIndex==i+1,"Internal scene advances without marking whole chapter complete");
                continue;
            }
            while((host.InLevel||host.PresentationTransitionActive)&&Time.realtimeSinceStartup<until)yield return null;
            Check(!host.InLevel&&!host.PresentationTransitionActive,"Preview button finishes authored intro and uses actual return handoff "+i);
            Check(Mathf.Abs(Time.timeScale-1)<.01f,"Normal time restored after preview skip "+i);
            Check(source.JourneyReelNextDestinationIndex==i+1&&source.JourneyReelProgress>=previous,"Reel advances exactly once without restarting at page one "+i);
            previous=source.JourneyReelProgress;
            Check(source.HomewardReelActive==(i==4),"Only the final Beat6 exit starts the homeward journey "+i);
            if(host.InLevel)break;
            yield return new WaitForEndOfFrame();Check(Shot("reel-after-"+i),"Actual continuing reel frame is rendered "+i);
        }
        Check(source.JourneyReelNextDestinationIndex==5&&source.JourneyReelNextScene==null&&source.HomewardReelActive,"All five beats finish; Beat6 return starts the shared homeward reel");
        yield return new WaitForSecondsRealtime(.5f);
        Check(Directory.GetFiles(folder,"*.png").Length>=8,"Five scene and three chapter-return screenshots saved");
        File.WriteAllText(folder+"/checks.txt",report.ToString());Application.Quit(pass?0:1);
    }
}}
