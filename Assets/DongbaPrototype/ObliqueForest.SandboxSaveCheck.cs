using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace DongbaPrototype {
public partial class ObliqueForest {
    IEnumerator CheckSandboxSave() {
        yield return null;
        StartForestMode(false);
        string report = Path.GetFullPath("Verification/sandbox-save/checks.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(report));
        using var result = new StreamWriter(report);
        int failures = 0;
        void Check(bool value, string label) {
            result.WriteLine((value ? "PASS " : "FAIL ") + label);
            result.Flush();
            if (!value) failures++;
        }

        int plantCount = plants.Count, animalCount = animals.Count;
        var tree = plants.Find(b => b.tree);
        tree.cultivated = true;
        tree.growth = 1;
        var treeHome = tree.home + Vector3.forward * .09f;
        NatureSetHome(tree, treeHome);
        tree.root.position = treeHome;
        int treeIdentity = NatureIdentity(tree);
        NatureArchive(tree);
        var originalAnimal = animals[0];
        NatureArchive(originalAnimal);
        var childHome = originalAnimal.home + Vector3.right * .2f;
        AddDictionaryAnimal(childHome, originalAnimal.speciesIndex);
        var child = animals[animals.Count - 1];
        child.age = 1;
        child.birth = .65f;
        child.art.localScale = child.initialScale * child.birth;
        child.protectedUntil = clock + 6;
        int childIdentity = NatureIdentity(child);
        careCount = 20;
        damageCount = 3;
        natureUnlocked = true;
        natureFirstComplete = true;
        string save = CaptureForestSaveJson();
        StartForestMode(false);
        Check(RestartedDefaults(plantCount, animalCount), "reset restores default layout and ecology");
        Check(!RestoreForestSaveJson("{malformed"), "broken JSON rejected without changing world");
        Check(RestartedDefaults(plantCount, animalCount), "invalid snapshot leaves live state untouched");
        Check(RestoreForestSaveJson(save), "captured snapshot applies successfully");
        Check(careCount == 20 && damageCount == 3 && natureUnlocked && natureFirstComplete, "ecology and invitation unlock restored");
        Check(sleepingPlants.Count == 1 && sleepingPlants[0] == tree && !tree.root.gameObject.activeSelf &&
              tree.home == treeHome && tree.cultivated && tree.growth == 1 && NatureIdentity(tree) == treeIdentity,
              "sleeping moved tree retains identity, position and cultivation credit");
        Check(forestCompanions.Count == 1 && forestCompanions[0] == originalAnimal && !originalAnimal.root.gameObject.activeSelf,
              "returned companion remains archived and absent from active ecology");
        var restoredChild = animals.Find(b => NatureIdentity(b) == childIdentity);
        Check(restoredChild != null && restoredChild.age == 1 && restoredChild.home == childHome &&
              Mathf.Approximately(restoredChild.birth, .65f) && restoredChild.protectedUntil > clock,
              "offspring identity, stage, placement and protection restored");
        Check(animals.Count == animalCount && plants.Count == plantCount - 1, "active and archived objects are not duplicated");
        Check(RestoreForestSaveJson(save) && animals.Count == animalCount && plants.Count == plantCount - 1,
              "reapplying the same snapshot produces no duplicates");
        DongbaLocalSaveCheck.Verify(Check);
        result.WriteLine(failures == 0 ? "RESULT PASS" : "RESULT FAIL");
        result.Flush();
        Application.Quit(failures == 0 ? 0 : 1);
    }

    bool RestartedDefaults(int plantCount, int animalCount) =>
        plants.Count == plantCount && animals.Count == animalCount && careCount == 0 && damageCount == 0 &&
        !natureUnlocked && sleepingPlants.Count == 0 && forestCompanions.Count == 0;
}
}
