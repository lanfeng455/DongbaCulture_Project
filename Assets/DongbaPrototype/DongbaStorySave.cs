using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongbaPrototype {
[Serializable] public sealed class DongbaStoryCheckpoint {
    public int node,shownToShu;
    public int journalMask;
    public bool hasJournal;
    public string forestJson;
    public float reelProgress,exitZ;
    public bool hasForestExit,returningWithSoul;
}
[Serializable] public sealed class DongbaStoryProgress {
    public int version=3,recentNode,unlockedMask=1;
    public List<DongbaStoryCheckpoint> checkpoints=new List<DongbaStoryCheckpoint>();
    public DongbaStoryCheckpoint Find(int node)=>checkpoints.Find(x=>x!=null&&x.node==node);
}
public static class DongbaStorySave {
    public const int NodeCount=8;
    public const int RestorationNode=NodeCount-1;
    static bool cacheReady;static DongbaStoryProgress cached;
    public static int Revision {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetCache(){Invalidate();}
    public static void Invalidate(){cacheReady=false;cached=null;Revision++;}
    public static DongbaStoryProgress Read(){if(!cacheReady){cached=ReadUncached();cacheReady=true;}return cached;}
    public static readonly string[] Scenes={null,"Beat_2_Cleansing_Impurity","Beat_3 Fox 1","Beat_4 Bear and Pig","Beat_5 Walkthrough Hills","Beat_6 Bird God",NativeBeatExit.ShuScene,null};
    public static string NodeName(int node){
        string[] en={"Into the forest","First hill · Two snakes","Second hill · White fox","Third hill · Bear and boar","Across the hills · Journey","Fourth hill · Sacred bird","Fifth hill · Shu","Return · Restore the forest"};
        string[] zh={"入林","第一座山 · 双蛇","第二座山 · 白狐","第三座山 · 黑熊与白猪","跋涉群山 · 行旅","第四座山 · 神鸟","第五座山 · 署","归来 · 修复森林"};
        return DongbaInterface.Choose(en[Mathf.Clamp(node,0,NodeCount-1)],zh[Mathf.Clamp(node,0,NodeCount-1)]);
    }
    static DongbaStoryProgress ReadUncached(){
        var data=DongbaLocalSave.Load<DongbaStoryProgress>("story");
        if(data==null||data.checkpoints==null)return null;
        if(data.version==1){
            // Seamless v1 (6-node) -> v2 (7-node with Beat 5 inserted at node 4) migration.
            int Remap(int n)=>n>=4?n+1:n;
            data.recentNode=Remap(data.recentNode);
            int mask=0;
            for(int i=0;i<6;i++)if((data.unlockedMask&(1<<i))!=0)mask|=1<<Remap(i);
            foreach(var item in data.checkpoints)if(item!=null)item.node=Remap(item.node);
            // If old Beat 6 (now node 5) was already reached, also unlock new node 4 (Beat 5) using its safe post-Beat-4 snapshot so there is no locked gap.
            var migratedBird=data.Find(5);
            if((mask&(1<<5))!=0&&migratedBird!=null&&data.Find(4)==null){
                mask|=1<<4;
                data.checkpoints.Add(new DongbaStoryCheckpoint{node=4,forestJson=migratedBird.forestJson,reelProgress=migratedBird.reelProgress,exitZ=migratedBird.exitZ,hasForestExit=migratedBird.hasForestExit});
            }
            data.unlockedMask=mask;
            data.version=2;
        }
        if(data.version==2){
            // The original restoration checkpoint remains a restoration checkpoint.
            if(data.recentNode==6)data.recentNode=RestorationNode;
            foreach(var item in data.checkpoints)if(item!=null&&item.node==6)item.node=RestorationNode;
            if((data.unlockedMask&64)!=0)data.unlockedMask=(data.unlockedMask&63)|(1<<RestorationNode);
            data.version=3;
        }
        if(data.version!=3||data.recentNode<0||data.recentNode>=NodeCount)return null;
        if(data.Find(data.recentNode)==null)return null;
        foreach(var item in data.checkpoints)if(item==null||item.node<0||item.node>=NodeCount||string.IsNullOrEmpty(item.forestJson))return null;
        return data;
    }
    public static bool Available=>!DongbaLocalSave.IsVerificationRun&&Read()!=null;
    public static bool Unlocked(DongbaStoryProgress data,int node)=>node>=0&&node<NodeCount&&(DongbaChapterSettings.Exhibition||(data!=null&&(data.unlockedMask&(1<<node))!=0&&data.Find(node)!=null));
    public static bool Record(DongbaStoryCheckpoint checkpoint){
        if(DongbaLocalSave.IsVerificationRun||DongbaChapterSettings.Exhibition||checkpoint==null)return false;
        var current=Read();var data=current!=null?JsonUtility.FromJson<DongbaStoryProgress>(JsonUtility.ToJson(current)):new DongbaStoryProgress();
        // Snapshot every legacy entrance before switching the working slot to an earlier chapter.
        if(data.checkpoints.Exists(x=>!x.hasJournal)){
            int legacy=MemoryScroll.StoredMask;
            foreach(var item in data.checkpoints)if(!item.hasJournal){
                item.journalMask=MemoryScroll.AtEntrance(item.node,legacy);
                item.hasJournal=true;
            }
        }
        data.checkpoints.RemoveAll(x=>x.node==checkpoint.node);data.checkpoints.Add(checkpoint);
        data.unlockedMask|=1<<checkpoint.node;data.recentNode=checkpoint.node;
        bool result=DongbaLocalSave.Save("story",data);Invalidate();return result;
    }
    public static bool SelectRecent(int node){
        if(DongbaLocalSave.IsVerificationRun||DongbaChapterSettings.Exhibition)return false;
        var current=Read();if(!Unlocked(current,node))return false;var data=JsonUtility.FromJson<DongbaStoryProgress>(JsonUtility.ToJson(current));data.recentNode=node;bool result=DongbaLocalSave.Save("story",data);Invalidate();return result;
    }
    public static bool Clear(){bool result=DongbaLocalSave.IsVerificationRun||DongbaChapterSettings.Exhibition||DongbaLocalSave.Delete("story");Invalidate();return result;}
}
}
