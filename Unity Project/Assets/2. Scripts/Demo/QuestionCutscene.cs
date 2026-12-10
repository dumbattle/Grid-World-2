using System;
using System.Collections.Generic;
using GridWorld;
using LPE;
using UnityEngine;

namespace Demo {
    /// <summary>
    /// Asks a dialogue with choices, then runs the cutscene for the picked choice. The choice's
    /// cutscene is built once the question closes, so it can act only on entities this cutscene
    /// already locked: the player, and the NPC if one is named. It can still change progress, show
    /// dialogue, and unload features.
    /// </summary>
    [Serializable]
    public class QuestionCutscene : ICutscene {
        [Tooltip("Optional. The feature ID of the NPC who asks. It turns to the player, speaks the question, and stays locked, so a choice can move it.")]
        [SerializeField] string npcFeatureId = "";
        [Tooltip("The dialogue that asks. Give it a choice for each cutscene below.")]
        [SerializeField] DialogueSO question;
        [Tooltip("One per choice, in order. Leave one empty for a choice that does nothing.")]
        [SerializeReference, CutscenePicker] List<ICutscene> choices = new List<ICutscene>();

        public QuestionCutscene() { }

        public QuestionCutscene(DialogueSO question, string npcFeatureId, params ICutscene[] choices) {
            this.question = question;
            this.npcFeatureId = npcFeatureId ?? "";
            this.choices = new List<ICutscene>(choices);
        }

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            if (question == null) {
                throw new InvalidOperationException("A question cutscene has no question.");
            }
            if (question.choiceCount != choices.Count) {
                throw new InvalidOperationException($"Question '{question.name}' has {question.choiceCount} choices, but its cutscene has {choices.Count}.");
            }

            DialogueRequest answer;
            if (string.IsNullOrEmpty(npcFeatureId)) {
                answer = b.PlayDialogue(question);
            } else {
                var npc = DemoSteps.FindNpc(ctx, npcFeatureId, $"Question '{question.name}'");
                DemoSteps.FacePlayer(ctx, b, npc);
                answer = b.PlayDialogue(question, npc);
            }

            b.Extend((next, nb) => {
                // -1 when nothing was picked, such as a fast forward with no cancel choice.
                if (answer.choice >= 0 && answer.choice < choices.Count) {
                    choices[answer.choice]?.Build(next, nb);
                }
            });
        }
    }
}
