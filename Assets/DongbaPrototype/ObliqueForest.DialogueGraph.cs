using UnityEngine;

namespace DongbaPrototype {public partial class ObliqueForest {
    ForestDialogueGraph forestDialogueGraph;
    ForestDialogueRunner forestDialogueRunner;
    ForestDialogueGraph.Node forestGraphLine;
    bool GraphRunning => forestDialogueRunner!=null&&forestDialogueRunner.Running;
    public string ActiveDialogueNode => GraphRunning?forestDialogueRunner.Current.id:"";
    public bool DialogueGraphActive => GraphRunning;
    public bool DialogueGraphPreviewReady => player!=null&&clock>.1f;
    void ResetDialogueGraph() {forestDialogueRunner?.Stop();forestGraphLine=null;}
    bool BeginForestDialogueGraph(ForestDialogueGraph.Entry entry) {
        if(forestDialogueGraph==null)forestDialogueGraph=Resources.Load<ForestDialogueGraph>("ForestCaptureGraph");
        if(forestDialogueGraph==null)return false;
        var errors=forestDialogueGraph.Validate();var start=forestDialogueGraph.StartFor(entry);
        if(errors.Count>0||start==null){Debug.LogWarning("Dialogue graph unavailable; original dialogue retained. "+string.Join(" / ",errors));return false;}
        ResetDialogueGraph();narrativeBeat=NarrativeBeat.None;
        forestDialogueRunner=new ForestDialogueRunner(forestDialogueGraph,()=>NarrativePreview,EnterForestDialogueNode);
        forestDialogueRunner.Start(start.id);return true;
    }
    // The first confrontation concerns this hunt, not earlier playthroughs in the album.
    int openingDeeds;
    static ForestDialogueGraph.Node HuntAccusation(ForestDialogueGraph.Node node,int deeds){
        if(node.id!="shu_accusation" || deeds==0)return node;
        var line=new ForestDialogueGraph.Node{id=node.id,speaker=node.speaker,kind=node.kind};
        if(deeds==96){
            line.zh="树倒了，兽也没了。连这头野猪，你们也不肯放过？";
            line.en="Trees felled, animals taken. Could you not spare even this boar?";
        }else if(deeds==32){
            line.zh="我听见树倒了。等我赶来，这头野猪也倒了。";
            line.en="I heard the trees fall. By the time I came, the boar had fallen too.";
        }else{
            line.zh="你们一路追猎，追到这里，连这头野猪也杀了。";
            line.en="You hunted all the way here. Now this boar lies dead too.";
        }
        return line;
    }
    void EnterForestDialogueNode(ForestDialogueGraph.Node node) {
        forestGraphLine=null;narrativeBeat=NarrativeBeat.None;narrativeBeatAge=0;
        if(node.kind==ForestDialogueGraph.Kind.Dialogue) {
            node=HuntAccusation(node,openingDeeds);
            forestGraphLine=node;
            // Manual control and input locking remain shared with the existing subtitles.
            BeginManualStoryDialogue(new[]{node.speaker+": "+node.en},()=>{
                forestGraphLine=null;forestDialogueRunner?.Continue();
            });
        }else if(node.kind==ForestDialogueGraph.Kind.Wait) {
            if(node.cue==ForestDialogueGraph.Cue.NoticeKnife)narrativeBeat=NarrativeBeat.MissingKnife;
            if(node.cue==ForestDialogueGraph.Cue.Hesitate)narrativeBeat=NarrativeBeat.Silence;
            if(node.cue==ForestDialogueGraph.Cue.Depart)narrativeBeat=NarrativeBeat.Depart;
        }else if(node.kind==ForestDialogueGraph.Kind.Event) {
            if(node.action==ForestDialogueGraph.Action.FatherSearchKnife)returnWait=0;
            if(node.action==ForestDialogueGraph.Action.ShuTakeFather)shuConfrontationFinished=true;
        }
    }
    bool UpdateForestDialogueGraph(float dt) {
        if(!GraphRunning)return false;
        forestDialogueRunner.Tick(dt);narrativeBeatAge=forestDialogueRunner.Elapsed;
        return true; // Do not advance the old state machine twice in the completion frame.
    }
    // Explicit development entry. It stages the original loss/river/capture sequence.
    public void PreviewDialogueGraphCapture(bool atConfrontation=false) {
        narrativePreviewEnabled=true;
        StageNarrativeCapture();
        if(!atConfrontation)return;
        journeyStage=JourneyStage.ReturnForKnife;storyOpeningState=StoryOpeningState.CaptureBeat;
        droppedKnife.gameObject.SetActive(true);EnsureStoryShu();
        storyFatherRoot.position=knifeDropPoint+Vector3.left*.6f;
        player.position=DeparturePoint;FollowPlayerCamera(100);
    }
}}
