using System;
using System.Collections.Generic;
using LPE;
using UnityEngine;

namespace GridWorld.Tests {
    /// <summary>
    /// A world with one open area from (-8,-8) to (7,7) and a default definition: 16 ticks to walk, 8 to run.
    /// </summary>
    class TestWorld : IDisposable {
        // Only the despawn phase despawns, so tests that skip features use their own context.
        class DespawnContext : WorldFunctionContext
                             , IPerm_DespawnEntities { }

        class RequestCutsceneContext : WorldFunctionContext
                                   , IPerm_RequestCutscenes { }

        class RequestUnloadContext : WorldFunctionContext
                                   , IPerm_RequestUnloads { }

        public const string AreaId = "test";
        public static readonly RectInt AreaBounds = new RectInt(-8, -8, 16, 16);

        public readonly WorldInstance world = new WorldInstance();
        public readonly EntityDefinitionSO definition = ScriptableObject.CreateInstance<EntityDefinitionSO>();
        // The parent of every feature a test adds, except the player's.
        public readonly LoadedArea area;
        readonly PhaseExecutionManager phases = new PhaseExecutionManager(BuiltInCatalogue());

        public static WorldFeatureCatalogue BuiltInCatalogue() {
            var catalogue = new WorldFeatureCatalogue();
            WorldFeatureTypesSO.RegisterBuiltIn(catalogue);
            return catalogue;
        }

        /// <summary>
        /// Starts a world from baked areas as the root does, then activates and loads every area, as
        /// if the camera could see them all. Unlike the feature lifecycle, which logs a record that
        /// fails, this throws, so tests can check a feature type's errors.
        /// </summary>
        public static void LoadWorld(WorldInstance world, IReadOnlyList<AreaDataSO> areas, WorldFeatureCatalogue catalogue) {
            var load = world.GetContext<FeatureLoadContext>();
            WorldStartup.Load(world.GetContext<WorldSetupContext>(), load, areas, catalogue);

            var activation = world.GetContext<AreaActivationContext>();
            for (int i = 0; i < areas.Count; i++) {
                load.TryGetLoadedArea(areas[i].areaId, out var area);
                for (int r = 0; r < areas[i].featureRecords.Count; r++) {
                    area.LoadRecord(load, r, catalogue);
                }
                // Startup adds areas in list order, so the index matches.
                activation.SetAreaActive(i, true);
                world.GetContext<AreaLoadingContext>().MarkAreaLoaded(i);
            }
        }

        public TestWorld() {
            var tiles = new ushort[AreaBounds.width * AreaBounds.height];
            for (int i = 0; i < tiles.Length; i++) {
                tiles[i] = TileBits.EnterAll;
            }
            var setup = world.GetContext<WorldSetupContext>();
            setup.AddArea(AreaId, new AreaTiles(AreaBounds, tiles));
            area = setup.AddLoadedArea(AreaId);
        }

        /// <summary>A feature with a generated ID under the test area, so an unload request despawns it.</summary>
        public EntityID Spawn(Vector2Int tile, Direction4 facing) {
            var setup = world.GetContext<FeatureLoadContext>();
            return setup.SpawnEntity(area, definition, tile, facing).entity;
        }

        /// <summary>A feature with the given ID under the test area.</summary>
        public LoadedEntity SpawnFeature(string featureId, Vector2Int tile, Direction4 facing) {
            return world.GetContext<FeatureLoadContext>().SpawnEntity(area, featureId, definition, tile, facing);
        }

        /// <summary>Asks for the entity's feature to be unloaded, which happens on the next tick.</summary>
        public void RequestRemove(EntityID id) {
            world.GetContext<RequestUnloadContext>().RequestRemoveEntity(id);
        }

        /// <summary>Asks for the feature to be unloaded, which happens on the next tick.</summary>
        public void RequestUnload(string featureId) {
            world.GetContext<RequestUnloadContext>().RequestUnloadFeature(featureId);
        }

        /// <summary>Under the global parent, as startup does.</summary>
        public EntityID SpawnPlayer(Vector2Int tile, Direction4 facing) {
            var setup = world.GetContext<FeatureLoadContext>();
            var feature = setup.SpawnEntity(setup.GetGlobalParent(), definition, tile, facing);
            setup.SetPlayer(feature.entity);
            return feature.entity;
        }

