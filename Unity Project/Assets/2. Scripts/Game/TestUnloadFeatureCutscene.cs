using System;
using GridWorld;
using UnityEngine;

namespace Game {
    /// <summary>Asks for a feature to be unloaded by its feature ID, such as the dance trigger, so its tiles stop working.</summary>
    [Serializable]
    public class TestUnloadFeatureCutscene : ICutscene {
        [Tooltip("The feature ID of the feature to unload.")]
        [SerializeField] string featureId = "";

        public TestUnloadFeatureCutscene() { }

        public TestUnloadFeatureCutscene(string featureId) {
            this.featureId = featureId;
        }

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            b.RequestUnloadFeature(featureId);
        }
    }
}
