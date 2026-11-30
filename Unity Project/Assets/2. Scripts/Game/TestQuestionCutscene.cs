using System;
using GridWorld;
using UnityEngine;

namespace Game {
    /// <summary>
    /// Asks a question with choices, then shows one of two answers: the first for choice 0, the
    /// second for any other. Tests branching on a dialogue's choice in an Extend.
    /// </summary>
    [Serializable]
    public class TestQuestionCutscene : ICutscene {
        [Tooltip("The dialogue that asks. Give it two choices.")]
        [SerializeField] DialogueSO question;
        [Tooltip("Shown when the first choice is picked.")]
        [SerializeField] DialogueSO firstAnswer;
        [Tooltip("Shown when any other choice is picked.")]
        [SerializeField] DialogueSO otherAnswer;

        public TestQuestionCutscene() { }

        public TestQuestionCutscene(DialogueSO question, DialogueSO firstAnswer, DialogueSO otherAnswer) {
            this.question = question;
            this.firstAnswer = firstAnswer;
            this.otherAnswer = otherAnswer;
        }

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            var answer = b.PlayDialogue(question);
            b.Extend((next, nb) => {
                nb.PlayDialogue(answer.choice == 0 ? firstAnswer : otherAnswer);
            });
        }
    }
}
