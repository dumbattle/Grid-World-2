using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Walks a set number of tiles in one direction, through normal move requests. It requests the
    /// next step on the tick the last one finishes, so steps keep a constant rate, and it's done on
    /// the tick its last step finishes.
    /// </summary>
    public class WalkStepsSequence : ISequence {
        public const int TimeoutTicks = 120;

        readonly CutsceneContext ctx;
        readonly string cutsceneName;
        readonly EntityID id;
        readonly Direction4 direction;
        readonly int count;
        readonly bool run;

        bool started;
        bool done;
        Vector2Int destination;
        int blockedTicks;

        public WalkStepsSequence(CutsceneContext ctx, string cutsceneName, EntityID id, Direction4 direction, int count, bool run) {
            this.ctx = ctx;
            this.cutsceneName = cutsceneName;
            this.id = id;
            this.direction = direction;
            this.count = count;
            this.run = run;
        }

        public void Next() {
            if (done) {
                return;
            }
            if (!ctx.TryGetTile(id, out var tile) || !ctx.TryGetStepState(id, out var state)) {
                Debug.LogWarning($"Grid World: cutscene '{cutsceneName}' skipped the rest of a walk, because {id} was despawned.");
                done = true;
                return;
            }

            // A moving entity's tile is already its step's target, so this counts from there.
            if (!started) {
                started = true;
                destination = tile + direction.ToVector2Int() * count;
            }

            if (state == StepState.Moving) {
                blockedTicks = 0;
                return;
            }
            if (tile == destination) {
                done = true;
                return;
            }

            if (blockedTicks >= TimeoutTicks) {
                TimeOut(tile);
                done = true;
                return;
            }

            // If this doesn't start a step, the entity is still here next tick and counts as blocked.
            ctx.RequestMove(id, direction, run: run);
            blockedTicks++;
        }

        /// <summary>Teleports the entity to the walk's destination, facing the way it walked.</summary>
        public void FastForward() {
            if (done) {
                return;
            }
            done = true;
            if (!ctx.TryGetTile(id, out var tile)) {
                return;
            }
            if (!started) {
                destination = tile + direction.ToVector2Int() * count;
            }
            if (!ctx.Teleport(id, destination, out _, direction)) {
                Debug.LogError($"Grid World: cutscene '{cutsceneName}' couldn't fast forward a walk for {id}: there's no free tile near {destination}.");
            }
        }

        public bool Done() {
            return done;
        }

        public void OnComplete() { }

        void TimeOut(Vector2Int from) {
            if (ctx.Teleport(id, destination, out var landed)) {
                Debug.LogWarning($"Grid World: cutscene '{cutsceneName}' walk for {id} was blocked at {from} for {TimeoutTicks} ticks, so it teleported to {landed}.");
            }
            else {
                Debug.LogError($"Grid World: cutscene '{cutsceneName}' walk for {id} was blocked at {from} for {TimeoutTicks} ticks, and there's no free tile near {destination} to teleport to.");
            }
        }
    }
}
