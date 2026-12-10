using UnityEngine;

namespace DongbaPrototype {
public partial class ObliqueForest {
    [Header("Forest BGM / adaptive mood mix")]
    [Range(0,1)] public float ForestBgmVolume=.28f;

    internal float MusicDucking => isActiveAndEnabled ? audioDuck : 1f;
    MusicScene lastEcologyMusic;

    // Two thresholds keep a newly tended or damaged tree from repeatedly
    // restarting the score while the ink colour settles near a boundary.
    internal MusicScene ForestMusic(){
        if(StoryModeEnabled){
            if(HomewardReelActive){
                if(homewardPhase>=HomewardPhase.BankLooking)return MusicScene.Silence;
                return HomewardBankActive||homewardLossSpoken?MusicScene.Loss:MusicScene.Return;
            }
            switch(journeyStage){
                case JourneyStage.BoarPass:
                case JourneyStage.Invitation:
                case JourneyStage.Boar:return MusicScene.Hunt;
                case JourneyStage.ReturnForKnife:
                case JourneyStage.Captured:return MusicScene.Shu;
                case JourneyStage.WaitingAtHearth:
                case JourneyStage.Realization:return MusicScene.Loss;
                case JourneyStage.EastJourney:
                case JourneyStage.ScrollTransition:
                case JourneyStage.ScrollWalk:return MusicScene.Scroll;
                case JourneyStage.RestorationArrival:
                case JourneyStage.RestorationOffering:return MusicScene.Loss;
                case JourneyStage.RestorationComplete:return MusicScene.Finale;
            }
        }
        lastEcologyMusic=EcologyMusic(ecologyVisual,lastEcologyMusic);
        return lastEcologyMusic;
    }

    internal static MusicScene EcologyMusic(float value,MusicScene previous){
        if(value>=.30f || previous==MusicScene.Bloom&&value>.14f)return MusicScene.Bloom;
        if(value<=-.30f || previous==MusicScene.Decline&&value<-.14f)return MusicScene.Decline;
        return MusicScene.Woods;
    }
}
}
