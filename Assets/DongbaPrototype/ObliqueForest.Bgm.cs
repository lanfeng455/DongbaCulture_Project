using UnityEngine;

namespace DongbaPrototype {
public partial class ObliqueForest {
    [Header("Forest BGM / adaptive mood mix")]
    [Range(0,1)] public float ForestBgmVolume=.28f;
    AudioSource forestBgmMain,forestBgmFlourish,forestBgmDecline;
    bool forestBgmReady,forestBgmPlaying;
    float forestBgmPresence;

    void SetupForestBgm(){
        if(forestBgmReady)return;
        forestBgmMain=NewBgmSource("Forest BGM / main","Audio/ForestBgm/forest_bgm_main");
        forestBgmFlourish=NewBgmSource("Forest BGM / flourish","Audio/ForestBgm/forest_bgm_flourish");
        forestBgmDecline=NewBgmSource("Forest BGM / decline","Audio/ForestBgm/forest_bgm_decline");
        forestBgmReady=true;
        DongbaStoryBgm.Ensure(this);
    }

    public bool StoryBgmDialogueDucking=>ManualStoryDialogueActive||fatherIntroActive||storyCurtain>.2f;

    public string ResolveStoryBgmTrack(out float gain){
        gain=.82f;
        if(!StoryModeEnabled)return "";
        if(HomewardReelActive){
            if(!HomewardPaperVisible)return "";
            gain=HomewardBankActive?.58f:.82f;
            return "shu_ending";
        }
        if(InScrollWorld||eastPaperProgress>.35f){
            gain=.84f;
            return "shu_verse";
        }
        switch(journeyStage){
            case JourneyStage.ReturnForKnife:
            case JourneyStage.Captured:
            case JourneyStage.WaitingAtHearth:
            case JourneyStage.Realization:
                gain=.80f;
                return "shu_prelude";
            case JourneyStage.EastJourney:
            case JourneyStage.ScrollTransition:
            case JourneyStage.ScrollWalk:
                gain=.84f;
                return "shu_verse";
            default:
                return "";
        }
    }

    AudioSource NewBgmSource(string label,string resourcePath){
        var source=NewForestSource(label);
        source.loop=true;
        source.priority=200;
        source.clip=Resources.Load<AudioClip>(resourcePath);
        return source;
    }

    bool ForestBgmHasClips=>forestBgmMain!=null&&forestBgmMain.clip!=null;

    void StartForestBgmSynced(){
        if(!ForestBgmHasClips)return;
        double start=AudioSettings.dspTime+.05;
        if(forestBgmMain.clip!=null){forestBgmMain.Stop();forestBgmMain.timeSamples=0;forestBgmMain.PlayScheduled(start);}
        if(forestBgmFlourish!=null&&forestBgmFlourish.clip!=null){forestBgmFlourish.Stop();forestBgmFlourish.timeSamples=0;forestBgmFlourish.PlayScheduled(start);}
        if(forestBgmDecline!=null&&forestBgmDecline.clip!=null){forestBgmDecline.Stop();forestBgmDecline.timeSamples=0;forestBgmDecline.PlayScheduled(start);}
        forestBgmPlaying=true;
    }

