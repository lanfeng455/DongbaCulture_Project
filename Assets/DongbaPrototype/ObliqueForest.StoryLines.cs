// Forest dialogue for the game's adaptation. These are not quotations from a scripture.
// Keep navigation and button instructions in the HUD, not in the characters' voices.
namespace DongbaPrototype {public partial class ObliqueForest {
    static readonly string[] FatherIntroLines={
        "Father: The hearth is running low on wood. Barely any meat left, either.",
        "Gaolequ: Into the woods, then?",
        "Father: Bring your axe. We'll cut what we need and see what crosses our path.",
        "Gaolequ: Then let's hurry. Home before dark, remember?"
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
        "Gaolequ: ...Dad?",
        "Gaolequ: The fire's cold. He said he'd be right back with the knife... I'll go find him."
    };
    static readonly string[] RestorationArrivalLines={
        "Gaolequ carried his father's soul back to the hearth.",
        "Gaolequ: Dad, we're home.",
        "Gaolequ: Your usual spot. It's warmer by the fire."
    };
    // Game adaptation: an intimate farewell, not a quotation or an instruction list.
    static readonly string[] RestorationReflections={
        "Gaolequ: Dad, it's green again where we cut those trees.",
        "Father: Going back into the hills tomorrow?",
        "Gaolequ: Yes. I'm worried two of the saplings won't take root.",
        "Gaolequ: I'll check on them and come right back.",
        "Father: Take your time... Just be home before dark."
    };
    string[] RestorationClosingLines(){
        var lines=new string[RestorationReflections.Length+1];lines[0]=RestorationClosingLine();
        System.Array.Copy(RestorationReflections,0,lines,1,RestorationReflections.Length);return lines;
    }
    string RestorationClosingLine(){
        return RestorationAnimalInShot()?"Gaolequ: You're back.":"Gaolequ: I'll come back tomorrow.";
    }
    // 归家修复阶段：放下斧头后的独白，以及首次补种/喂养/闪电后的评价
    static readonly string[] RestorationAxeMonologueLines={
        "Gaolequ: The wind... it won't stop.",
        "Gaolequ: The sky's gone dark, and the whole forest feels wrong.",
        "Gaolequ: I cut those trees. I took those beasts. This is my doing.",
        "Gaolequ: Father said to plant where we cut... Then that's where I'll start."
    };
    static readonly string[] RestorationFirstTreeLines={
        "Gaolequ: There... One tree back in the ground.",
        "Gaolequ: Grow. I'll bring the rest of the forest back, one by one."
    };
    static readonly string[] RestorationFirstFeedLines={
        "Gaolequ: Here... Eat up. There's still a place for you here."
    };
    static readonly string[] RestorationFirstLightningLines={
        "Gaolequ: That lightning... The storm's getting worse.",
        "Gaolequ: I can't let it go on like this. I'd better hurry."
    };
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
