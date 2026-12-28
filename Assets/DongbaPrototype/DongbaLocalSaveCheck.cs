using System;
using System.IO;
namespace DongbaPrototype {
public static class DongbaLocalSaveCheck {
    [Serializable] sealed class Sample {public int value;}
    public static void Verify(Action<bool,string> check){
        string directory=Path.Combine(Path.GetTempPath(),"DongbaSaveCheck-"+Guid.NewGuid().ToString("N"));
        using(DongbaLocalSave.BeginVerificationScope(directory)){
            check(DongbaLocalSave.Save("sandbox",new Sample{value=42}),"independent sandbox slot writes");
            for(int i=0;i<DongbaStorySave.NodeCount;i++)check(DongbaStorySave.Record(new DongbaStoryCheckpoint{node=i,forestJson="{}",reelProgress=i*100}),"story checkpoint "+i+" writes");
            int fullMask=(1<<DongbaStorySave.NodeCount)-1;
            var data=DongbaStorySave.Read();check(data!=null&&data.recentNode==DongbaStorySave.RestorationNode&&data.unlockedMask==fullMask,"all seven safe nodes unlock in order");
            check(DongbaStorySave.SelectRecent(1)&&DongbaStorySave.Read().recentNode==1&&DongbaStorySave.Read().unlockedMask==fullMask,"earlier replay preserves later unlocks");
            DongbaStorySave.Record(new DongbaStoryCheckpoint{node=2,forestJson="{}",reelProgress=200});
            check(DongbaStorySave.Read().recentNode==2&&DongbaStorySave.Read().unlockedMask==fullMask,"replay advances current route without lowering unlocked chapters");
            File.WriteAllText(Path.Combine(directory,"story.json"),"broken");DongbaStorySave.Invalidate();
            check(DongbaStorySave.Read()!=null&&DongbaStorySave.Read().recentNode==1,"broken primary recovers previous valid atomic backup");
            check(DongbaLocalSave.Load<Sample>("sandbox").value==42,"story damage does not alter sandbox slot");
            DongbaStorySave.Clear();check(!DongbaStorySave.Available&&DongbaLocalSave.Exists("sandbox"),"story restart clears only story primary and backup");
            // Verify v1 (6-node) save transparently migrates to v2 (7-node) without losing chapters or creating locked gaps.
            var legacyV1=new DongbaStoryProgress{version=1,recentNode=4,unlockedMask=63};
            for(int i=0;i<6;i++)legacyV1.checkpoints.Add(new DongbaStoryCheckpoint{node=i,forestJson="{}",reelProgress=i*100});
            DongbaLocalSave.Save("story",legacyV1);DongbaStorySave.Invalidate();
            var migrated=DongbaStorySave.Read();
            check(migrated!=null&&migrated.version==2&&migrated.recentNode==5&&migrated.unlockedMask==fullMask&&migrated.Find(4)!=null&&migrated.Find(5)!=null&&migrated.Find(6)!=null,"v1 six-node story save migrates cleanly to v2 seven-node save with no locked gap");
            DongbaStorySave.Clear();
            DongbaLocalSave.Delete("sandbox");check(!DongbaLocalSave.Exists("sandbox"),"sandbox explicit reset clears its slot");
            check(DongbaStorySave.Scenes[1]=="Beat_2_Cleansing_Impurity"&&DongbaStorySave.Scenes[2]=="Beat_3 Fox 1"&&DongbaStorySave.Scenes[3]=="Beat_4 Bear and Pig"&&DongbaStorySave.Scenes[4]=="Beat_5 Walkthrough Hills"&&DongbaStorySave.Scenes[5]=="Beat_6 Bird God","chapter mapping preserves full 2/3/4/5/6 sequence");
        }
        // This is a newly created isolated test directory, never user progress.
        Directory.Delete(directory,true);
    }
}}
