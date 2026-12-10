using System.Collections;
using System.Collections.Generic;
using DongbaPrototype;
using UnityEngine;
namespace DongbaXR {public sealed partial class DongbaPicoMR {
    // -3 sandbox; -2 new story; -1 continue; 0..NodeCount-1 chapter starts.
    int savedEntryChoice=-3;
    List<int> cachedEntryChoices;int entrySaveRevision=-1;bool entryExhibition;
    List<int> EntryChoices(){
        bool exhibit=DongbaChapterSettings.Exhibition;
        if(cachedEntryChoices!=null&&entrySaveRevision==DongbaStorySave.Revision&&entryExhibition==exhibit)return cachedEntryChoices;
        var values=new List<int>{-3,-2};
        if(DongbaStorySave.Available)values.Add(-1);
        for(int i=0;i<DongbaStorySave.NodeCount;i++)values.Add(i);
        cachedEntryChoices=values;entrySaveRevision=DongbaStorySave.Revision;entryExhibition=exhibit;return values;
    }
    string EntryChoiceName(int value){
        if(value==-3)return DongbaInterface.Choose("Sandbox Mode","沙盒模式");
        if(value==-2)return DongbaInterface.Choose("New story","重新开始故事");
        if(value==-1)return DongbaInterface.Choose("Continue story","继续故事");
        return DongbaStorySave.NodeName(value);
    }
    void CycleSavedEntry(){var choices=EntryChoices();int index=choices.IndexOf(savedEntryChoice);savedEntryChoice=choices[(index+1)%choices.Count];startInSandbox=savedEntryChoice==-3;}
    void RefreshSavedEntry(){
        if(forestStarted)return;
        var choices=EntryChoices();int index=choices.IndexOf(savedEntryChoice);if(index<0){savedEntryChoice=-3;index=0;}
        entryStoryText.text=EntryChoiceName(savedEntryChoice);
        entrySandboxText.text=DongbaInterface.Choose("Next: ","下一项：")+EntryChoiceName(choices[(index+1)%choices.Count]);
        entryStoryText.fontSize=28;entrySandboxText.fontSize=25;
        entryStoryPaper.color=new Color(.88f,.82f,.68f);entrySandboxPaper.color=Color.white;
        entryStoryText.color=DongbaUIStyle.Accent;entrySandboxText.color=DongbaUIStyle.Muted;
        if(savedEntryChoice>=-1)entryCopy.text=DongbaChapterSettings.Exhibition
            ?DongbaInterface.Choose("Exhibition mode. Story progress will not be saved.","展示模式不会保存故事进度。")
            :DongbaInterface.Choose("Start at the chapter entrance.\nContinue will return here.","从章节入口开始。\n下次可从这里继续故事。");
        else if(savedEntryChoice==-2&&DongbaStorySave.Available)entryCopy.text=DongbaInterface.Choose("Starts over and clears story progress.\nYour sandbox stays unchanged.","重新开始并清除故事进度。\n沙盒存档不受影响。");
        entryHint.text=DongbaInterface.Choose("X: next choice · A: choose, then place","X 切换选项 · A 确认后安放森林");
    }
    IEnumerator ResumePlacedStory(){
        // Ready is assigned by UpdatePlacementVisibility after the current Place call.
        yield return null;
        while(!forest.XRExperienceReady)yield return null;
        var menu=DongbaInterface.Instance;
        if(menu!=null)yield return menu.LoadPlacedChapter(savedEntryChoice);
        else yield return forest.ResumeStoryChapter(savedEntryChoice);
        if(!string.IsNullOrEmpty(forest.StoryLoadError))Debug.LogWarning("[ForestSave] "+forest.StoryLoadError);
    }
    void BeginPlacedSavedMode(){
        if(startInSandbox)return;
        if(savedEntryChoice>=-1)StartCoroutine(ResumePlacedStory());
        else {DongbaStorySave.Clear();forest.BeginNewStorySave();}
    }
}}
