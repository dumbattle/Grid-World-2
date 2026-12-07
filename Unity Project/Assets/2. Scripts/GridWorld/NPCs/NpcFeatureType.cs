using System;
using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Spawns each baked NPC, then lets each of its add-ons check its data and add its components.
    /// Placement mistakes that would break the NPC are errors naming the area, and tiles it can
    /// never be stepped onto are warnings. Unloading the NPC despawns it, which removes every
    /// add-on's components too.
    /// </summary>
    public class NpcFeatureType : WorldFeatureType<NpcData> {
        protected override LoadedFeature Load(FeatureLoadContext ctx, LoadedArea parent, AreaDataSO area, NpcData data) {
            var npc = Describe(area, data);
            if (data.definition == null) {
                throw new InvalidOperationException($"{npc} has no entity definition.");
            }

            Direction4 facing = data.facing;
            if (facing == null) {
                throw new InvalidOperationException($"{npc} has no facing direction.");
            }

            CheckPlacement(ctx, area, data, npc);
            var tile = FindSpawnTile(ctx, parent, area, data, npc);

            var feature = ctx.SpawnEntity(parent, data.typedId, data.definition, tile, facing);
            var id = feature.entity;

            for (int i = 0; i < data.addons.Count; i++) {
                data.addons[i].Load(ctx, area, id, npc);
            }
            return feature;
        }

        // Runs before the NPC spawns, so a failed check leaves nothing half loaded. An add-on checks
        // its own data as it loads.
        static void CheckPlacement(FeatureLoadContext ctx, AreaDataSO area, NpcData data, string npc) {
            var bounds = area.localBounds;
            if (!bounds.Contains(data.tile)) {
                throw new InvalidOperationException($"{npc} is outside the area's bounds {bounds}.");
            }

            var worldTile = area.ToWorldTile(data.tile);
            if (!ctx.CanEnterFromAnyDirection(worldTile)) {
                Debug.LogWarning($"Grid World: {npc} is on a tile that can't be entered from any direction, so it can never step back onto it.");
            }

            for (int i = 0; i < data.addons.Count; i++) {
                if (data.addons[i] == null) {
                    // An add-on's class was renamed, moved, or deleted after it was baked.
                    throw new InvalidOperationException($"{npc} has an add-on whose class is missing. Rebake the area.");
                }
            }
        }

        // Its baked tile, unless something is standing there as the area loads. Another of this
        // area's features there means two were authored on one tile, which is an error. Anything
        // else, such as the player arriving through a door or an NPC from a neighbouring area, moves
        // this NPC to the nearest free tile instead.
        static Vector2Int FindSpawnTile(FeatureLoadContext ctx, LoadedArea parent, AreaDataSO area, NpcData data, string npc) {
            var worldTile = area.ToWorldTile(data.tile);
            var existing = ctx.GetEntityAt(worldTile);
            if (!existing.IsValid()) {
                return worldTile;
            }
            if (ctx.TryGetFeatureOf(existing, out var other) && other.parent == parent) {
                throw new InvalidOperationException($"{npc} is on a tile that already holds {existing}.");
            }
            if (!ctx.TryFindFreeTile(worldTile, out var free)) {
                throw new InvalidOperationException($"{npc} is on a tile that holds {existing}, and there's no free tile within {TeleportFunctions.SearchRange}.");
            }
            Debug.Log($"Grid World: {npc} loaded at {free} instead, because {existing} is on its tile.");
            return free;
        }

        static string Describe(AreaDataSO area, NpcData data) {
            var name = data.id.Length > 0 ? $"an NPC '{data.id}'" : "an NPC";
            return $"Area '{area.areaId}' has {name} at {data.tile}";
        }
    }
}