        public void AddAI(EntityID id, EntityAI ai) {
            world.GetContext<FeatureLoadContext>().AddAI(id, ai);
        }

        public bool TryGetEntity(string featureId, out EntityID id) {
            return world.GetContext<CutsceneBuildContext>().TryGetEntity(featureId, out id);
        }

        public bool TryAddTileInteractions(RectInt tiles, ICutscene cutscene, out Vector2Int clash) {
            return world.GetContext<FeatureLoadContext>().TryAddTileInteractions(tiles, cutscene, out clash);
        }

        /// <summary>For tests that expect the add to work.</summary>
        public void AddTileInteraction(Vector2Int tile, ICutscene cutscene) {
            if (!TryAddTileInteractions(new RectInt(tile, Vector2Int.one), cutscene, out _)) {
                throw new InvalidOperationException($"Tile {tile} already has an interaction.");
            }
        }

        /// <summary>For tests that expect the add to work.</summary>
        public void AddTrigger(RectInt tiles, ICutscene cutscene) {
            if (!world.GetContext<FeatureLoadContext>().TryAddTriggers(tiles, cutscene, out var clash)) {
                throw new InvalidOperationException($"Tile {clash} already has a trigger.");
            }
        }

        public bool TryAddEntityInteraction(EntityID id, ICutscene cutscene) {
            return world.GetContext<FeatureLoadContext>().TryAddEntityInteraction(id, cutscene);
        }

        /// <summary>For tests that expect the add to work.</summary>
        public void AddEntityInteraction(EntityID id, ICutscene cutscene) {
            if (!TryAddEntityInteraction(id, cutscene)) {
                throw new InvalidOperationException($"{id} already has an interaction.");
            }
        }

        public bool TryGetInteractionAt(Vector2Int tile, out ICutscene cutscene) {
            return world.GetContext<InteractionContext>().TryGetInteractionAt(tile, out cutscene);
        }

        /// <summary>As the root does on a frame where interact was pressed.</summary>
        public void PressInteract() {
            world.input.PressInteract();
        }

        /// <summary>Under the test area, with a generated ID, as startup does for a zone with no typed ID.</summary>
        public SpawnZone AddSpawnZone(SpawnZone zone) {
            var setup = world.GetContext<FeatureLoadContext>();
            setup.AddFeature(zone, area);
            setup.AddSpawnZone(zone);
            return zone;
        }

        /// <summary>Despawns directly, skipping the entity's feature.</summary>
        public void Despawn(EntityID id) {
            world.GetContext<DespawnContext>().Despawn(id);
        }

        public bool Exists(EntityID id) {
            return world.entityIds.Exists(id);
        }

        /// <summary>The camera follows <paramref name="id"/> with a view of <paramref name="viewTiles"/>.</summary>
        public void FollowWithCamera(EntityID id, Vector2Int viewTiles) {
            world.GetContext<WorldSetupContext>().SetViewSize(viewTiles);
            world.cameraController = new FollowCameraController(id);
        }

        public void SetAreaActive(bool active) {
            world.GetContext<AreaActivationContext>().SetAreaActive(0, active);
        }

        public void Request(EntityID id, Direction4 direction, bool turnOnly = false, bool run = false) {
            world.GetContext<DecisionPhaseContext>().RequestMove(id, direction, turnOnly, run);
        }

        /// <summary>Queues a cutscene, which starts on the next tick.</summary>
        public void RequestCutscene(ICutscene cutscene) {
            world.GetContext<RequestCutsceneContext>().RequestCutscene(cutscene);
        }

        public bool IsLocked(EntityID id) {
            return world.components.scripted.Has(id);
        }

        public void Tick(int count = 1) {
            for (int i = 0; i < count; i++) {
                phases.Tick(world);
            }
        }

        public Vector2Int TileOf(EntityID id) {
            return world.components.tile.Get(id);
        }

        public Direction4 FacingOf(EntityID id) {
            return world.components.facing.Get(id);
        }

        public Step StepOf(EntityID id) {
            return world.components.step.Get(id);
        }

        public void Dispose() {
            UnityEngine.Object.DestroyImmediate(definition);
        }
    }
}
