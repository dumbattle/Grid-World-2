using System;
using System.Collections.Generic;
using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Owns all overworld state. Holding it means full authority, so only the trusted root keeps a
    /// reference. Systems receive contexts from <see cref="GetContext{T}"/> instead.
    /// </summary>
    public class WorldInstance {
        // Entities
        public readonly EntityIDManager entityIds = new EntityIDManager();
        public readonly EntityComponentManager components = new EntityComponentManager();
        public EntityID player = EntityID.INVALID;

        // Features
        // Every loaded feature, by feature ID compared ignoring case. Added when it loads, removed when it unloads.
        public readonly Dictionary<string, LoadedFeature> featureId2feature = new Dictionary<string, LoadedFeature>(StringComparer.OrdinalIgnoreCase);
        // The parent of each area's records, compared ignoring case. Startup adds one for every area.
        public readonly Dictionary<string, LoadedArea> areaId2loadedArea = new Dictionary<string, LoadedArea>(StringComparer.OrdinalIgnoreCase);
        // The parent of what never unloads, such as the player.
        public readonly GlobalFeatureParent globalParent = new GlobalFeatureParent();
        // The last number a generated feature ID used. It only goes up, so no generated ID is reused.
        public int nextGeneratedFeatureId;

        // Tiles
        public readonly WorldTiles tiles = new WorldTiles();
        public readonly TileOccupancy occupancy = new TileOccupancy();

        // Tile and entity interactions. Its entity store is in the components' cleanup registry.
        public readonly WorldInteractions interactions;
        // Tiles that start a cutscene when the player finishes a step onto them
        public readonly WorldTriggers triggers = new WorldTriggers();

        // Progress values, which only go up
        public readonly WorldProgress progress = new WorldProgress();

        // Areas, with active flags updated once per tick after the phases
        public readonly WorldAreas areas = new WorldAreas();

        // Seeded, so a run can be repeated. Startup reseeds it from the world settings.
        public System.Random random = new System.Random(0);

        // Input, written by the root outside the phases
        public readonly PlayerInput input = new PlayerInput();

        // Set by the root. Cutscenes will swap it.
        public ICameraController cameraController;
        // Startup sets it from the world settings.
        public Vector2Int viewTiles = new Vector2Int(15, 11);

        // Spawn zones, in bake order. Each owns the list of mobs it spawned.
        public readonly List<SpawnZone> spawnZones = new List<SpawnZone>();

        // Owned by the decision phase
        public readonly PlayerControlState playerControl = new PlayerControlState();

        // Cutscenes, owned by the cutscene phase, in start order
        public readonly List<RunningCutscene> runningCutscenes = new List<RunningCutscene>();

        // Cutscene phase <-> text box. The dialogue showing, or null. One at a time, since it locks the player.
        public DialogueRequest dialogue;
        // Cutscene phase <-> fade UI. Held by one cutscene at a time.
        public readonly ScreenFadeState screenFade = new ScreenFadeState();

        // Command queues
        // Anyone -> Despawn phase. Feature IDs, resolved in order through each feature's parent.
        public readonly List<string> unloadRequests = new List<string>();
        // Decision -> Movement. One per entity, and the latest wins.
        public readonly Dictionary<EntityID, MoveRequest> id2moveRequest = new Dictionary<EntityID, MoveRequest>();
        // Anyone -> Cutscene phase. Started in order, and a request whose entities are locked is dropped.
        public readonly List<ICutscene> cutsceneRequests = new List<ICutscene>();

        // Hooks: written in one tick, read in the next tick's cutscene phase
        // Decision -> Cutscene phase. The player input system clears and refills it each tick.
        public readonly List<InteractAttempt> interactAttempts = new List<InteractAttempt>();
        // Movement -> next tick's Cutscene phase. The movement phase clears and refills it each tick.
        public readonly List<StepCompleted> stepsCompleted = new List<StepCompleted>();

        Dictionary<Type, IWorldFunctionContext> type2context = new Dictionary<Type, IWorldFunctionContext>();

        public WorldInstance() {
            interactions = new WorldInteractions(components);
        }

        public T GetContext<T>() where T : IWorldFunctionContext, new() {
            if (type2context.TryGetValue(typeof(T), out var existing)) {
                return (T)existing;
            }

            var context = new T();
            context.Init(this);
            type2context[typeof(T)] = context;
            return context;
        }
    }
}
