using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace DongbaPrototype { public sealed partial class DongbaInterface {
    int pendingStoryChapter=-2;
    static int ChapterDestination(int node)=>node==-1?(DongbaStorySave.Read()?.recentNode??0):Mathf.Max(0,node);
    public void ResumeStoryFromWorld(int node=-1){if(!loading)StartCoroutine(LoadStorySelection(node));}
    public void ContinueStory(){if(!DongbaStorySave.Available)return;pendingStoryChapter=-1;if(onTitle)BeginMode(true,true);else StartCoroutine(LoadStorySelection(-1));}
    public void ChooseStoryChapter(int node){
        if(node==0&&!DongbaStorySave.Available){pendingStoryChapter=-2;if(onTitle)BeginMode(true,true);else StartCoroutine(StartFirstStory());return;}
        if(node<0||node>=DongbaStorySave.NodeCount)return;
        pendingStoryChapter=node;if(onTitle)BeginMode(true,true);else StartCoroutine(LoadStorySelection(node));
    }
    void BuildChapterChoices(){
        for(int i=0;i<DongbaStorySave.NodeCount;i++){
            int node=i;
            var button=MenuButton(DongbaStorySave.NodeName(i),128+i*45,()=>ChooseStoryChapter(node),i+1);button.interactable=true;
            var rect=(RectTransform)button.transform;rect.sizeDelta=new Vector2(rect.sizeDelta.x,42);
            var text=button.GetComponentInChildren<Text>();if(text!=null)text.fontSize=20;
        }
        var note=DongbaUIStyle.Label("Safe chapter note",menuPage,Choose("Select any chapter to jump directly to its entrance.\nEarlier chapters’ memories will be in your journal.","可直接选择任意章节从入口开始体验。\n行记会收录此前章节的全部记忆。"),new Vector2(48,-492),new Vector2(525,64),17);note.color=DongbaUIStyle.Muted;
        MenuButton("Back",566,Back);
    }
    IEnumerator StartFirstStory(){
        forest?.SaveSandboxNow();Close(false);ShowJourney(0);yield return null;
        var host=FindFirstObjectByType<ReelPortalHost>();if(host!=null){yield return host.LeaveForInterface();Destroy(host.gameObject);}
        if(forest!=null){forest.StartForestMode(true);forest.BeginNewStorySave();}
        loading=false;Close();Time.timeScale=1;
    }
    public IEnumerator LoadPlacedChapter(int node){
        if(!loading)yield return LoadStorySelection(node);
    }
    IEnumerator LoadStorySelection(int node){
        if(forest==null)yield break;
        if(page!=Page.Loading){
            forest.SaveSandboxNow();Close(false);ShowJourney(ChapterDestination(node));
            yield return null; // Paint before synchronous checkpoint restoration.
        }
        yield return forest.ResumeStoryChapter(node,completeEarlier:node>0);
        loading=false;Close();Time.timeScale=1;
        if(!forest.XRTrackingControlsCamera&&!string.IsNullOrEmpty(forest.StoryLoadError)){Open(Page.Chapters);var label=DongbaUIStyle.Label("Load error",menuPage,forest.StoryLoadError,new Vector2(44,-494),new Vector2(532,64),18);label.color=DongbaUIStyle.Accent;}
    }
}}
