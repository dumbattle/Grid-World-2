using System;
using System.Collections.Generic;
using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Keeps up to <see cref="maxCount"/> mobs alive inside a rectangle of tiles, spawning one at a
    /// time with <see cref="respawnDelayTicks"/> between them. It's the only way to reach its mobs.
    /// Each mob is a feature with a generated ID, and the zone is its parent, so it's the only
    /// thing that unloads them. Most steps are virtual, so a game can subclass it and return the
    /// subclass from its own <see cref="SpawnZoneData.CreateZone"/>.
    /// </summary>
    public class SpawnZone : LoadedFeature, IFeatureParent {
        // Kept in step: the mobs' entities, for reading, and their features, for unloading.
        List<EntityID> mobList = new List<EntityID>();
        List<LoadedEntity> mobFeatures = new List<LoadedEntity>();
        List<Vector2Int> freeTiles = new List<Vector2Int>();
        List<Vector2Int> hiddenTiles = new List<Vector2Int>();
        int cooldown;

        /// <summary>In world tiles.</summary>
        public RectInt region { get; }
        public EntityDefinitionSO definition { get; }
        public int maxCount { get; }
        public int respawnDelayTicks { get; }
        /// <summary>Gives each mob its AI. Null for mobs that stand still.</summary>
        public SpawnAIData ai { get; }

        /// <summary>The mobs this zone spawned that still exist.</summary>
        public IReadOnlyList<EntityID> mobs => mobList;
        /// <summary>Ticks left before the zone may spawn again. Counts down only while the zone is active.</summary>
        public int ticksUntilSpawn => cooldown;
        /// <summary>Mobs' IDs start with the zone's own, such as <c>meadow_zone#12</c>.</summary>
        public string generatedIdPrefix => featureId;

        /// <param name="region">In world tiles.</param>
        public SpawnZone(RectInt region, EntityDefinitionSO definition, int maxCount, int respawnDelayTicks, SpawnAIData ai) {
            if (region.width <= 0 || region.height <= 0) {
                throw new ArgumentException($"A spawn zone needs a non-empty region, not {region}.", nameof(region));
            }
            if (definition == null) {
                throw new ArgumentNullException(nameof(definition));
            }
            if (maxCount < 1) {
                throw new ArgumentOutOfRangeException(nameof(maxCount), $"A spawn zone needs a max count of at least 1, not {maxCount}.");
            }
            if (respawnDelayTicks < 0) {
                throw new ArgumentOutOfRangeException(nameof(respawnDelayTicks), $"A respawn delay can't be negative, not {respawnDelayTicks}.");
            }

            this.region = region;
            this.definition = definition;
            this.maxCount = maxCount;
            this.respawnDelayTicks = respawnDelayTicks;
            this.ai = ai;
        }

        /// <summary>Once per tick, in the spawn phase. Counts down and spawns while the zone is active.</summary>
        public virtual void Tick(FeatureLoadContext ctx) {
            if (!IsActive(ctx)) {
                return;
            }
            if (cooldown > 0) {
                cooldown--;
            }
            if (ShouldSpawn(ctx)) {
                TrySpawn(ctx);
            }
        }

        /// <summary>By default, whether the area holding the zone is active.</summary>
        protected virtual bool IsActive(FeatureLoadContext ctx) {
            return ctx.IsInActiveArea(region.position);
        }

        protected virtual bool ShouldSpawn(FeatureLoadContext ctx) {
            return cooldown == 0 && mobList.Count < maxCount;
        }

        /// <summary>Spawns one mob. Returns false if there was no tile for it, so it retries next tick.</summary>
        protected virtual bool TrySpawn(FeatureLoadContext ctx) {
            if (!TryChooseTile(ctx, out var tile)) {
                return false;
            }

            var mob = ctx.SpawnEntity(this, ChooseDefinition(ctx), tile, ChooseFacing(ctx));
            var mobAI = CreateAI(ctx);
            if (mobAI != null) {
                ctx.AddAI(mob.entity, mobAI);
            }
            OnSpawned(ctx, mob);
            return true;
        }

        /// <summary>
        /// A random tile from <see cref="CanSpawnOn"/>, preferring tiles outside the view so mobs
        /// don't appear on screen. Falls back to a tile in view if every free tile is visible.
        /// </summary>
        protected virtual bool TryChooseTile(FeatureLoadContext ctx, out Vector2Int tile) {
            freeTiles.Clear();
            hiddenTiles.Clear();

            for (int y = region.yMin; y < region.yMax; y++) {
                for (int x = region.xMin; x < region.xMax; x++) {
                    var candidate = new Vector2Int(x, y);
                    if (!CanSpawnOn(ctx, candidate)) {
                        continue;
                    }
                    freeTiles.Add(candidate);
                    if (!ctx.IsTileInView(candidate)) {
                        hiddenTiles.Add(candidate);
                    }
                }
            }

            var choices = hiddenTiles.Count > 0 ? hiddenTiles : freeTiles;
            if (choices.Count == 0) {
                tile = default;
                return false;
            }
            tile = choices[ctx.RandomRange(0, choices.Count)];
            return true;
        }

        /// <summary>By default, a tile with no entity that can be entered from at least one direction.</summary>
        protected virtual bool CanSpawnOn(FeatureLoadContext ctx, Vector2Int tile) {
            if (ctx.GetEntityAt(tile).IsValid()) {
                return false;
            }
            foreach (var direction in AIDirections.all) {
                if (ctx.CanEnter(tile, direction)) {
                    return true;
                }
            }
            return false;
        }

        protected virtual EntityDefinitionSO ChooseDefinition(FeatureLoadContext ctx) {
            return definition;
        }

        protected virtual Direction4 ChooseFacing(FeatureLoadContext ctx) {
            return AIDirections.all[ctx.RandomRange(0, AIDirections.all.Length)];
        }

        /// <summary>A fresh AI for each mob, kept inside the zone's region. Null to stand still.</summary>
        protected virtual EntityAI CreateAI(FeatureLoadContext ctx) {
            return ai?.CreateAI(region);
        }

        /// <summary>Tracks the mob and starts the respawn delay. Call the base method when overriding.</summary>
        protected virtual void OnSpawned(FeatureLoadContext ctx, LoadedEntity mob) {
            mobList.Add(mob.entity);
            mobFeatures.Add(mob);
            cooldown = respawnDelayTicks;
        }

        /// <summary>Unloads one of this zone's mobs, in the despawn phase, which despawns it.</summary>
        public bool TryUnloadChild(FeatureUnloadContext ctx, LoadedFeature child) {
            int index = mobFeatures.IndexOf(child as LoadedEntity);
            if (index < 0) {
                return false;
            }
            var mob = mobFeatures[index];
            mobFeatures.RemoveAt(index);
            mobList.RemoveAt(index);
            mob.Unload(ctx);
            OnRemoved(ctx, mob.entity);
            return true;
        }

        /// <summary>
        /// The mob has been despawned and has left <see cref="mobs"/>. Restarts the respawn delay
        /// by default.
        /// </summary>
        protected virtual void OnRemoved(FeatureUnloadContext ctx, EntityID id) {
            cooldown = respawnDelayTicks;
        }

        /// <summary>Unloads every mob, then stops ticking.</summary>
        protected override void OnUnload(FeatureUnloadContext ctx) {
            for (int i = mobFeatures.Count - 1; i >= 0; i--) {
                mobFeatures[i].Unload(ctx);
            }
            mobFeatures.Clear();
            mobList.Clear();
            ctx.RemoveSpawnZone(this);
        }
    }
}
