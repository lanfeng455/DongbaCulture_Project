namespace DongbaPrototype { public partial class ObliqueForest {
    // Story permissions follow actual journey state, never the ecological balance.
    // Sandbox retains both interactions, including after a restart or mode change.
    public bool ForestCareAvailable => !StoryModeEnabled || journeyStage==JourneyStage.RestorationPlay || journeyStage==JourneyStage.RestorationComplete;
    public bool ForestDamageAvailable => !StoryModeEnabled || (journeyStage==JourneyStage.Hunting&&openingAxeTaken) || journeyStage==JourneyStage.Boar;
    bool ForestInteractionInputAvailable=>NeedsOpeningAxe||ForestCareAvailable||RestorationOfferingActive;
    bool ForestTargetAvailable(Being target) => target!=null && !target.editBusy && (ForestCareAvailable || (ForestDamageAvailable && target.health>0));
    string XRForestActionGuide => RestorationOfferingActive?(NeedsSoulBurial?N("Right trigger   Lay Father’s soul to rest","右扳机  安葬父亲的魂魄"):N("Right trigger   Lay down the axe","右扳机  放下斧头")):NeedsOpeningAxe?PickupPrompt(true): (ForestDamageAvailable?DongbaInterface.Choose("Left Trigger   Axe","左扳机  挥斧"):DongbaInterface.Choose("Axe put away","此阶段收起斧头"))
        +"\n"+(ForestCareAvailable?DongbaInterface.Choose("Right Trigger   Care / Feed / Replant","右扳机  培育／喂养／补种"):DongbaInterface.Choose("Care unlocks on your return","归来后解锁培育修复"));
}}
