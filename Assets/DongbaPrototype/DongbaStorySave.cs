using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongbaPrototype {
[Serializable] public sealed class DongbaStoryCheckpoint {
    public int node;
    public string forestJson;
    public float reelProgress,exitZ;
    public bool hasForestExit;
}
[Serializable] public sealed class DongbaStoryProgress {
    public int version=1,recentNode,unlockedMask=1;
    public List<DongbaStoryCheckpoint> checkpoints=new List<DongbaStoryCheckpoint>();
    public DongbaStoryCheckpoint Find(int node)=>checkpoints.Find(x=>x!=null&&x.node==node);
}
public static class DongbaStorySave {
    public const int NodeCount=6;
    static bool cacheReady;static DongbaStoryProgress cached;
    public static int Revision {get;private set;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetCache(){Invalidate();}
    public static void Invalidate(){cacheReady=false;cached=null;Revision++;}
    public static DongbaStoryProgress Read(){if(!cacheReady){cached=ReadUncached();cacheReady=true;}return cached;}
    public static readonly string[] Scenes={null,"Beat_2_Cleansing_Impurity","Beat_3 Fox 1","Beat_4 Bear and Pig","Beat_6 Bird God",null};
    public static string NodeName(int node){
        string[] en={"Into the forest","First hill · Two snakes","White mountains, black water","Bear and wild boar","Fourth hill · Sacred bird","Return · Restore the forest"};
        string[] zh={"入林","第一座山 · 双蛇","山巅 · 白山黑水","熊与野猪","第四座山 · 神鸟","归来 · 修复森林"};
        return DongbaInterface.Choose(en[Mathf.Clamp(node,0,5)],zh[Mathf.Clamp(node,0,5)]);
    }
    static DongbaStoryProgress ReadUncached(){
        var data=DongbaLocalSave.Load<DongbaStoryProgress>("story");
        if(data==null||data.version!=1||data.checkpoints==null||data.recentNode<0||data.recentNode>=NodeCount)return null;
        if(data.Find(data.recentNode)==null)return null;
        foreach(var item in data.checkpoints)if(item==null||item.node<0||item.node>=NodeCount||string.IsNullOrEmpty(item.forestJson))return null;
        return data;
    }
    public static bool Available=>!DongbaLocalSave.IsVerificationRun&&Read()!=null;
    public static bool Unlocked(DongbaStoryProgress data,int node)=>node>=0&&node<NodeCount&&(DongbaChapterSettings.Exhibition||(data!=null&&(data.unlockedMask&(1<<node))!=0&&data.Find(node)!=null));
    public static bool Record(DongbaStoryCheckpoint checkpoint){
        if(DongbaLocalSave.IsVerificationRun||DongbaChapterSettings.Exhibition||checkpoint==null)return false;
        var current=Read();var data=current!=null?JsonUtility.FromJson<DongbaStoryProgress>(JsonUtility.ToJson(current)):new DongbaStoryProgress();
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
