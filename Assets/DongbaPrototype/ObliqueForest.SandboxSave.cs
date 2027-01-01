using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongbaPrototype {
public partial class ObliqueForest {
    const string SandboxSaveSlot = "sandbox";
    const int ForestSnapshotVersion = 1;
    const int MaxSavedBeings = 4096;
    float sandboxSaveAt = -1;
    bool sandboxSaveSession;
#if UNITY_WEBGL && !UNITY_EDITOR
    Vector3 webLastFeet;
    float webWalkSaveAt = -1, webNextWalkSave;
#endif
    static bool VerificationSession => DongbaLocalSave.IsVerificationRun;

    [Serializable]
    sealed class ForestSaveState {
        public int version, care, damage, playerHealth;
        public float ecology, green;
        public bool unlocked, firstComplete;
        public Vector3 playerFeet;
        public int facing;
        public List<BeingSaveState> beings;
    }

    [Serializable]
    sealed class BeingSaveState {
        public int identity, originalIndex, species, life, age, growth, halfHits, migration;
        public bool animal, tree, archived, cultivated, windBroken, resident, flipX;
        public string glyph;
        public Vector3 home, position, initialScale;
        public float phase, targetScale, artScale, birth, inkOpacity, careRemaining, protectionRemaining;
    }

    ForestSaveState CaptureForestState() {
        var state = new ForestSaveState {
            version = ForestSnapshotVersion, care = careCount, damage = damageCount, playerHealth = health,
            ecology = ecologyVisual, green = greenHeight, unlocked = natureUnlocked,
            firstComplete = natureFirstComplete, playerFeet = StoryModeEnabled ? ForestSpawn : Feet, facing = facing,
            beings = new List<BeingSaveState>()
        };
        AppendSavedBeings(state.beings, plants, false);
        AppendSavedBeings(state.beings, animals, false);
        AppendSavedBeings(state.beings, sleepingPlants, true);
        AppendSavedBeings(state.beings, forestCompanions, true);
        return state;
    }

    void AppendSavedBeings(List<BeingSaveState> rows, List<Being> source, bool archived) {
        foreach (var being in source) {
            int migration = !archived && being.migrationState == 2 ? 2 : 0;
            float artScale = Mathf.Abs(being.art.localScale.y) / Mathf.Max(.001f, Mathf.Abs(being.initialScale.y));
            rows.Add(new BeingSaveState {
                identity = NatureIdentity(being), originalIndex = (being.animal ? natureInitialAnimals : natureInitialPlants).IndexOf(being),
                animal = being.animal, tree = being.tree, archived = archived, species = being.speciesIndex, glyph = being.glyphKey,
                home = being.home, position = archived || being.migrationState == 1 || being.migrationState == 3 ? being.home : being.root.position,
                initialScale = being.initialScale, phase = being.phase, life = being.health, age = being.age,
                birth = being.birth, growth = being.growth, halfHits = being.fatherHalfHits, migration = migration,
                cultivated = being.cultivated, windBroken = being.windBroken, resident = being.editResident,
                targetScale = being.targetScale, artScale = artScale, inkOpacity = being.inkOpacity, flipX = being.renderer.flipX,
                careRemaining = Mathf.Max(0, being.careReady - clock),
                protectionRemaining = Mathf.Max(0, being.protectedUntil - clock)
            });
        }
    }

    public string CaptureForestSaveJson() => natureReady && natureMotions.Count == 0
        ? JsonUtility.ToJson(CaptureForestState()) : null;

    public bool RestoreForestSaveJson(string json) => RestoreForestSaveJson(json,false);
    bool RestoreForestSaveJson(string json,bool storyChapter) {
        if (!natureReady || string.IsNullOrWhiteSpace(json)) return false;
        ForestSaveState state;
        try { state = JsonUtility.FromJson<ForestSaveState>(json); }
        catch (ArgumentException) { return false; }
        if (!ValidForestSnapshot(state)) return false;
        if(storyChapter)RepairLegacyStorm(state);
        ApplyForestSnapshot(state);
        return true;
    }

    void RepairLegacyStorm(ForestSaveState state){
        // Older chapter previews and hearth saves marked every remaining tree as wind damage.
        // Never touch normal forests, deliberate cuts, archived plants or sandbox saves.
        int broken=0;
        foreach(var row in state.beings){
            if(!row.tree||row.archived)continue;
            if(row.life>0)return;
            if(row.windBroken)broken++;
        }
        if(broken<=StormBreakLimit+2)return;
        foreach(var row in state.beings){
            if(!row.tree||row.archived||!row.windBroken)continue;
            row.windBroken=false;row.life=3;
        }
    }

    static bool FiniteBetween(float value, float min, float max) => value >= min && value <= max;

    static bool UsableSavedPosition(Vector3 position) =>
        FiniteBetween(position.x, -ForestHalfWidth - 8, ForestHalfWidth + 8) &&
        FiniteBetween(position.z, -ForestHalfDepth - 8, ForestHalfDepth + 8) &&
        FiniteBetween(position.y, -4, 8);

    bool ValidForestSnapshot(ForestSaveState state) {
        if (state == null || state.version != ForestSnapshotVersion || state.beings == null ||
            state.beings.Count > MaxSavedBeings || state.care < 0 || state.care > 1000000 ||
            state.damage < 0 || state.damage > 1000000 || state.playerHealth < 0 || state.playerHealth > 5 ||
            (state.facing != 1 && state.facing != -1)) return false;
        if (!FiniteBetween(state.ecology, -1, 1) || !FiniteBetween(state.green, 0, 1)) return false;

        var ids = new HashSet<int>();
        var originals = new HashSet<Being>();
        foreach (var item in state.beings) {
            if (item == null || item.identity <= 0 || item.identity >= int.MaxValue / 2 || !ids.Add(item.identity) ||
                !UsableSavedPosition(item.home) || !UsableSavedPosition(item.position) ||
                !FiniteBetween(item.initialScale.x, .001f, 100) ||
                !FiniteBetween(item.initialScale.y, .001f, 100) ||
                !FiniteBetween(item.initialScale.z, .001f, 100) ||
                !FiniteBetween(item.phase, -100000, 100000) || !FiniteBetween(item.artScale, 0, 32) ||
                !FiniteBetween(item.targetScale, 0, 3) || !FiniteBetween(item.birth, 0, 2) ||
                !FiniteBetween(item.inkOpacity, 0, 1) || !FiniteBetween(item.careRemaining, 0, 120) ||
                !FiniteBetween(item.protectionRemaining, 0, 120) ||
                item.life < 0 || item.life > 3 || item.age < 0 || item.age > 2 || item.growth < 0 ||
                (item.migration != 0 && item.migration != 2) || item.originalIndex < -1) return false;
            if (item.animal) {
                if (item.tree || item.species < 0 || item.species >= 18 ||
                    !dictionarySprites.ContainsKey("animal_" + item.species.ToString("00"))) return false;
            } else if (string.IsNullOrEmpty(item.glyph) || !dictionarySprites.ContainsKey(item.glyph) ||
                       (item.tree && !treeGlyphSets.ContainsKey(item.glyph))) return false;

            if (item.originalIndex < 0) continue;
            var list = item.animal ? natureInitialAnimals : natureInitialPlants;
            if (item.originalIndex >= list.Count) return false;
            var initial = list[item.originalIndex];
            if (!originals.Add(initial) || initial.tree != item.tree ||
                (item.animal ? initial.speciesIndex != item.species : initial.glyphKey != item.glyph)) return false;
        }
        return originals.Count == natureInitialPlants.Count + natureInitialAnimals.Count;
    }

    void ApplyForestSnapshot(ForestSaveState state) {
        ResetNatureEditing();
        plants.Clear();
        animals.Clear();
        natureIdentities.Clear();
        natureNextIdentity = 0;
        Array.Clear(populationCapacity, 0, populationCapacity.Length);
        animalMoments.Clear();
        circleAnimals.Clear();
        foreach (var item in state.beings) {
            Being being;
            if (item.originalIndex >= 0) {
                being = (item.animal ? natureInitialAnimals : natureInitialPlants)[item.originalIndex];
            } else if (item.animal) {
                AddDictionaryAnimal(item.home, item.species);
                being = animals[animals.Count - 1];
                animals.RemoveAt(animals.Count - 1);
            } else {
                float height = item.initialScale.y * dictionarySprites[item.glyph].bounds.size.y;
                being = AddDictionaryPlant(item.home, item.tree, item.identity % 4096, item.glyph, height);
                plants.RemoveAt(plants.Count - 1);
            }

            if (being.tree && !stormBindings.ContainsKey(being)) {
                var binding = new StormBinding();
                for (int i = 0; i < binding.blocks.Length; i++) binding.blocks[i] = new MaterialPropertyBlock();
                stormBindings.Add(being, binding);
            }
            natureIdentities[being] = item.identity;
            natureNextIdentity = Mathf.Max(natureNextIdentity, item.identity);
            ApplySavedBeing(being, item);
            if (item.archived) {
                (item.animal ? forestCompanions : sleepingPlants).Add(being);
            } else if (item.animal) {
                animals.Add(being);
                populationCapacity[being.populationRegion]++;
            } else {
                plants.Add(being);
            }
        }

        careCount = state.care;
        damageCount = state.damage;
        health = state.playerHealth;
        ecologyVisual = state.ecology;
        greenHeight = state.green;
        greenVelocity = 0;
        natureUnlocked = state.unlocked;
        natureFirstComplete = state.firstComplete;
        Vector3 savedFeet = state.playerFeet;
        savedFeet.y = 0;
        if (!StoryModeEnabled && UsableSavedPosition(savedFeet) && Free(savedFeet)) {
            player.position = savedFeet;
            lastDryPosition = Feet;
            facing = state.facing;
            heading = facing * Vector3.right;
            FollowPlayerCamera(100);
        }
        UpdateFlourish(0);
    }

    void ApplySavedBeing(Being being, BeingSaveState item) {
        being.home = item.home;
        being.root.position = item.position;
        being.root.localScale = Vector3.one;
        being.initialScale = item.initialScale;
        being.phase = item.phase;
        being.health = item.life;
        being.age = item.age;
        being.birth = item.birth;
        being.growth = item.growth;
        being.fatherHalfHits = item.halfHits;
        being.cultivated = item.cultivated;
        being.windBroken = item.windBroken;
        being.fall = !item.animal && item.life <= 0 ? 1 : 0;
        being.editResident = item.resident;
        being.editBusy = false;
        being.targetScale = item.targetScale;
        being.inkOpacity = item.inkOpacity;
        being.careReady = clock + item.careRemaining;
        being.protectedUntil = clock + item.protectionRemaining;
        being.migrationState = item.migration;
        being.migrationTimer = 0;
        being.opacity = item.migration == 2 ? 0 : 1;
        being.populationRegion = PopulationRegion(being.home.x);
        being.angry = being.fleeing = false;
        being.route?.Clear();
        being.navRefresh = 0;
        being.art.localPosition = Vector3.zero;
        being.art.rotation = billboard;
        being.art.localScale = being.initialScale * item.artScale;
        being.renderer.color = Color.white;
        being.renderer.flipX = item.flipX;
        if (being.tree) {
            being.fall = item.life == 0 ? 1 : 0;
            being.renderer.sprite = item.life == 0 ? being.stumpGlyph : treeGlyphSets[being.glyphKey].trunk;
            if (item.life == 0) being.art.localScale = Vector3.one * being.stumpScale;
            for (int layer = 0; layer < being.leafImages.Length; layer++) {
                being.leafImages[layer].enabled = item.life > 0;
                being.leafAttached[layer] = item.life > 0;
                being.leafAmounts[layer] = item.life > 0 ? 1 : 0;
                being.greenLeafImages[layer].enabled = false;
            }
        }
        being.root.gameObject.SetActive(!item.archived && item.migration != 2 && (!item.animal || item.life > 0));
    }

    void BeginSandboxSaveSession() {
        if (VerificationSession || StoryModeEnabled) return;
        sandboxSaveSession = true;
        var state = DongbaLocalSave.Load<ForestSaveState>(SandboxSaveSlot);
        if (ValidForestSnapshot(state)) {
            ApplyForestSnapshot(state);
            QueueSandboxSave();
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        // Establish the baseline after restoring the old layout and player position.
        webLastFeet = Feet;
        webWalkSaveAt = -1;
        webNextWalkSave = 0;
#endif
    }

    public void QueueSandboxSave() {
        if (sandboxSaveSession && !StoryModeEnabled) sandboxSaveAt = Time.unscaledTime + .65f;
    }

    void TickSandboxSave() {
#if UNITY_WEBGL && !UNITY_EDITOR
        // Keep movement separate so walking cannot postpone an interaction save.
        if (sandboxSaveSession && !StoryModeEnabled && jumpAge < 0) {
            if ((Feet - webLastFeet).sqrMagnitude > .0001f) {
                webLastFeet = Feet;
                webWalkSaveAt = Mathf.Max(Time.unscaledTime + .75f, webNextWalkSave);
            }
            if (webWalkSaveAt >= 0 && Time.unscaledTime >= webWalkSaveAt) SaveSandboxNow();
        }
#endif
        if (sandboxSaveAt >= 0 && Time.unscaledTime >= sandboxSaveAt) SaveSandboxNow();
    }

    public void SaveSandboxNow() {
        if (!sandboxSaveSession || StoryModeEnabled || natureMotions.Count != 0) return;
#if UNITY_WEBGL && !UNITY_EDITOR
        if (sandboxSaveAt < 0 && webWalkSaveAt < 0) return;
        var snapshot = CaptureForestState();
        if (jumpAge >= 0) snapshot.playerFeet = lastDryPosition;
        bool saved = DongbaLocalSave.Save(SandboxSaveSlot, snapshot);
        webLastFeet = snapshot.playerFeet;
        webWalkSaveAt = -1;
        webNextWalkSave = Time.unscaledTime + (saved ? 3f : 8f);
        sandboxSaveAt = saved ? -1 : webNextWalkSave;
#else
        if (sandboxSaveAt < 0) return;
        sandboxSaveAt = DongbaLocalSave.Save(SandboxSaveSlot, CaptureForestState()) ? -1 : Time.unscaledTime + 8;
#endif
    }

    public static void ClearSandboxSave() {
        if (!VerificationSession) DongbaLocalSave.Delete(SandboxSaveSlot);
    }

    public void ForgetSandboxSession() {
        sandboxSaveSession = false;
        sandboxSaveAt = -1;
        ClearSandboxSave();
    }

    void OnApplicationPause(bool paused) {
        if (paused) SaveSandboxNow();
    }

    void OnApplicationQuit() => SaveSandboxNow();
}
}
