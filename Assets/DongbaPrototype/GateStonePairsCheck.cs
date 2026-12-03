using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;
using Ivan.Diorama;
using Ivan.Puzzle;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace DongbaPrototype {
// Explicit test entry only. Normal players never instantiate this runner or recording objects.
public sealed class GateStonePairsCheck : MonoBehaviour {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--gate-stone-pairs-check")<0)return;
        var go=new GameObject("Gate stone pair verification");DontDestroyOnLoad(go);go.AddComponent<GateStonePairsCheck>();
    }
    IEnumerator Start(){
        ObliqueForest forest=null;
        while(SceneManager.GetActiveScene().name!="ObliqueForest"||(forest=FindFirstObjectByType<ObliqueForest>())==null)yield return null;
        yield return new WaitForSeconds(1);
        yield return forest.CheckGateStonePairs();
    }
}
public partial class ObliqueForest {
    internal IEnumerator CheckGateStonePairs(){
        const string folder="Verification/gate-stone-pairs";
        Directory.CreateDirectory(folder);var report=new StringBuilder();bool passed=true;
        void Check(bool ok,string message){passed&=ok;report.AppendLine((ok?"PASS ":"FAIL ")+message);Debug.Log((ok?"PASS ":"FAIL ")+message);}
        void Save(){File.WriteAllText(folder+"/checks.txt",report.ToString());}
        IEnumerator Shot(string name){yield return new WaitForEndOfFrame();var im=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(folder+"/"+name+".png",im.EncodeToPNG());Destroy(im);}
        Application.logMessageReceived+=(message,stack,type)=>{if(type==LogType.Exception||type==LogType.Error){passed=false;report.AppendLine("FAIL Runtime: "+message);Save();}};
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var keys=InputSystem.AddDevice<Keyboard>();keys.MakeCurrent();
        void Input(params Key[] held){keys.MakeCurrent();InputSystem.QueueStateEvent(keys,new KeyboardState(held));}
        Screen.SetResolution(1278,718,false);yield return new WaitForSeconds(.2f);Screen.SetResolution(1280,720,false);
        DongbaLanguage.Set(DongbaLocale.Chinese,false);SetStoryModeEnabled(true);RestartRun();yield return null;JumpToDeveloperReel();
        float deadline=Time.realtimeSinceStartup+50;
        while((reelPortalHost==null||!reelPortalHost.InLevel)&&Time.realtimeSinceStartup<deadline){Input(Key.D);yield return null;}
        Input();yield return null;
        Check(reelPortalHost!=null&&reelPortalHost.InLevel&&SceneManager.GetActiveScene().name=="Beat_2_Cleansing_Impurity","Real reel entry reaches the authored snake scene");
        if(reelPortalHost==null||!reelPortalHost.InLevel){Save();Application.Quit(1);yield break;}
        yield return SecondWait(()=>CurrentSceneSkip.Available,8);FindFirstObjectByType<CurrentSceneSkip>()?.Skip();yield return SecondWait(()=>!CurrentSceneSkip.Executing,20);
        var director=FindFirstObjectByType<Puzzle1Director>();var exit=director.GetComponent<Puzzle1ExitJourney>();
        PreparePuzzleExitForVerification(director);yield return new WaitForSeconds(1.2f);
        var stones=new[]{(GameObject)SecondField(exit,"m_upperStone"),(GameObject)SecondField(exit,"m_upperOuterStone"),(GameObject)SecondField(exit,"m_lowerStone"),(GameObject)SecondField(exit,"m_lowerOuterStone")};
        bool allPresent=Array.TrueForAll(stones,s=>s!=null);
        Check(allPresent,"Both inner gate stones resolve their own outward sibling");
        if(!allPresent){Save();Application.Quit(1);yield break;}
        var start=new Vector3[4];var feetStart=new Vector3[4];var collisions=new Collider[4];
        for(int i=0;i<4;i++){start[i]=stones[i].transform.position;collisions[i]=stones[i].GetComponent<DioramaObstacle>().Collider;feetStart[i]=collisions[i].bounds.center;}
        Check(stones[0]!=stones[1]&&stones[1]!=stones[2]&&stones[2]!=stones[3]&&stones[0].transform.parent==stones[3].transform.parent,"All four original glyphs belong to the same gate, without duplicates");
        Check(!director.IsCompleted&&!exit.ExitReady&&Puzzle1Presentation.Blocks(director.gameObject.scene,new Vector3(96,0,0),.24f),"Unsolved gate remains locked");
        var actor=FindFirstObjectByType<DioramaPlayerController>();Vector3 before=actor.transform.position;
        var capture=new GameObject("Gate opening real-time capture").AddComponent<ChapterVideoCapture>();capture.Begin(folder+"/film");
        yield return Shot("01-closed");yield return new WaitForSeconds(.8f);
        // Checkpoint fixture emits solving only. Camera reveal, paired movement, dialogue and exit are real.
        typeof(PuzzleDirectorBase).GetMethod("CompletePuzzle",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(director,null);
        bool sameTranslation=true,constantSpacing=true,collidersFollow=true,ordering=true,noSideways=true,middleShot=false;int sampled=0;
        deadline=Time.realtimeSinceStartup+18;
        while(!exit.ExitReady&&Time.realtimeSinceStartup<deadline){
            float t=exit.StoneOpeningProgress;
            if(t>0){
                sampled++;
                for(int i=0;i<4;i++){
                    Vector3 expected=Vector3.forward*((i<2?1:-1)*5*t), actual=stones[i].transform.position-start[i];
                    sameTranslation&=(actual-expected).magnitude<.003f;
                    noSideways&=Mathf.Abs(actual.x)<.001f&&Mathf.Abs(actual.y)<.001f;
                    collidersFollow&=collisions[i].enabled&&((collisions[i].bounds.center-feetStart[i])-actual).magnitude<.003f;
                }
                constantSpacing&=((stones[1].transform.position-stones[0].transform.position)-(start[1]-start[0])).magnitude<.003f;
                constantSpacing&=((stones[3].transform.position-stones[2].transform.position)-(start[3]-start[2])).magnitude<.003f;
                ordering&=stones[1].transform.position.z>stones[0].transform.position.z&&stones[0].transform.position.z>stones[2].transform.position.z&&stones[2].transform.position.z>stones[3].transform.position.z;
            }
            if(!middleShot&&t>=.45f){middleShot=true;yield return Shot("02-opening");}
            yield return null;
        }
        Check(sampled>20&&middleShot,"Paired opening is sampled across the real animation, not just endpoints");
        Check(sameTranslation,"Upper two move +Z and lower two move -Z with identical per-pair displacement");
        Check(constantSpacing&&ordering,"Pair spacing and stone ordering remain unchanged; no stone crosses its neighbour");
        Check(noSideways,"No unintended horizontal or vertical drift");
        Check(collidersFollow,"All four existing obstacle footprints follow their glyphs throughout opening");
        Check(exit.ExitReady&&exit.UpperStoneTravel>4.99f&&exit.LowerStoneTravel>4.99f&&exit.UpperOuterStoneTravel>4.99f&&exit.LowerOuterStoneTravel>4.99f,"All four stones reach their intended open positions");
        Check(!exit.HasExited&&reelPortalHost.InLevel&&Vector3.Distance(before,actor.transform.position)<.1f,"Opening still waits for the player and does not auto-exit");
        yield return Shot("03-open");yield return new WaitForSeconds(1.4f);
        yield return SecondAdvance(keys,.65f);yield return WalkSolvedPuzzleExitForVerification(director,keys);yield return SecondWait(()=>!reelPortalHost.IsBusy,20);
        Check(!reelPortalHost.InLevel&&JourneyReelNextDestinationIndex==1,"After the departure line, real keyboard walking through the opened gate returns to the next reel section");
        yield return new WaitForSeconds(.6f);yield return capture.Finish();
        Check(!capture.HasCaptureErrors,"Normal-speed capture has no queue, readback, IO or missing-audio errors");
        Destroy(capture.gameObject);InputSystem.RemoveDevice(keys);
        report.AppendLine(passed?"RESULT PASS":"RESULT FAIL");Save();Application.Quit(passed?0:1);
    }
}}
