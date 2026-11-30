using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// A step that finished: who took it, and the tiles it went from and to. Written in the movement
    /// phase on the tick the step shows as finished, and read in the next tick's cutscene phase.
    /// </summary>
    public readonly struct StepCompleted {
        public readonly EntityID entity;
        public readonly Vector2Int from;
        public readonly Vector2Int to;

        public StepCompleted(EntityID entity, Vector2Int from, Vector2Int to) {
            this.entity = entity;
            this.from = from;
            this.to = to;
        }
    }
}
