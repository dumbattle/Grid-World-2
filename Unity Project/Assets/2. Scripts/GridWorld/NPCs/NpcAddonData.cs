using System;
using LPE;

namespace GridWorld {
    /// <summary>
    /// One add-on's part of a baked NPC record, such as its AI. After the NPC's entity spawns,
    /// <see cref="Load"/> checks this add-on's data and adds its components to the entity, which
    /// the entity's despawn removes. Renaming or moving a subclass breaks the records already
    /// baked, so rebake after.
    /// </summary>
    [Serializable]
    public abstract class NpcAddonData {
        /// <summary>
        /// Throw for mistakes that would break the NPC, before adding anything, and log a warning for
        /// ones that are only suspicious. <paramref name="npc"/> describes the NPC, for starting
        /// messages. Records hold area-local tiles: convert them with <see cref="AreaDataSO.ToWorldTile"/>.
        /// </summary>
        public abstract void Load(FeatureLoadContext ctx, AreaDataSO area, EntityID id, string npc);
    }
}
