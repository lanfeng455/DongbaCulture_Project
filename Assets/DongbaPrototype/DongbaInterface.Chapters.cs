using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace DongbaPrototype { public sealed partial class DongbaInterface {
    int pendingStoryChapter=-2;
    public void ResumeStoryFromWorld(int node=-1){if(!loading)StartCoroutine(LoadStorySelection(node));}
    public void ContinueStory(){if(!DongbaStorySave.Available)return;pendingStoryChapter=-1;if(onTitle)BeginMode(true);else StartCoroutine(LoadStorySelection(-1));}
    public void ChooseStoryChapter(int node){
        if(node==0&&!DongbaStorySave.Available){pendingStoryChapter=-2;if(onTitle)BeginMode(true);else StartCoroutine(StartFirstStory());return;}
        if(!DongbaStorySave.Unlocked(DongbaStorySave.Read(),node))return;
        pendingStoryChapter=node;if(onTitle)BeginMode(true);else StartCoroutine(LoadStorySelection(node));
    }
    void BuildChapterChoices(){
        var progress=DongbaStorySave.Read();
        for(int i=0;i<DongbaStorySave.NodeCount;i++){
            int node=i;bool unlocked=i==0||DongbaStorySave.Unlocked(progress,i);
            var button=MenuButton((unlocked?"":"—  ")+DongbaStorySave.NodeName(i),134+i*48,()=>ChooseStoryChapter(node),i+1);button.interactable=unlocked;
            var rect=(RectTransform)button.transform;rect.sizeDelta=new Vector2(rect.sizeDelta.x,42);
            var text=button.GetComponentInChildren<Text>();if(text!=null)text.fontSize=20;
        }
        var note=DongbaUIStyle.Label("Safe chapter note",menuPage,Choose("Replay starts at a chapter entrance. Later unlocks remain.\nThe fifth mountain is not a playable chapter yet.","重玩从章节入口开始，保留后续已解锁章节。\n第五座山暂未开放为可玩章节。"),new Vector2(48,-492),new Vector2(525,64),17);note.color=DongbaUIStyle.Muted;
        MenuButton("Back",566,Back);
    }
    IEnumerator StartFirstStory(){
        forest?.SaveSandboxNow();Close(false);loading=true;Open(Page.Loading);Time.timeScale=1;AudioListener.pause=false;
        var host=FindFirstObjectByType<ReelPortalHost>();if(host!=null){yield return host.LeaveForInterface();Destroy(host.gameObject);}
        if(forest!=null){forest.StartForestMode(true);forest.BeginNewStorySave();}
        loading=false;Close();Time.timeScale=1;
    }
    IEnumerator LoadStorySelection(int node){
        if(forest==null)yield break;
        forest.SaveSandboxNow();Close(false);loading=true;Open(Page.Loading);Time.timeScale=1;AudioListener.pause=false;
        yield return forest.ResumeStoryChapter(node);
        loading=false;Close();Time.timeScale=1;
        if(!string.IsNullOrEmpty(forest.StoryLoadError)){Open(Page.Chapters);var label=DongbaUIStyle.Label("Load error",menuPage,forest.StoryLoadError,new Vector2(44,-494),new Vector2(532,64),18);label.color=DongbaUIStyle.Accent;}
    }
}}
