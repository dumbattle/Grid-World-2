using System;
using GridWorld;
using UnityEngine;

namespace Demo {
    /// <summary>
    /// Runs one cutscene if a progress condition holds, and another if it doesn't, such as a warden
    /// who opens the gate once the task is done and gives a hint until then. The condition is read
    /// when the cutscene is built, so it sees progress as it is when the cutscene starts.
    /// </summary>
    [Serializable]
    public class ConditionalCutscene : ICutscene {
        [Tooltip("Read when the cutscene starts.")]
        [SerializeReference, ProgressConditionPicker] ProgressCondition condition;
        [Tooltip("Runs if the condition holds.")]
        [SerializeReference, CutscenePicker] ICutscene then;
        [Tooltip("Optional. Runs if it doesn't. Leave empty to do nothing.")]
        [SerializeReference, CutscenePicker] ICutscene otherwise;

        public ConditionalCutscene() { }

        public ConditionalCutscene(ProgressCondition condition, ICutscene then, ICutscene otherwise = null) {
            this.condition = condition;
            this.then = then;
            this.otherwise = otherwise;
        }

        public void Build(CutsceneBuildContext ctx, CutsceneBuilder b) {
            string error = condition == null ? "It has no condition." : condition.FindError();
            if (error != null) {
                throw new InvalidOperationException($"A conditional cutscene's condition is broken. {error}");
            }
            if (then == null) {
                throw new InvalidOperationException("A conditional cutscene has no cutscene to run when its condition holds.");
            }

            var chosen = condition.Holds(ctx) ? then : otherwise;
            chosen?.Build(ctx, b);
        }
    }
}