    void EvaluateForestBgmMood(out float presence,out float mainWeight,out float flourishWeight,out float declineWeight){
        presence=0;mainWeight=0;flourishWeight=0;declineWeight=0;
        if(!ForestSoundEnabled||ForestBgmVolume<=0||!ForestBgmHasClips)return;

        // Middle puzzle scenes & scroll transitions rely purely on SFX and scene ambience.
        bool inPuzzle=reelPortalHost!=null&&reelPortalHost.InLevel;
        if(inPuzzle||InScrollWorld||eastPaperProgress>.35f)return;

        if(!StoryModeEnabled){
            // Sandbox mode: always active, dynamically tracks ecologyVisual (-1..+1).
            presence=1;
            ApplyEcologyBgmWeights(ecologyVisual,out mainWeight,out flourishWeight,out declineWeight);
            return;
        }

        // Story mode: active only in Opening and Ending forest segments.
        if(HomewardReelActive){
            if(!HomewardForestVisible)return;
            // Gentle somber presence on the riverbank; quietest during the father-loss silence.
            presence=HomewardBankActive?.38f:.55f;
            declineWeight=1;
            return;
        }

        switch(journeyStage){
            case JourneyStage.Off:
            case JourneyStage.Hunting:
            case JourneyStage.BoarPass:
            case JourneyStage.Invitation:
            case JourneyStage.Boar:
            case JourneyStage.Leaving:
                presence=1;
                ApplyEcologyBgmWeights(ecologyVisual,out mainWeight,out flourishWeight,out declineWeight);
                break;
            case JourneyStage.RestorationArrival:
            case JourneyStage.RestorationOffering:
                presence=.78f;
                ApplyEcologyBgmWeights(Mathf.Min(ecologyVisual,-.55f),out mainWeight,out flourishWeight,out declineWeight);
                break;
            case JourneyStage.RestorationPlay:
                presence=1;
                ApplyEcologyBgmWeights(ecologyVisual,out mainWeight,out flourishWeight,out declineWeight);
                break;
            case JourneyStage.RestorationComplete:
                presence=1;
                ApplyEcologyBgmWeights(Mathf.Max(ecologyVisual,.85f),out mainWeight,out flourishWeight,out declineWeight);
                break;
            default:
                // ReturnForKnife, Captured, WaitingAtHearth, Realization, EastJourney,
                // ScrollTransition, ScrollWalk: silent so narrative SFX & puzzles lead.
                presence=0;
                break;
        }
    }

    static void ApplyEcologyBgmWeights(float visual,out float mainWeight,out float flourishWeight,out float declineWeight){
        float v=Mathf.Clamp(visual,-1,1);
        if(v>=0){
            float f=Mathf.SmoothStep(0,1,v);
            flourishWeight=f;
            mainWeight=1-f*.65f;
            declineWeight=0;
        }else{
            float d=Mathf.SmoothStep(0,1,-v);
            declineWeight=d;
            mainWeight=1-d*.90f;
            flourishWeight=0;
        }
    }

    void UpdateForestBgm(float dt){
        if(!forestBgmReady||!ForestBgmHasClips)return;
        EvaluateForestBgmMood(out float targetPresence,out float mainW,out float flourishW,out float declineW);

        float fadeRate=targetPresence>forestBgmPresence?.75f:1.6f;
        forestBgmPresence=Mathf.Lerp(forestBgmPresence,targetPresence,1-Mathf.Exp(-dt*fadeRate));

        if(forestBgmPresence<.003f&&targetPresence<=0){
            if(forestBgmPlaying)StopForestBgm();
            return;
        }

        if(!forestBgmPlaying)StartForestBgmSynced();

        // Keep emotional variant stems phase-locked to the main stem.
        if(forestBgmMain.isPlaying){
            int anchor=forestBgmMain.timeSamples;
            SyncBgmStem(forestBgmFlourish,anchor);
            SyncBgmStem(forestBgmDecline,anchor);
        }

        float master=ForestBgmVolume*forestBgmPresence*audioDuck;
        float smooth=1-Mathf.Exp(-dt*2.4f);
        forestBgmMain.volume=Mathf.Lerp(forestBgmMain.volume,master*mainW,smooth);
        if(forestBgmFlourish!=null)forestBgmFlourish.volume=Mathf.Lerp(forestBgmFlourish.volume,master*flourishW,smooth);
        if(forestBgmDecline!=null)forestBgmDecline.volume=Mathf.Lerp(forestBgmDecline.volume,master*declineW,smooth);
    }

    static void SyncBgmStem(AudioSource stem,int anchorSamples){
        if(stem==null||stem.clip==null||!stem.isPlaying)return;
        int len=stem.clip.samples;
        if(len<=0)return;
        int target=anchorSamples%len;
        int diff=Mathf.Abs(stem.timeSamples-target);
        if(diff>1500&&len-diff>1500)stem.timeSamples=target;
    }

    public void StopForestBgmFromStory(){if(forestBgmPlaying)StopForestBgm();}

    void StopForestBgm(){
        if(!forestBgmReady)return;
        if(forestBgmMain!=null){forestBgmMain.Stop();forestBgmMain.volume=0;}
        if(forestBgmFlourish!=null){forestBgmFlourish.Stop();forestBgmFlourish.volume=0;}
        if(forestBgmDecline!=null){forestBgmDecline.Stop();forestBgmDecline.volume=0;}
        forestBgmPlaying=false;
        forestBgmPresence=0;
    }
}
}
