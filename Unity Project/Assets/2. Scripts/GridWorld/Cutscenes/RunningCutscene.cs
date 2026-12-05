using System.Collections.Generic;
using LPE;

namespace GridWorld {
    /// <summary>
    /// One cutscene, from its build to its end: its root sequence and the entities it locks. The
    /// builder adds entities only until the cutscene starts.
    /// </summary>
    public class RunningCutscene {
        public readonly ICutscene cutscene;
        // For logs.
        public readonly string name;

        internal ISequence root;
        internal bool started;
        // Whether it holds the screen fade, recorded while it's built like its entities.
        internal bool usesFade;
        internal readonly List<EntityID> entities = new List<EntityID>();
        // Entities it asked to remove. Their removal doesn't end it, though they stay locked until then.
        internal readonly List<EntityID> removing = new List<EntityID>();
        // How many Extends are fast forwarding inside each other, so one that keeps extending stops.
        internal int fastForwardDepth;

        public RunningCutscene(ICutscene cutscene) {
            this.cutscene = cutscene;
            name = cutscene.GetType().Name;
        }

        public IReadOnlyList<EntityID> lockedEntities => entities;
        public bool holdsFade => usesFade;
    }
}
