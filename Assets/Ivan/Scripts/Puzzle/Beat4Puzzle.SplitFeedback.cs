using UnityEngine;
using DG.Tweening;
using DongbaPrototype;

namespace Ivan.Puzzle {
    public partial class Beat4Puzzle {
        AudioSource nutSplitSound;
        ObliqueForest nutSplitSettings;
        public int NutSplitFeedbackCount { get; private set; }
        public bool NutSplitSoundReady=>nutSplitSound!=null&&nutSplitSound.clip!=null;
        void PrepareNutSplitFeedback(){
            // Warm, dry wooden shell contact; preload before the first split so
            // Addressables/IO cannot delay the audible edge of the action.
            nutSplitSound=gameObject.AddComponent<AudioSource>();
            nutSplitSound.playOnAwake=false;nutSplitSound.spatialBlend=0;
            nutSplitSound.dopplerLevel=0;nutSplitSound.reverbZoneMix=0;
            nutSplitSound.clip=Resources.Load<AudioClip>("Audio/ForestSfx/wood_1");
            nutSplitSettings=FindFirstObjectByType<ObliqueForest>(FindObjectsInactive.Include);
        }
        void AnimateSplitHalf(GameObject half){
            // Only a brief, proportional rebound of the real halves. Keep the
            // original glyph, push colour, mass and final size; never shake MR eyes.
            var scale=half.transform.localScale;
            PunchLocal(half.transform,scale*.1f,.22f,3,.35f,PunchChannel.Scale);
        }
        void PlayNutSplitFeedback(){
            NutSplitFeedbackCount++;
            if(nutSplitSound==null||nutSplitSound.clip==null)return;
            if(nutSplitSettings!=null&&!nutSplitSettings.ForestSoundEnabled)return;
            float volume=nutSplitSettings!=null?nutSplitSettings.ForestEffectsVolume*nutSplitSettings.ForestImpactVolume:.6f;
            nutSplitSound.volume=volume*.7f;nutSplitSound.pitch=.96f;
            nutSplitSound.Play();
            // No timeScale, camera movement, extra particles or extra split event.
        }
    }
}
