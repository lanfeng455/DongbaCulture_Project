using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Ivan.Puzzle;
namespace DongbaPrototype {public partial class ObliqueForest {
    public IEnumerator CheckLanguageSwitching(){
        Application.runInBackground=true;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var keys=InputSystem.AddDevice<Keyboard>();keys.MakeCurrent();
        using var isolated=DongbaLocalSave.BeginVerificationScope(Path.GetFullPath(Path.Combine("Verification/language",System.Guid.NewGuid().ToString("N"))));
        const string folder="Verification/language";Directory.CreateDirectory(folder);
        string report=folder+"/checks.txt";File.WriteAllText(report,"");bool passed=true;
        System.Action<string,bool> check=(name,ok)=>{passed&=ok;File.AppendAllText(report,name+"="+ok+"\n");};
        bool hadPreference=PlayerPrefs.HasKey(DongbaLanguage.PreferenceKey);int previousPreference=PlayerPrefs.GetInt(DongbaLanguage.PreferenceKey,0);var previousLocale=DongbaLanguage.Current;
        try {
        var storyLines=FatherIntroLines.Concat(HuntInvitationLines).Concat(HomewardLines).Concat(MissingKnifeWithoutPauseLines)
            .Concat(ShuQuestionLines).Concat(ShuAccusationLines).Concat(RealizationLines).Concat(RestorationArrivalLines)
            .Concat(new[]{WaitingNarration,BoarAidLine,"Gaolequ: You're back.","Gaolequ: I'll come back tomorrow."});
        check("Every forest dialogue has both languages",storyLines.All(line=>{
            SplitStoryLine(line,out var speaker,out var content);
            return DongbaLanguage.Entries.Any(e=>e.en==content&&!string.IsNullOrWhiteSpace(e.zh));
        }));
        yield return new WaitForSeconds(1);DongbaLanguage.Set(DongbaLocale.English,false);SetStoryModeEnabled(true);RestartRun();
        yield return new WaitForSeconds(OpeningSurveySeconds+.1f);yield return new WaitForEndOfFrame();
        SplitStoryLine(FatherIntroLines[0],out var openingSpeaker,out var openingText);
        SplitStoryLine(FatherIntroLines[1],out var replySpeaker,out var replyText);
        string openingChinese=DongbaLanguage.Entries.Single(e=>e.en==openingText).zh,replyChinese=DongbaLanguage.Entries.Single(e=>e.en==replyText).zh;
        check("English opening rendered after survey",!OpeningSurveyActive&&forestSubtitles.SubtitleText.text.Contains(openingText));
        DongbaLanguageCapture.Write(cam,folder+"/opening-en.png");
        var position=Feet;int balance=Balance;yield return PressStoryKey(Key.F8);
        check("F8 changes current opening to Chinese",DongbaLanguage.Chinese&&forestSubtitles.SubtitleText.text.Contains(openingChinese));
        check("Switch does not advance or attack",fatherIntroLine==0&&fatherIntroActive&&attackAge<0&&Balance==balance&&Vector3.Distance(position,Feet)<.001f);
        Canvas.ForceUpdateCanvases();File.AppendAllText(report,"Chinese HUD values: "+hudHealth.text+" / "+forestSubtitleAdvance.text+" / "+uiMode.text+"\n");
        check("Chinese HUD and continue hint",hudHealth.text=="生命"&&forestSubtitleAdvance.text.Contains("任意键")&&forestSubtitleAdvance.text.Contains("继续"));
        DongbaLanguageCapture.Write(cam,folder+"/opening-zh.png");
        yield return PressStoryKey(Key.Enter);check("Enter advances exactly once in Chinese",fatherIntroLine==1&&forestSubtitles.SubtitleText.text.Contains(replyChinese));
        yield return PressStoryKey(Key.F8);check("Back to English keeps the same line",fatherIntroLine==1&&forestSubtitles.SubtitleText.text.Contains(replyText));
        // Exercise the real clickable rectangle, not a direct call to Set.
        var mouse=Mouse.current;if(mouse==null)mouse=InputSystem.AddDevice<Mouse>();
        Vector2 click=RectTransformUtility.WorldToScreenPoint(null,DongbaLanguageSwitch.Instance.HitRect.position+new Vector3(-70,-15));
        InputSystem.QueueStateEvent(mouse,new MouseState{position=click}.WithButton(MouseButton.Left));yield return null;
        InputSystem.QueueStateEvent(mouse,new MouseState{position=click});yield return null;yield return new WaitForEndOfFrame();
        check("Hidden opening control ignores mouse clicks",!DongbaLanguageSwitch.Instance.SwitchCanvas.enabled&&!DongbaLanguage.Chinese&&fatherIntroLine==1);
        SkipOpeningForVerification();yield return new WaitForSecondsRealtime(.5f);
        var ui=DongbaInterface.Instance;
        ui.Open(DongbaInterface.Page.Settings);yield return new WaitForSecondsRealtime(.4f);
        var button=FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b=>b.name=="Language / 语言");
        check("Settings has a visible language control",button!=null&&button.interactable);
        if(button!=null){
            var rect=(RectTransform)button.transform;
            click=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse,new MouseState{position=click});yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=click}.WithButton(MouseButton.Left));yield return null;yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState{position=click});yield return new WaitForSecondsRealtime(.35f);
        }
        check("Mouse changes the language in Settings",DongbaLanguage.Chinese);
        check("Preference saved",PlayerPrefs.GetInt(DongbaLanguage.PreferenceKey,-1)==(int)DongbaLocale.Chinese);
        ui.Close();yield return new WaitForSecondsRealtime(.2f);
        DongbaLanguage.Set(DongbaLocale.Chinese,false);
        yield return PressStoryKey(Key.H);yield return new WaitForSecondsRealtime(.25f);
        check("Current help shows translated care action",ui.CurrentPage==DongbaInterface.Page.Help&&FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t=>t.text.Contains(ForestCareAvailable?"补种 / 喂养":"归来后解锁培育修复")));
        DongbaLanguageCapture.Write(cam,folder+"/controls-zh.png");
        ui.Close();yield return new WaitForSecondsRealtime(.2f);
        yield return PressStoryKey(Key.R);
        check("R asks before restarting",ui.CurrentPage==DongbaInterface.Page.Restart&&DongbaLanguage.Chinese);
        ui.Close();RestartRun();yield return null;
        check("Restart retains Chinese",DongbaLanguage.Chinese&&OpeningSurveyActive);
        SkipOpeningForVerification();yield return new WaitForSecondsRealtime(.25f);
        SetStoryModeEnabled(false);yield return null;
        check("Sandbox keeps Chinese",!StoryModeEnabled&&DongbaLanguage.Chinese);
        // Translate the active shared typewriter without replaying its sequence or losing letters.
        forestSubtitles.SetCharactersPerSecond(1);
        forestSubtitles.PlayBilingualLine("Shu","A <color=#FFDC88>white stone</color>…","一块<color=#FFDC88>白石</color>……",true);
        yield return new WaitForSecondsRealtime(.15f);yield return PressStoryKey(Key.F8);yield return new WaitForSecondsRealtime(.15f);
        check("Shared line switches during typing",!DongbaLanguage.Chinese&&forestSubtitles.SubtitleText.text.Contains("white stone"));
        check("Rich text highlight retained",forestSubtitles.SubtitleText.text.Contains("<color=#8A3E22>white stone</color>"));
        forestSubtitles.CompleteCurrentLine();yield return null;
        check("Translated longer line is not truncated",!forestSubtitles.SubtitleText.isTextTruncated);
        DongbaLanguageCapture.Write(cam,folder+"/puzzle-subtitle-en.png");
        DongbaLanguage.Set(DongbaLocale.Chinese,false);yield return new WaitForEndOfFrame();DongbaLanguageCapture.Write(cam,folder+"/puzzle-subtitle-zh.png");
        check("Stage commands never translated",DongbaLanguage.Text("@等待1秒")=="@等待1秒"&&DongbaLanguage.Text("@移动到-5.31")=="@移动到-5.31");
        var allChinese=string.Concat(DongbaLanguage.Entries.Select(e=>e.zh));var missing=new System.Collections.Generic.List<char>();
        // Dynamic TMP atlas uploads retain staging resources until the frame retires.
        var font=DongbaLanguage.ChineseSubtitleFont;
        int uploads=0;
        foreach(char c in allChinese.Distinct()){
            if(c<0x3400 || c>0x9fff || font.HasCharacter(c,true,false))continue;
            if(!font.HasCharacter(c,true,true))missing.Add(c);
            if(++uploads%8==0)yield return null;
        }
        check("Chinese font covers catalogue",missing.Count==0);if(missing.Count>0)File.AppendAllText(report,"Missing: "+new string(missing.ToArray())+"\n");
        // Confirm the global preference survives the real additive puzzle handoff and return.
        forestSubtitles.HideDialogue();forestSubtitles.SetCharactersPerSecond(ForestSubtitleCharactersPerSecond);SetStoryModeEnabled(true);RestartRun();SkipOpeningForVerification();ResetForestSubtitles();
        if(reelPortalHost==null)reelPortalHost=new GameObject("Language handoff").AddComponent<ReelPortalHost>();
        PrepareJourneyDestination();journeyStage=JourneyStage.EastJourney;EnsureAfterCapturePresentation();EnsureEastPaperContinuation();player.position=new Vector3(30,0,0);FollowPlayerCamera(100);
        var keyboard=Keyboard.current;float age=0;
        bool portalHidden=true;int portalFrames=0;
        while(!reelPortalHost.InLevel&&age<40){InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));age+=Time.unscaledDeltaTime;yield return null;if(reelPortalHost.IsBusy&&!reelPortalHost.InLevel){portalHidden&=!DongbaLanguageSwitch.Instance.SwitchCanvas.enabled;portalFrames++;}}
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        check("Reel entry hides language control throughout transition",portalHidden&&portalFrames>0);
        check("Chinese selection survives real puzzle entry",reelPortalHost.InLevel&&DongbaLanguage.Chinese&&DongbaLanguageSwitch.Instance!=null);
        check("Settings owns the language control",!DongbaLanguageSwitch.Instance.SwitchCanvas.enabled);
        if(reelPortalHost.InLevel){
            var puzzle=DialogueDisplay.Instance;puzzle.PlayBilingualLine("Gao","High ground for white.","高处为“白”。",true);puzzle.CompleteCurrentLine();yield return new WaitForEndOfFrame();
            check("Actual puzzle uses Chinese",puzzle.SubtitleText.text.Contains("高处为“白”"));
            DongbaLanguageCapture.Write(Camera.main,folder+"/actual-puzzle-zh.png");yield return PressStoryKey(Key.F8);
            check("F8 works inside puzzle",!DongbaLanguage.Chinese&&puzzle.SubtitleText.text.Contains("High ground"));
            DongbaLanguageCapture.Write(Camera.main,folder+"/actual-puzzle-en.png");
            var director=FindFirstObjectByType<PuzzleDirectorBase>();if(director!=null)PreparePuzzleExitForVerification(director);if(director!=null)typeof(PuzzleDirectorBase).GetMethod("CompletePuzzle",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(director,null);
            if(director!=null)yield return WalkSolvedPuzzleExitForVerification(director,keyboard);
            age=0;portalHidden=true;portalFrames=0;
            while((reelPortalHost.InLevel||reelPortalHost.IsBusy)&&age<18){age+=Time.unscaledDeltaTime;yield return null;if(reelPortalHost.PresentationTransitionActive){portalHidden&=!DongbaLanguageSwitch.Instance.SwitchCanvas.enabled;portalFrames++;}}
            check("Reel return hides language control throughout transition",portalHidden&&portalFrames>0);
            check("Language retained on return to reel",!reelPortalHost.InLevel&&!reelPortalHost.IsBusy&&!DongbaLanguage.Chinese&&gameObject.activeInHierarchy);
            check("F8 remains available on return",!DongbaLanguage.Chinese&&!DongbaLanguageSwitch.Instance.SwitchCanvas.enabled);
        }
        }finally{InputSystem.RemoveDevice(keys);DongbaLanguage.Set(previousLocale,false);if(hadPreference)PlayerPrefs.SetInt(DongbaLanguage.PreferenceKey,previousPreference);else PlayerPrefs.DeleteKey(DongbaLanguage.PreferenceKey);PlayerPrefs.Save();}
        File.AppendAllText(report,"Puzzle completion above is a handoff simulation, not a puzzle-solving test.\n");Application.Quit(passed?0:1);
    }
}}
