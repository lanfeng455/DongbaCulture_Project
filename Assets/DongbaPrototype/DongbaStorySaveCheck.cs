using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace DongbaPrototype {
// Explicit native opt-in. Uses real title/pause callbacks and real additive loads.
public sealed class DongbaStorySaveCheck:MonoBehaviour {
    static bool started;
    StreamWriter report;int failures;string folder;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){started=false;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){
        if(started||Array.IndexOf(Environment.GetCommandLineArgs(),"--story-save-check")<0)return;
        started=true;var go=new GameObject("Story save runtime verification");DontDestroyOnLoad(go);go.AddComponent<DongbaStorySaveCheck>();
    }
    void Check(bool value,string label){report.WriteLine((value?"PASS ":"FAIL ")+label);report.Flush();Debug.Log("[StorySaveCheck] "+(value?"PASS ":"FAIL ")+label);if(!value)failures++;}
    IEnumerator Wait(Func<bool> ready,string label,float seconds=45){float end=Time.realtimeSinceStartup+seconds;while(!ready()&&Time.realtimeSinceStartup<end)yield return null;Check(ready(),label);}
    IEnumerator Shot(string name){yield return new WaitForSecondsRealtime(.7f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(folder,name+".png"));yield return null;}
    IEnumerator Start(){
        folder=Path.GetFullPath("Verification/story-save");Directory.CreateDirectory(folder);report=new StreamWriter(Path.Combine(folder,"checks.txt"));
        string directory=Path.Combine(Path.GetTempPath(),"DongbaStoryRoute-"+Guid.NewGuid().ToString("N"));
        using(DongbaLocalSave.BeginVerificationScope(directory)){
            yield return Wait(()=>DongbaInterface.Instance!=null&&FindFirstObjectByType<ObliqueForest>()!=null,"forest and interface initialized");
            var forest=FindFirstObjectByType<ObliqueForest>();if(forest==null){Finish();yield break;}
            forest.StartForestMode(true);yield return new WaitForSecondsRealtime(.5f);
            string snapshot=forest.CaptureForestSaveJson();Check(!string.IsNullOrEmpty(snapshot),"fixture captures real forest state");
            if(string.IsNullOrEmpty(snapshot)){Finish();yield break;}
            int fullMask=(1<<DongbaStorySave.NodeCount)-1;
            for(int node=0;node<DongbaStorySave.NodeCount;node++)DongbaStorySave.Record(new DongbaStoryCheckpoint{node=node,forestJson=snapshot,reelProgress=2000+node*600,hasForestExit=true,exitZ=0});
            DongbaStorySave.SelectRecent(2);
            var ui=DongbaInterface.Instance;ui.Open(DongbaInterface.Page.ReturnTitle);ui.Confirm();
            yield return Wait(()=>SceneManager.GetActiveScene().name=="Title"&&ui.CurrentPage==DongbaInterface.Page.None,"normal return-to-title completes");
            yield return Shot("01-title-continue");
            ui.ContinueStory();
            yield return Wait(()=>SceneManager.GetActiveScene().name==DongbaStorySave.Scenes[2]&&ui.CurrentPage==DongbaInterface.Page.None&&FindFirstObjectByType<ReelPortalHost>()?.InLevel==true,"title Continue enters recent actual Beat3");
            Check(DongbaStorySave.Read()?.recentNode==2,"recent selection stays at Beat3");
            if(failures>0){Finish();yield break;}
            yield return Shot("02-continued-beat3");
            ui.Open(DongbaInterface.Page.Pause);ui.Open(DongbaInterface.Page.Chapters);yield return Shot("03-chapters");ui.ChooseStoryChapter(1);
            yield return Wait(()=>SceneManager.GetActiveScene().name==DongbaStorySave.Scenes[1]&&ui.CurrentPage==DongbaInterface.Page.None&&FindFirstObjectByType<ReelPortalHost>()?.InLevel==true,"pause chapter choice enters older actual Beat2");
            Check(!SceneManager.GetSceneByName(DongbaStorySave.Scenes[2]).isLoaded,"old additive Beat3 unloaded before replay");
            Check(DongbaStorySave.Read()?.recentNode==1&&DongbaStorySave.Read()?.unlockedMask==fullMask,"backward replay updates recent but keeps all reached chapters");
            if(failures>0){Finish();yield break;}
            yield return Shot("04-replayed-beat2");
            ui.Open(DongbaInterface.Page.Pause);ui.Open(DongbaInterface.Page.Chapters);ui.ChooseStoryChapter(0);
            yield return Wait(()=>SceneManager.GetActiveScene().name=="ObliqueForest"&&ui.CurrentPage==DongbaInterface.Page.None&&FindFirstObjectByType<ReelPortalHost>()==null,"chapter zero returns to original forest without leftover host");
            forest=FindFirstObjectByType<ObliqueForest>();Check(forest!=null&&forest.StoryModeEnabled&&forest.InterfaceFatherPresent,"opening restores story and father at the safe start");
            Check(!SceneManager.GetSceneByName(DongbaStorySave.Scenes[1]).isLoaded,"old Beat2 is unloaded");
            yield return Shot("05-opening-replay");
            foreach(int node in new[]{3,4,5,6}){
                ui.Open(DongbaInterface.Page.Pause);ui.Open(DongbaInterface.Page.Chapters);ui.ChooseStoryChapter(node);
                int expected=node;
                yield return Wait(()=>ui.CurrentPage==DongbaInterface.Page.None&&(expected==DongbaStorySave.RestorationNode?SceneManager.GetActiveScene().name=="ObliqueForest":SceneManager.GetActiveScene().name==DongbaStorySave.Scenes[expected]&&FindFirstObjectByType<ReelPortalHost>()?.InLevel==true),"actual safe entrance chapter "+node);
                if(failures>0){Finish();yield break;}
                Check(DongbaStorySave.Read()?.recentNode==node&&DongbaStorySave.Read()?.unlockedMask==fullMask,"chapter "+node+" recent and unlock state preserved");
                yield return Shot("06-safe-chapter-"+node);
            }

        }
        Directory.Delete(directory,true);Finish();
    }
    void Finish(){report.WriteLine(failures==0?"RESULT PASS":"RESULT FAIL");report.Flush();report.Dispose();Application.Quit(failures==0?0:1);}
}
}
