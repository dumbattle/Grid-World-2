using System;
using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// The baked settings for an NPC's AI. Each NPC gets a fresh <see cref="EntityAI"/> from
    /// <see cref="CreateAI"/>, so runtime state never reaches baked data.
    /// </summary>
    [Serializable]
    public abstract class NpcAIData : NpcAddonData {
        [SerializeField] bool pauseWhenAreaInactive = true;

        protected NpcAIData(bool pauseWhenAreaInactive) {
            this.pauseWhenAreaInactive = pauseWhenAreaInactive;
        }

        public sealed override void Load(FeatureLoadContext ctx, AreaDataSO area, EntityID id, string npc) {
            Check(ctx, area, npc);
            var ai = CreateAI(area);
            ai.pausesWhenInactive = pauseWhenAreaInactive;
            ctx.AddAI(id, ai);
        }

        /// <summary>Runs before the AI is added. Throw for mistakes that would break the NPC, and warn for suspicious ones.</summary>
        protected virtual void Check(FeatureLoadContext ctx, AreaDataSO area, string npc) {
        }

        protected abstract EntityAI CreateAI(AreaDataSO area);
    }
}
