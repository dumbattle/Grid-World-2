using System;
using GridWorld;
using UnityEngine;

namespace Game {
    /// <summary>
    /// Shows a dialogue, advances a progress key, and optionally unloads a feature, such as a
    /// single-use trigger removing itself. Used by the elder and the single-use trigger.
    /// </summary>
    [Serializable]
    public class TestProgressCutscene : ICutscene {
        [Tooltip("Optional. Shown first.")]
        [SerializeField] DialogueSO dialogue;
        [Tooltip("Advanced by 1 once the dialogue closes.")]
        [SerializeField] ProgressKeySO key;
        [Tooltip("Optional. The feature ID of a feature to unload afterwards.")]
        [SerializeField] string unloadFeatureId = "";

        public TestProgressCutscene() { }

        public TestProgressCutscene(DialogueSO dialogue, ProgressKeySO key, string unloadFeatureId = "") {
            this.dialogue = dialogue;
            this.key = key;
            this.unloadFeatureId = unloadFeatureId;
        }

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            if (dialogue != null) {
                b.PlayDialogue(dialogue);
            }
            b.AdvanceProgress(key);
            if (!string.IsNullOrEmpty(unloadFeatureId)) {
                b.RequestUnloadFeature(unloadFeatureId);
            }
        }
    }
}
