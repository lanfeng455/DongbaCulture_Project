using System.Collections;
using UnityEngine;
using Ivan.Diorama;
using Ivan.Puzzle;
using Ivan.Scroll;
namespace DongbaPrototype {public partial class ObliqueForest {
    IEnumerator VerifyOpeningResources(){
        SetStoryModeEnabled(true);RestartRun();SkipOpeningForVerification();fatherNextSwing=9999;
        SecondAssert(HuntingResourceGoal==10&&HuntingResourceProgress==0,"Opening resource target uses the existing ten-point threshold");
        var animal=animals.Find(a=>a.health>0);animal.health=2;ApplyEcologyHit(animal);
        SecondAssert(HuntingResourceProgress==0,"An injured animal does not count as supplies");
        ApplyEcologyHit(animal,true);SecondAssert(HuntingResourceProgress==2,"A killed animal adds two supplies");
        var tree=plants.Find(a=>a.tree&&a.health>0);while(tree.health>0)ApplyEcologyHit(tree,true);
        ApplyEcologyHit(tree);SecondAssert(HuntingResourceProgress==3,"Felling adds one supply and repeated hits do not count twice");
        DongbaLanguage.Set(DongbaLocale.Chinese,false);yield return new WaitForSeconds(.5f);
        SecondAssert(journeyObjective.text.Contains("3/10")&&objectiveDetail.text.Contains("动物 +2"),"Chinese objective shows live progress and action weights");
        yield return SecondShot("resources-zh");DongbaLanguage.Set(DongbaLocale.English,false);yield return new WaitForSeconds(.5f);
        SecondAssert(journeyObjective.text.Contains("3/10")&&objectiveDetail.text.Contains("Animal kill +2"),"English objective retains progress and action weights");
        yield return SecondShot("resources-en");yield return new WaitForSeconds(6.4f);
        SecondAssert(journeyObjective.gameObject.activeInHierarchy&&journeyObjective.text.Contains("3/10"),"Resource progress remains visible after the chapter note folds");
        var fatherAnimal=animals.Find(a=>a.health>0);fatherAnimal.health=2;fatherAnimal.fatherHalfHits=0;
        for(int i=0;i<4;i++)ApplyFatherLightHit(fatherAnimal);
        SecondAssert(HuntingResourceProgress==5,"Father's four-hit kill contributes to the same resource total");
        while(HuntingResourceProgress<9)RegisterDamage();UpdateStoryJourney(.016f);
        SecondAssert(journeyStage==JourneyStage.Hunting,"Nine supplies do not start the boar scene");
        RegisterDamage();UpdateStoryJourney(.016f);SecondAssert(HuntingResourceProgress==10&&journeyStage==JourneyStage.BoarPass,"Ten supplies start the existing boar scene once");
        RestartRun();SecondAssert(HuntingResourceProgress==0,"Restart clears opening supplies");
    }
    IEnumerator VerifyFirstHillCruise(){
        var actor=FindFirstObjectByType<DioramaPlayerController>();var director=FindFirstObjectByType<ScrollPlayDirector>();
        // The previous intro pass has closed the one-way gate behind the actor at x=35.
        // Replay from before that gate only after restoring its authored initial state;
        // rearm its real x=43.53 sequence so the return barrier must close again on this pass.
        var entryGate=GameObject.Find("Puzzle 1 前碰撞 TODO");
        if(entryGate!=null)entryGate.SetActive(false);
        foreach(var sequence in FindObjectsByType<StorySequencePlayer>(FindObjectsSortMode.None))
            if(sequence.gameObject.scene==actor.gameObject.scene&&Mathf.Abs(sequence.transform.position.x-43.53f)<.01f)
                typeof(StorySequencePlayer).GetField("m_hasFired",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(sequence,false);
        var rb=actor.GetComponent<Rigidbody>();rb.position=new Vector3(-63,0,0);actor.transform.position=rb.position;rb.linearVelocity=Vector3.zero;Physics.SyncTransforms();
        director.StartAutoPlay(48);float start=Time.realtimeSinceStartup;
        yield return SecondWait(()=>director.HasFinished,22);float elapsed=Time.realtimeSinceStartup-start;
        if(!director.HasFinished){Debug.Log("Cruise failed position="+actor.transform.position+" velocity="+rb.linearVelocity+" hold="+SecondField(director,"m_holdForDialogue"));yield return SecondShot("cruise-failure");}
        SecondAssert(director.HasFinished&&!actor.CinematicActive&&elapsed<17&&elapsed>12,"Post-fox travel finishes smoothly at puzzle entrance in "+elapsed.ToString("F2")+"s (old distance/base speed: 27.75s)");
        SecondAssert(entryGate!=null&&entryGate.activeSelf,"Native one-way entry barrier closes behind the actor after the replayed approach");
        SecondAssert(Mathf.Abs(actor.MoveSpeed-4)<.01f&&Time.timeScale==1,"Cruise does not change manual move speed or global time");
    }
    IEnumerator VerifySnakeGaze(){
        var director=FindFirstObjectByType<Puzzle1Director>();var pair=FindFirstObjectByType<EntangledSnakePair>();pair.Split();yield return new WaitForSeconds(.8f);director.enabled=false;
        var white=director.WhiteSnake;var black=director.BlackSnake;
        foreach(var snake in new[]{white,black}){
            snake.EnterFree();var target=snake==white?new Vector3(78,0,2):new Vector3(85,0,-2);
            var obstacle=snake.GetComponent<DioramaObstacle>();var delta=target-obstacle.Collider.bounds.center;delta.y=0;
            snake.transform.position+=delta;snake.GetComponent<Rigidbody>().position=snake.transform.position;
        }
        Physics.SyncTransforms();var gaze=FindFirstObjectByType<SightLineVisual>();var line=gaze.GetComponent<LineRenderer>();
        gaze.SetBlocked(false);gaze.SetVisible(false);gaze.SetVisible(true);yield return null;yield return null;
        SecondAssert(line.enabled&&line.startWidth>=.09f&&line.startColor.a>.7f,"Snake gaze is visible at its pulse crest with wider ink line");yield return SecondShot("gaze-bright");
        yield return new WaitForSeconds(1.15f);SecondAssert(line.startColor.a<.23f,"Snake gaze fades softly between pulses");yield return SecondShot("gaze-faint");
        yield return new WaitForSeconds(1.25f);SecondAssert(line.startColor.a>.7f,"Snake gaze returns to a readable crest without flicker");
        gaze.SetBlocked(true);yield return null;SecondAssert(line.startColor.r>line.startColor.b,"Blocked gaze retains distinct warm ink feedback");yield return SecondShot("gaze-blocked");
        gaze.SetVisible(false);SecondAssert(!line.enabled,"Gaze visibility still obeys puzzle stage");director.enabled=true;
    }
}}
