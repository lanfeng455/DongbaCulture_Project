// Forest dialogue for the game's adaptation. These are not quotations from a scripture.
// Keep navigation and button instructions in the HUD, not in the characters' voices.
namespace DongbaPrototype {public partial class ObliqueForest {
    static readonly string[] FatherIntroLines={
        "Father: The hearth is running low on wood. Barely any meat left, either.",
        "Gaolequ: Into the woods, then?",
        "Father: Bring your axe. We'll cut what we need and see what crosses our path.",
        "Gaolequ: Let's go while the mist is still thin. We'll be back before dark."
    };
    static readonly string[] HuntInvitationLines={
        "Gaolequ: Father—did you see that? That boar was huge.",
        "Father: It crossed east, over the river.",
        "Father: Come on. Don't lose its tracks."
    };
    const string BoarAidLine="Father: Stay back—I'll draw it!";
    static readonly string[] HomewardLines={
        "Gaolequ: We got it... Look at the size of it.",
        "Father: Enough to last us days. That's enough for today. Let's head home."
    };
    static readonly string[] MissingKnifeLines={
        "Father: My knife. I left it on the far bank.",
        "Gaolequ: I'll go with you.",
        "Father: Stay by the fire. I'll fetch it and come right back."
    };
    static readonly string[] MissingKnifeWithoutPauseLines={"Father: Hold on...",MissingKnifeLines[0],MissingKnifeLines[1],MissingKnifeLines[2]};
    static readonly string[] ShuQuestionLines={"Shu: Is this your knife?"};
    static readonly string[] ShuAccusationLines={"Shu: Then the boar in my woods was your doing."};
    const string WaitingNarration="Three days. Three nights.";
    static readonly string[] RealizationLines={
        "Gaolequ: He said he'd come right back...",
        "Gaolequ: The fire's gone cold. I have to find him."
    };
    static readonly string[] RestorationArrivalLines={
        "His father never made it back. Only Gaolequ returned to the woods.",
        "Gaolequ: I used to think the forest would always have more to give.",
        "Gaolequ: If I still hold this axe, I will only take again. I should lay it down by the hearth.",
        "Gaolequ: First... I'll bring the trees back."
    };
    // Game adaptation: an intimate farewell, not a quotation or an instruction list.
    static readonly string[] RestorationReflections={
        "Gaolequ: Father... the woods are green again. I wish you were here to see them.",
        "Gaolequ: Back then, we only counted what we carried home. We never looked at what we left behind.",
        "Gaolequ: Now I know—home was never just the patch of earth by our hearth.",
        "Gaolequ: Trees need years to stand tall. Birds and beasts need a place to stay.",
        "Gaolequ: Come back tomorrow. I'll be here."
    };
    string[] RestorationClosingLines(){
        var lines=new string[RestorationReflections.Length+1];lines[0]=RestorationClosingLine();
        System.Array.Copy(RestorationReflections,0,lines,1,RestorationReflections.Length);return lines;
    }
    string RestorationClosingLine(){
        return RestorationAnimalInShot()?"Gaolequ: You're back.":"Gaolequ: I'll come back tomorrow.";
    }
    bool RestorationAnimalInShot(){
        // Let the line address what is actually in the shot. Wildlife returns gradually;
        // completing restoration must not claim that an animal has arrived off camera.
        foreach(var animal in animals){
            if(animal.health<=0||!animal.root.gameObject.activeInHierarchy||animal.migrationState==2||UnityEngine.Vector3.Distance(Feet,animal.root.position)>12)continue;
            var point=cam.WorldToViewportPoint(animal.renderer.bounds.center);
            if(point.z>0&&point.x>.05f&&point.x<.95f&&point.y>.05f&&point.y<.95f)return true;
        }
        return false;
    }
}}
