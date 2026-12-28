using System;
using UnityEngine;
namespace DongbaPrototype {public partial class ObliqueForest {
    void VerifyForestSegmentSkip(Action<bool,string> check){
        SetStoryModeEnabled(true);RestartRun();var home=Feet;int score=Balance;
        SkipCurrentSegment();check(journeyStage==JourneyStage.Hunting&&!CanSkipSegment&&Feet==home&&Balance==score,"Opening skip returns hunting control at home without ecology changes");
        BeginBoarPass();SkipCurrentSegment();check(journeyStage==JourneyStage.Boar&&storyBoar.health==6&&storyBoar.root.position==BoarClearing&&Feet==home,"Boar scene skip leaves a living hunt target and player on the west bank");
        journeyStage=JourneyStage.Leaving;BeginManualStoryDialogue(HomewardLines);SkipCurrentSegment();check(journeyStage==JourneyStage.Leaving&&Feet==home,"Homeward dialogue skip does not walk or teleport the player home");
        StageNarrativeCapture();int captured=0;Action count=()=>captured++;FatherCaptured+=count;UpdateStoryJourney(.016f);
        SkipCurrentSegment();FatherCaptured-=count;
        check(journeyStage==JourneyStage.EastJourney&&Feet==ForestSpawn&&!CanSkipSegment&&captured==1&&!storyFatherRoot.gameObject.activeSelf,"Capture and hearth skip runs capture once and returns control at hearth, not reel");
        check(!GraphRunning&&!ManualStoryDialogueActive&&nightAmount==0&&storyCurtain==0,"Skipped scene clears dialogue, graph and blackout locks");
        BeginRestorationEnding();score=Balance;SkipCurrentSegment();check(journeyStage==JourneyStage.RestorationOffering&&Balance==score&&!CanSkipSegment&&!ForestCareAvailable,"Restoration dialogue skip waits for the player's axe offering without awarding restoration");
        SetStoryModeEnabled(false);RestartRun();home=Feet;SkipCurrentSegment();check(!CanSkipSegment&&Feet==home&&!StoryModeEnabled,"Sandbox cannot invoke story skip");
        SetStoryModeEnabled(true);RestartRun();
    }
}}
