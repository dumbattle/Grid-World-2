using System;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Builds more steps when it's reached, from up-to-date state, then runs them. Its builder can
    /// act only on entities the cutscene already locked.
    /// </summary>
    public class ExtendSequence : ISequence {
        readonly CutsceneContext ctx;
        readonly CutsceneBuildContext buildCtx;
        readonly RunningCutscene cutscene;
        readonly Action<CutsceneBuildContext, CutsceneBuilder> extend;
        public const int MaxFastForwardDepth = 100;

        ISequence inner;
        // Gave up fast forwarding an Extend nested too deep, and counts as done.
        bool abandoned;

        internal ExtendSequence(CutsceneContext ctx, CutsceneBuildContext buildCtx, RunningCutscene cutscene,
                                Action<CutsceneBuildContext, CutsceneBuilder> extend) {
            this.ctx = ctx;
            this.buildCtx = buildCtx;
            this.cutscene = cutscene;
            this.extend = extend;
        }

        public void Next() {
            if (inner == null) {
                var builder = new CutsceneBuilder(ctx, buildCtx, cutscene);
                extend(buildCtx, builder);
                inner = builder.Build();
            }
            inner.Next();
        }

        /// <summary>
        /// Builds its steps if it hasn't, then fast forwards them. An Extend that adds another Extend
        /// each time, such as an endless loop, stops after <see cref="MaxFastForwardDepth"/> and skips
        /// the rest with an error.
        /// </summary>
        public void FastForward() {
            if (abandoned) {
                return;
            }
            if (inner == null && cutscene.fastForwardDepth >= MaxFastForwardDepth) {
                Debug.LogError($"Grid World: cutscene '{cutscene.name}' kept extending past {MaxFastForwardDepth} levels while fast forwarding, so it skipped the rest.");
                abandoned = true;
                return;
            }

            cutscene.fastForwardDepth++;
            try {
                if (inner == null) {
                    var builder = new CutsceneBuilder(ctx, buildCtx, cutscene);
                    extend(buildCtx, builder);
                    inner = builder.Build();
                }
                inner.FastForward();
            }
            finally {
                cutscene.fastForwardDepth--;
            }
        }

        public bool Done() {
            return abandoned || (inner != null && inner.Done());
        }

        public void OnComplete() {
            inner?.OnComplete();
        }
    }
}
