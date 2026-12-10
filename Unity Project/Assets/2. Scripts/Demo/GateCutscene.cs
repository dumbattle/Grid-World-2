using System;
using System.Collections.Generic;
using GridWorld;
using LPE;
using UnityEngine;

namespace Demo {
    /// <summary>
    /// Opens a gate, or records any other step of progress: shows a dialogue, raises a key, unloads
    /// features such as invisible blockers, and can walk an NPC aside, such as a warden stepping out
    /// of the way. Raising rather than advancing makes running it again harmless. Load conditions on
    /// the key keep the gate open when its area reloads.
    /// </summary>
    [Serializable]
    public class GateCutscene : ICutscene {
        [Tooltip("Optional. The feature ID of an NPC who turns to the player and speaks the dialogue, if there is one, and walks aside if steps are set.")]
        [SerializeField] string npcFeatureId = "";
        [Tooltip("Optional. Shown first.")]
        [SerializeField] DialogueSO dialogue;
        [Tooltip("Raised to the value below once the dialogue closes.")]
        [SerializeField] ProgressKeySO key;
        [Tooltip("The key's new value. A higher value is kept.")]
        [SerializeField] int n = 1;
        [Tooltip("Feature IDs to unload, such as the gate's blockers.")]
        [SerializeField] List<string> unloadFeatureIds = new List<string>();
        [Tooltip("The direction the NPC walks aside.")]
        [SerializeField] Direction4.Enum walkDirection = Direction4.Enum.left;
        [Tooltip("How many tiles the NPC walks aside. 0 means it stays put.")]
        [SerializeField] int walkSteps;

        public GateCutscene() { }

        public GateCutscene(ProgressKeySO key, int n = 1, DialogueSO dialogue = null, string npcFeatureId = "",
                            Direction4.Enum walkDirection = Direction4.Enum.left, int walkSteps = 0, params string[] unloadFeatureIds) {
            this.key = key;
            this.n = n;
            this.dialogue = dialogue;
            this.npcFeatureId = npcFeatureId ?? "";
            this.walkDirection = walkDirection;
            this.walkSteps = walkSteps;
            this.unloadFeatureIds = new List<string>(unloadFeatureIds);
        }

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            if (key == null) {
                throw new InvalidOperationException("A gate cutscene has no progress key.");
            }
            if (walkSteps < 0) {
                throw new InvalidOperationException($"A gate cutscene for '{key.keyId}' walks {walkSteps} steps. Use 0 or more.");
            }
            bool hasNpc = !string.IsNullOrEmpty(npcFeatureId);
            if (walkSteps > 0 && !hasNpc) {
                throw new InvalidOperationException($"A gate cutscene for '{key.keyId}' walks an NPC aside, but names no NPC.");
            }

            var npc = EntityID.INVALID;
            if (hasNpc) {
                npc = DemoSteps.FindNpc(ctx, npcFeatureId, $"The gate cutscene for '{key.keyId}'");
            }
            if (dialogue != null) {
                if (hasNpc) {
                    // Only while speaking: with no dialogue, the walk's request replaces the turn's on the same tick.
                    DemoSteps.FacePlayer(ctx, b, npc);
                    b.PlayDialogue(dialogue, npc);
                } else {
                    b.PlayDialogue(dialogue);
                }
            }
            b.RaiseProgress(key, n);
            foreach (var featureId in unloadFeatureIds) {
                b.RequestUnloadFeature(featureId);
            }
            if (walkSteps > 0) {
                b.Walk(npc, walkDirection, walkSteps);
            }
        }
    }
}
