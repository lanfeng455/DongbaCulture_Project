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
    void CheckJourney(int node){
        var root=GameObject.Find("Modal Loading");
        var heading=root!=null?root.transform.Find("Journey/Heading")?.GetComponent<UnityEngine.UI.Text>():null;
        Check(heading!=null&&heading.text==DongbaStorySave.NodeName(node),"loading sheet names destination "+node);
        if(root!=null){
            Check(root.transform.Find("Journey/Gaolequ on foot/Traveller")!=null,"traveller on loading sheet "+node);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,"loading-"+node+".png"));
        }
    }
    IEnumerator ClickMenu(string name,bool record){
        UnityEngine.UI.Button button=null;
        foreach(var candidate in FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None))
            if(candidate.name==name&&candidate.IsActive()&&candidate.IsInteractable()){button=candidate;break;}
        Check(button!=null,"Enabled menu button "+name);
        if(button==null)yield break;
        button.Select();
        if(record)yield return new WaitForSecondsRealtime(1.5f);
        var pointer=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,pointer,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        CheckJourney(2);
    }
    [Serializable] sealed class JournalFixture{public int mask;}
    void CheckJournal(int mask,string label){
        var journal=FindFirstObjectByType<MemoryScroll>();
        Check(MemoryScroll.JourneyMask==mask && MemoryScroll.StoredMask==mask &&
            (journal==null || journal.Mask==mask),label+" / expected "+mask+", live "+MemoryScroll.JourneyMask);
    }
    IEnumerator Start(){
        Application.runInBackground=true;
        folder=Path.GetFullPath("Verification/story-save");Directory.CreateDirectory(folder);report=new StreamWriter(Path.Combine(folder,"checks.txt"));
        string directory=Path.Combine(Path.GetTempPath(),"DongbaStoryRoute-"+Guid.NewGuid().ToString("N"));
        using(DongbaLocalSave.BeginVerificationScope(directory)){
            yield return Wait(()=>DongbaInterface.Instance!=null&&FindFirstObjectByType<ObliqueForest>()!=null,"forest and interface initialized");
            var forest=FindFirstObjectByType<ObliqueForest>();if(forest==null){Finish();yield break;}
            forest.StartForestMode(true);yield return new WaitForSecondsRealtime(.5f);
            string snapshot=forest.CaptureForestSaveJson();Check(!string.IsNullOrEmpty(snapshot),"fixture captures real forest state");
            if(string.IsNullOrEmpty(snapshot)){Finish();yield break;}
            var ui=DongbaInterface.Instance;
            Check(DongbaStorySave.Clear()&&!DongbaStorySave.Available,"empty isolated story slot");
            var legacy=new DongbaStoryProgress{version=2,recentNode=6,unlockedMask=65};
            legacy.checkpoints.Add(new DongbaStoryCheckpoint{node=0,forestJson=snapshot});
            legacy.checkpoints.Add(new DongbaStoryCheckpoint{node=6,forestJson=snapshot,exitZ=3.5f});
            Check(DongbaLocalSave.Save("story",legacy),"write isolated legacy restoration checkpoint");
            DongbaStorySave.Invalidate();
            var upgraded=DongbaStorySave.Read();
            Check(upgraded!=null&&upgraded.version==3&&upgraded.recentNode==7&&upgraded.unlockedMask==129&&
                upgraded.Find(7)?.forestJson==snapshot&&upgraded.Find(7).exitZ==3.5f&&upgraded.Find(6)==null,
                "v2 restoration still opens restoration, not the fifth hill");
            Check(DongbaStorySave.Clear(),"remove isolated migration fixture");
            var allowed=new[]{0,96,97,99,103,103,127,127};
            for(int n=0;n<allowed.Length;n++)for(int mask=0;mask<128;mask++)
                if(MemoryScroll.AtEntrance(n,mask)!=(allowed[n]&mask))Check(false,"Invalid chapter filter "+n+" "+mask);
            Check(DongbaLocalSave.Save("memories",new JournalFixture{mask=103}),"Seed old journal through chestnut");
            ChapterVideoCapture film=null;
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--record-continue")>=0){
                film=new GameObject("Chapter verification video").AddComponent<ChapterVideoCapture>();
                film.Begin(folder+"/film");
            }
            ui.Open(DongbaInterface.Page.Pause);ui.Open(DongbaInterface.Page.Chapters);
            var art=Resources.Load<ChapterLandscape>("ChapterLandscape");
            Check(art!=null&&art.hill&&art.pine&&art.snake&&art.fox&&art.bear&&art.boar&&art.chestnut&&art.bird,"all chapter illustrations resolve to puzzle sprites");
            yield return ClickMenu(DongbaStorySave.NodeName(2),film!=null);
            yield return Wait(()=>SceneManager.GetActiveScene().name==DongbaStorySave.Scenes[2]&&ui.CurrentPage==DongbaInterface.Page.None&&FindFirstObjectByType<ReelPortalHost>()?.InLevel==true,"direct Beat3 without a checkpoint");
            DongbaStorySave.Invalidate();
            var first=DongbaStorySave.Read();
            Check(first?.recentNode==2&&!string.IsNullOrEmpty(first.Find(2)?.forestJson),"first direct jump persists a real entrance for Continue");
            if(failures>0){Finish();yield break;}
            CheckJournal(97,"Fox entrance excludes Hear and Divide");
            Check(first.Find(2).hasJournal && first.Find(2).journalMask==97,"Entrance persisted its own journal");
            string original=JsonUtility.ToJson(first.Find(2));
            yield return forest.ResumeStoryChapter(DongbaStorySave.NodeCount);
            DongbaStorySave.Invalidate();
            Check(!string.IsNullOrEmpty(forest.StoryLoadError)&&DongbaStorySave.Read()?.recentNode==2,"rejected destination leaves previous continuation intact");
            if(film!=null)yield return new WaitForSecondsRealtime(1.5f);
            ui.Open(DongbaInterface.Page.ReturnTitle);ui.Confirm();
            yield return Wait(()=>SceneManager.GetActiveScene().name=="Title"&&ui.CurrentPage==DongbaInterface.Page.None,"normal return-to-title completes");
            yield return Shot("01-title-continue");
            Check(DongbaLocalSave.Save("memories",new JournalFixture{mask=127}),"Inject unrelated later progress before Continue");
            yield return ClickMenu(DongbaInterface.Choose("Continue story","继续故事"),film!=null);
            yield return Wait(()=>SceneManager.GetActiveScene().name==DongbaStorySave.Scenes[2]&&ui.CurrentPage==DongbaInterface.Page.None&&FindFirstObjectByType<ReelPortalHost>()?.InLevel==true,"title Continue enters recent actual Beat3");
            Check(DongbaStorySave.Read()?.recentNode==2,"recent selection stays at Beat3");
            CheckJournal(97,"Continue restores the saved entrance despite later working file");
            if(failures>0){Finish();yield break;}
            yield return Shot("02-continued-beat3");
            if(film!=null)yield return new WaitForSecondsRealtime(1.5f);
            ui.Open(DongbaInterface.Page.Pause);ui.Open(DongbaInterface.Page.Chapters);yield return Shot("03-chapters");
            if(film!=null){yield return film.Finish();Destroy(film.gameObject);}
            ui.ChooseStoryChapter(1);CheckJourney(1);
            yield return Wait(()=>SceneManager.GetActiveScene().name==DongbaStorySave.Scenes[1]&&ui.CurrentPage==DongbaInterface.Page.None&&FindFirstObjectByType<ReelPortalHost>()?.InLevel==true,"pause chapter choice enters older actual Beat2");
            Check(!SceneManager.GetSceneByName(DongbaStorySave.Scenes[2]).isLoaded,"old additive Beat3 unloaded before replay");
            DongbaStorySave.Invalidate();
            var replay=DongbaStorySave.Read();
            Check(replay?.recentNode==1&&replay.Find(1)!=null&&JsonUtility.ToJson(replay.Find(2))==original,"new choice records Beat2 and preserves the exact Beat3 checkpoint");
            if(failures>0){Finish();yield break;}
            CheckJournal(96,"Snakes entrance retains only earned opening actions");
            yield return Shot("04-replayed-beat2");
            ui.Open(DongbaInterface.Page.Pause);ui.Open(DongbaInterface.Page.Chapters);ui.ChooseStoryChapter(0);CheckJourney(0);
            yield return Wait(()=>SceneManager.GetActiveScene().name=="ObliqueForest"&&ui.CurrentPage==DongbaInterface.Page.None&&FindFirstObjectByType<ReelPortalHost>()==null,"chapter zero returns to original forest without leftover host");
            forest=FindFirstObjectByType<ObliqueForest>();Check(forest!=null&&forest.StoryModeEnabled&&forest.InterfaceFatherPresent,"opening restores story and father at the safe start");
            DongbaStorySave.Invalidate();
            Check(DongbaStorySave.Read()?.recentNode==0,"opening selected after a later chapter is resumable");
            Check(!SceneManager.GetSceneByName(DongbaStorySave.Scenes[1]).isLoaded,"old Beat2 is unloaded");
            CheckJournal(0,"Opening replay starts with no entries");
            yield return Shot("05-opening-replay");
            Check(DongbaStorySave.Record(new DongbaStoryCheckpoint{node=3,forestJson=snapshot,hasJournal=true,journalMask=99,reelProgress=3410}),"Seed independent bear entrance");
            foreach(int node in new[]{3,4,5,6,7}){
                ui.Open(DongbaInterface.Page.Pause);ui.Open(DongbaInterface.Page.Chapters);ui.ChooseStoryChapter(node);CheckJourney(node);
                int expected=node;
                yield return Wait(()=>ui.CurrentPage==DongbaInterface.Page.None&&(expected==DongbaStorySave.RestorationNode?SceneManager.GetActiveScene().name=="ObliqueForest":SceneManager.GetActiveScene().name==DongbaStorySave.Scenes[expected]&&FindFirstObjectByType<ReelPortalHost>()?.InLevel==true),"actual safe entrance chapter "+node);
                if(failures>0){Finish();yield break;}
                DongbaStorySave.Invalidate();
                var progress=DongbaStorySave.Read();
                Check(progress?.recentNode==node&&progress.unlockedMask==(1<<(node+1))-1&&progress.checkpoints.Count==node+1&&JsonUtility.ToJson(progress.Find(2))==original,"chapter "+node+" persists once and keeps earlier checkpoints");
                CheckJournal(allowed[node],"Selected chapter includes all previous memories "+node);
                Check(progress.Find(node).journalMask==allowed[node],"Continue retains chapter journal "+node);
                if(node==7)Check(forest.ShownToShu==31,"Return reflects all five memories");
                yield return Shot("06-safe-chapter-"+node);
            }
            // Runtime-only override of the loaded settings object. Never change the asset.
            var settings=Resources.Load<DongbaChapterSettings>("DongbaChapterSettings");
            if(settings!=null&&!Application.isEditor){
                bool previous=settings.exhibitionAllChapters;
                string before=JsonUtility.ToJson(DongbaStorySave.Read());
                try{
                    settings.exhibitionAllChapters=true;
                    yield return forest.ResumeStoryChapter(0);
                    DongbaStorySave.Invalidate();
                    Check(string.IsNullOrEmpty(forest.StoryLoadError)&&forest.InterfaceFatherPresent&&JsonUtility.ToJson(DongbaStorySave.Read())==before,"exhibition replay never changes the normal continuation");
                    Check(MemoryScroll.JourneyMask==0 && MemoryScroll.StoredMask==127,"Exhibition resets view without overwriting player journal");
                }finally{settings.exhibitionAllChapters=previous;}
                forest.BeginNewStorySave();
                CheckJournal(0,"New journey starts empty");
            }

        }
        Directory.Delete(directory,true);Finish();
    }
    void Finish(){report.WriteLine(failures==0?"RESULT PASS":"RESULT FAIL");report.Flush();report.Dispose();Application.Quit(failures==0?0:1);}
}
}
