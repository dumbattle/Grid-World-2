using System;
using System.Collections.Generic;
using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Runs in the cutscene phase. Ends running cutscenes that lock a removed entity, builds and
    /// starts queued cutscenes in order, dropping any whose entities are already locked, then
    /// advances every running cutscene once and releases the ones that finish. A cutscene that
    /// throws is stopped and released, so it can't break every tick after it.
    /// </summary>
    public class CutsceneSystem {
        List<ICutscene> requests = new List<ICutscene>();

        public void Run(CutsceneSystemContext ctx) {
            var stepCtx = ctx.GetStepContext();
            var buildCtx = ctx.GetBuildContext();

            // An entity's owner controls its lifetime, and a lock only its behaviour, so a removal
            // ends the cutscenes that lock it rather than waiting for them. Checking existence
            // catches every way an entity is removed, and IDs are never reused.
            int running = 0;
            while (running < ctx.GetRunningCutsceneCount()) {
                var cutscene = ctx.GetRunningCutscene(running);
                if (TryFindRemovedEntity(ctx, cutscene, out var removed)) {
                    Debug.Log($"Grid World: cutscene '{cutscene.name}' ended, because {removed} was removed.");
                    Complete(cutscene);
                    ctx.EndCutsceneAt(running);
                }
                else {
                    running++;
                }
            }

            requests.Clear();
            ctx.TakeCutsceneRequests(requests);
            for (int i = 0; i < requests.Count; i++) {
                Start(ctx, stepCtx, buildCtx, requests[i]);
            }
            requests.Clear();

            int index = 0;
            while (index < ctx.GetRunningCutsceneCount()) {
                if (Advance(ctx.GetRunningCutscene(index))) {
                    ctx.EndCutsceneAt(index);
                }
                else {
                    index++;
                }
            }
        }

        void Start(CutsceneSystemContext ctx, CutsceneContext stepCtx, CutsceneBuildContext buildCtx, ICutscene request) {
            var cutscene = new RunningCutscene(request);
            var builder = new CutsceneBuilder(stepCtx, buildCtx, cutscene);
            try {
                request.Build(buildCtx, builder);
            }
            catch (Exception e) {
                Debug.LogError($"Grid World: cutscene '{cutscene.name}' didn't start, because building it failed. {e}");
                return;
            }
            var root = builder.Build();

            for (int i = 0; i < cutscene.entities.Count; i++) {
                var id = cutscene.entities[i];
                string reason = null;
                if (!ctx.EntityExists(id)) {
                    reason = "doesn't exist";
                }
                else if (ctx.IsLocked(id)) {
                    reason = "is in another cutscene";
                }

                if (reason != null) {
                    Debug.Log($"Grid World: cutscene '{cutscene.name}' didn't start, because {id} {reason}.");
                    root.OnComplete();
                    return;
                }
            }

            if (cutscene.usesFade && ctx.IsFadeHeld()) {
                Debug.Log($"Grid World: cutscene '{cutscene.name}' didn't start, because another cutscene holds the screen fade.");
                root.OnComplete();
                return;
            }

            ctx.BeginCutscene(cutscene, root);
        }

        // True once the cutscene is over, whether it finished or failed.
        static bool Advance(RunningCutscene cutscene) {
            bool over;
            try {
                cutscene.root.Next();
                over = cutscene.root.Done();
            }
            catch (Exception e) {
                Debug.LogError($"Grid World: cutscene '{cutscene.name}' stopped after an error. {e}");
                over = true;
            }

            if (over) {
                Complete(cutscene);
            }
            return over;
        }

        static void Complete(RunningCutscene cutscene) {
            try {
                cutscene.root.OnComplete();
            }
            catch (Exception e) {
                Debug.LogError($"Grid World: cutscene '{cutscene.name}' failed to clean up. {e}");
            }
        }

        // Entities the cutscene itself asked to remove don't count.
        static bool TryFindRemovedEntity(CutsceneSystemContext ctx, RunningCutscene cutscene, out EntityID removed) {
            var entities = cutscene.lockedEntities;
            for (int i = 0; i < entities.Count; i++) {
                var id = entities[i];
                if (!ctx.EntityExists(id) && !cutscene.removing.Contains(id)) {
                    removed = id;
                    return true;
                }
            }
            removed = EntityID.INVALID;
            return false;
        }
    }
}
