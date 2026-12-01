using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Ivan.Puzzle;
namespace DongbaPrototype { public partial class ObliqueForest {
    const string SkipPreviewFolder="Verification/skip-button-20261202";
    Mouse skipPreviewMouse;
    ChapterVideoCapture skipPreviewCapture; string skipPreviewClip;
    readonly System.Collections.Generic.List<string> skipPreviewShots=new();
    void SkipPreviewCheck(bool ok,string text){File.AppendAllText(SkipPreviewFolder+"/checks.txt",(ok?"PASS ":"FAIL ")+text+"\n");if(!ok)throw new Exception(text);}
    // Save only timestamps while recording: synchronous PNG encoding stalls gameplay.
    // Review images are extracted from these exact recorded frames after the run.
    IEnumerator SkipPreviewShot(string name){yield return new WaitForEndOfFrame();skipPreviewShots.Add(name+","+skipPreviewClip+","+skipPreviewCapture.ElapsedSeconds.ToString("R",System.Globalization.CultureInfo.InvariantCulture));}
    Vector2 SkipButtonCenter(Button b){var c=b.GetComponentInParent<Canvas>();var r=(RectTransform)b.transform;return RectTransformUtility.WorldToScreenPoint(c.renderMode==RenderMode.ScreenSpaceOverlay?null:c.worldCamera,r.TransformPoint(r.rect.center));}
    void SkipPointer(Vector2 p,bool down=false){skipPreviewMouse.MakeCurrent();InputSystem.QueueStateEvent(skipPreviewMouse,new MouseState{position=p}.WithButton(MouseButton.Left,down));}
    IEnumerator SkipClick(Button b){var p=SkipButtonCenter(b);SkipPointer(p,true);yield return new WaitForSecondsRealtime(.18f);SkipPointer(p);yield return new WaitForSecondsRealtime(.2f);}
    void SkipLabelFits(Text t,string phase){SkipPreviewCheck(t.preferredHeight<=t.rectTransform.rect.height+2,phase+" label fits");}
    IEnumerator RecordSkipButtonPreview(){
        Directory.CreateDirectory(SkipPreviewFolder);File.WriteAllText(SkipPreviewFolder+"/checks.txt","");
        Application.logMessageReceived+=(m,s,t)=>{if(t==LogType.Exception){File.AppendAllText(SkipPreviewFolder+"/checks.txt","FAIL runtime "+m+"\n");Application.Quit(1);}};
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        videoKeys=InputSystem.AddDevice<Keyboard>();videoKeys.MakeCurrent();skipPreviewMouse=InputSystem.AddDevice<Mouse>();skipPreviewMouse.MakeCurrent();
        Screen.SetResolution(1278,718,false);yield return new WaitForSecondsRealtime(.2f);Screen.SetResolution(1280,720,false);
        DongbaLanguage.Set(DongbaLocale.Chinese,false);SetStoryModeEnabled(true);RestartRun();yield return new WaitForSecondsRealtime(1.2f);
        SkipPreviewCheck(storySkipButton!=null&&storySkipButton.gameObject.activeInHierarchy&&CanSkipSegment,"Forest skip control is available during opening");
        SkipPointer(new Vector2(640,360));yield return new WaitForSecondsRealtime(.3f);
        var capture=new GameObject("Forest skip button footage").AddComponent<ChapterVideoCapture>();capture.Begin(SkipPreviewFolder+"/01-forest-button");skipPreviewCapture=capture;skipPreviewClip="01-forest-button";
        yield return new WaitForSecondsRealtime(1);yield return SkipPreviewShot("forest-normal");SkipLabelFits(storySkipLabel,"Forest Chinese");
        SkipPointer(SkipButtonCenter(storySkipButton));yield return new WaitForSecondsRealtime(.7f);yield return SkipPreviewShot("forest-hover");
        yield return SkipClick(storySkipButton);SkipPreviewCheck(skipConfirmUntil>Time.unscaledTime&&CanSkipSegment,"First real mouse click arms confirmation without skipping");yield return SkipPreviewShot("forest-confirm");
        SkipLabelFits(storySkipLabel,"Forest confirm");SkipPointer(new Vector2(640,360));yield return new WaitForSecondsRealtime(4.2f);
        SkipPreviewCheck(skipConfirmUntil<Time.unscaledTime&&CanSkipSegment,"Confirmation expires without skipping the scene");yield return SkipPreviewShot("forest-confirm-expired");
        SkipPointer(SkipButtonCenter(storySkipButton));yield return new WaitForSecondsRealtime(.4f);yield return SkipClick(storySkipButton);yield return new WaitForSecondsRealtime(.9f);yield return SkipClick(storySkipButton);
        yield return new WaitForSecondsRealtime(1);SkipPreviewCheck(!CanSkipSegment&&!storySkipButton.gameObject.activeInHierarchy,"Second confirmed click ends only the opening and hides the whole control");
        yield return capture.Finish();Destroy(capture.gameObject);SkipPointer(new Vector2(640,360));
        JumpToDeveloperReel();yield return VideoEnterNext();yield return SecondWait(()=>CurrentSceneSkip.Available,8);yield return new WaitForSecondsRealtime(.6f);
        var skip=FindFirstObjectByType<CurrentSceneSkip>();var button=(Button)SecondField(skip,"button");var label=(Text)SecondField(skip,"label");
        SkipPreviewCheck(button!=null&&button.gameObject.activeInHierarchy,"Native scene skip control is available");
        DongbaLanguage.Set(DongbaLocale.English,false);yield return new WaitForSecondsRealtime(.3f);
        capture=new GameObject("Native skip button footage").AddComponent<ChapterVideoCapture>();capture.Begin(SkipPreviewFolder+"/02-puzzle-button");skipPreviewCapture=capture;skipPreviewClip="02-puzzle-button";
        yield return new WaitForSecondsRealtime(1.2f);SkipLabelFits(label,"Native English");yield return SkipPreviewShot("native-english");
        DongbaLanguage.Set(DongbaLocale.Chinese,false);yield return new WaitForSecondsRealtime(.9f);yield return SkipPreviewShot("native-chinese");
        SkipPointer(SkipButtonCenter(button));yield return new WaitForSecondsRealtime(.7f);yield return SkipPreviewShot("native-hover");
        yield return SkipClick(button);SkipPreviewCheck((float)SecondField(skip,"confirmUntil")>Time.unscaledTime&&!CurrentSceneSkip.Executing,"Native first real mouse click arms confirmation");
        yield return new WaitForSecondsRealtime(1.3f);SkipLabelFits(label,"Native confirmation");yield return SkipPreviewShot("native-confirm");yield return SkipClick(button);
        yield return SecondWait(()=>!CurrentSceneSkip.Executing,15);yield return new WaitForSecondsRealtime(.8f);
        SkipPreviewCheck(!CurrentSceneSkip.Executing&&Mathf.Abs(Time.timeScale-1)<.01f&&reelPortalHost.InLevel&&!FindFirstObjectByType<Puzzle1Director>().IsCompleted,"Native second click skips only cutscene, restores time and keeps puzzle unsolved");
        yield return capture.Finish();Destroy(capture.gameObject);
        File.WriteAllLines(SkipPreviewFolder+"/shot-times.csv",skipPreviewShots);InputSystem.RemoveDevice(skipPreviewMouse);InputSystem.RemoveDevice(videoKeys);File.AppendAllText(SkipPreviewFolder+"/checks.txt","COMPLETE actual InputSystem mouse events, normal wall-clock recording\n");Application.Quit(0);
    }
}}
