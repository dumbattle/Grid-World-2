using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Turns an entity with a turn-only move request, once it isn't partway through a step. Done on
    /// the tick it makes the request.
    /// </summary>
    public class FaceSequence : ISequence {
        readonly CutsceneContext ctx;
        readonly string cutsceneName;
        readonly EntityID id;
        readonly Direction4 direction;
        bool done;

        public FaceSequence(CutsceneContext ctx, string cutsceneName, EntityID id, Direction4 direction) {
            this.ctx = ctx;
            this.cutsceneName = cutsceneName;
            this.id = id;
            this.direction = direction;
        }

        public void Next() {
            if (done) {
                return;
            }
            if (!ctx.TryGetStepState(id, out var state)) {
                Debug.LogWarning($"Grid World: cutscene '{cutsceneName}' skipped a turn, because {id} was despawned.");
                done = true;
                return;
            }
            if (state == StepState.Moving) {
                return;
            }
            ctx.RequestMove(id, direction, turnOnly: true);
            done = true;
        }

        /// <summary>
        /// Turns the entity at once. An entity partway through a step finishes it at once too, since
        /// a turn request would be dropped until the step ends.
        /// </summary>
        public void FastForward() {
            if (done) {
                return;
            }
            done = true;
            // Its tile is already its step's target, so this lands where the step would have.
            if (ctx.TryGetTile(id, out var tile)) {
                ctx.Teleport(id, tile, out _, direction);
            }
        }

        public bool Done() {
            return done;
        }

        public void OnComplete() { }
    }
}
