using System;
using System.IO;
namespace DongbaPrototype {
public static class DongbaLocalSaveCheck {
    [Serializable] sealed class Sample {public int value;}
    public static void Verify(Action<bool,string> check){
        string directory=Path.Combine(Path.GetTempPath(),"DongbaSaveCheck-"+Guid.NewGuid().ToString("N"));
        using(DongbaLocalSave.BeginVerificationScope(directory)){
            check(DongbaLocalSave.Save("sandbox",new Sample{value=42}),"independent sandbox slot writes");
            for(int i=0;i<6;i++)check(DongbaStorySave.Record(new DongbaStoryCheckpoint{node=i,forestJson="{}",reelProgress=i*100}),"story checkpoint "+i+" writes");
            var data=DongbaStorySave.Read();check(data!=null&&data.recentNode==5&&data.unlockedMask==63,"six safe nodes unlock in order");
            check(DongbaStorySave.SelectRecent(1)&&DongbaStorySave.Read().recentNode==1&&DongbaStorySave.Read().unlockedMask==63,"earlier replay preserves later unlocks");
            DongbaStorySave.Record(new DongbaStoryCheckpoint{node=2,forestJson="{}",reelProgress=200});
            check(DongbaStorySave.Read().recentNode==2&&DongbaStorySave.Read().unlockedMask==63,"replay advances current route without lowering unlocked chapters");
            File.WriteAllText(Path.Combine(directory,"story.json"),"broken");DongbaStorySave.Invalidate();
            check(DongbaStorySave.Read()!=null&&DongbaStorySave.Read().recentNode==1,"broken primary recovers previous valid atomic backup");
            check(DongbaLocalSave.Load<Sample>("sandbox").value==42,"story damage does not alter sandbox slot");
            DongbaStorySave.Clear();check(!DongbaStorySave.Available&&DongbaLocalSave.Exists("sandbox"),"story restart clears only story primary and backup");
            DongbaLocalSave.Delete("sandbox");check(!DongbaLocalSave.Exists("sandbox"),"sandbox explicit reset clears its slot");
            check(DongbaStorySave.Scenes[1]=="Beat_2_Cleansing_Impurity"&&DongbaStorySave.Scenes[2]=="Beat_3 Fox 1"&&DongbaStorySave.Scenes[3]=="Beat_4 Bear and Pig"&&DongbaStorySave.Scenes[4]=="Beat_6 Bird God","chapter mapping preserves actual 2/3/4/6 sequence and no invented fifth hill");
        }
        // This is a newly created isolated test directory, never user progress.
        Directory.Delete(directory,true);
    }
}}
