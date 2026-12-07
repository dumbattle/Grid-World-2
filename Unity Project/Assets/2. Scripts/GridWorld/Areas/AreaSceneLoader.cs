using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GridWorld {
    /// <summary>
    /// Loads and unloads area scenes additively to follow the areas' active flags. Runs outside the
    /// phases and never changes world state, so a late load only makes visuals appear late. Logs each
    /// load and unload with how long it took. Interior scenes are authored at their own origin, so
    /// it moves them to their world offset once they're loaded.
    /// </summary>
    public class AreaSceneLoader {
        enum SceneState { Unloaded, Loading, Loaded, Unloading, Failed }

        class AreaScene {
            public string id;
            public string path;
            public Vector2Int offset;
            public SceneState state;
            public float startTime;
        }

        // Indexed like the world's areas.
        List<AreaScene> scenes = new List<AreaScene>();

        public AreaSceneLoader(RenderContext ctx, IReadOnlyList<AreaDataSO> areas) {
            var id2area = new Dictionary<string, AreaDataSO>();
            for (int i = 0; i < areas.Count; i++) {
                id2area[areas[i].areaId] = areas[i];
            }

            int count = ctx.GetAreaCount();
            for (int i = 0; i < count; i++) {
                var id = ctx.GetAreaId(i);
                var area = id2area[id];
                var scene = new AreaScene { id = id, path = area.scenePath, offset = area.offset };

                // A scene already open, such as one loaded in the Editor before Play, counts as
                // loaded. Moving it is undone when Play stops, like any other Play mode change.
                if (SceneManager.GetSceneByPath(scene.path).isLoaded) {
                    scene.state = SceneState.Loaded;
                    MoveToOffset(scene);
                }
                scenes.Add(scene);
            }
        }

        /// <summary>
        /// True once the area's scene has loaded, or failed to load, which was logged. For UI that
        /// waits on scenes, such as the screen fade. Logic reads the active flags instead.
        /// </summary>
        public bool IsAreaReady(int index) {
            var state = scenes[index].state;
            return state == SceneState.Loaded || state == SceneState.Failed;
        }

        /// <summary>
        /// True when every active area is ready and has loaded its features, so the screen fade
        /// never shows an area without its art or its NPCs.
        /// </summary>
        public bool AreActiveAreasReady(RenderContext ctx) {
            for (int i = 0; i < scenes.Count; i++) {
                if (ctx.IsAreaActive(i) && (!IsAreaReady(i) || !ctx.IsAreaLoaded(i))) {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Once per frame, after the ticks.</summary>
        public void Update(RenderContext ctx) {
            for (int i = 0; i < scenes.Count; i++) {
                var scene = scenes[i];
                bool active = ctx.IsAreaActive(i);

                // A scene that's mid-load or mid-unload finishes first, then catches up next frame.
                // A failed scene isn't tried again.
                if (active && scene.state == SceneState.Unloaded) {
                    Load(scene);
                }
                else if (!active && scene.state == SceneState.Loaded) {
                    Unload(scene);
                }
            }
        }

        void Load(AreaScene scene) {
            var operation = SceneManager.LoadSceneAsync(scene.path, LoadSceneMode.Additive);
            if (operation == null) {
                scene.state = SceneState.Failed;
                Debug.LogError($"Grid World: couldn't load area '{scene.id}' from {scene.path}. Is it in the build's scene list? It won't be tried again.");
                return;
            }

            scene.state = SceneState.Loading;
            scene.startTime = Time.realtimeSinceStartup;
            operation.completed += _ => {
                scene.state = SceneState.Loaded;
                MoveToOffset(scene);
                Debug.Log($"Grid World: loaded area '{scene.id}' in {ElapsedMs(scene)} ms.");
            };
        }

        void Unload(AreaScene scene) {
            var operation = SceneManager.UnloadSceneAsync(scene.path);
            if (operation == null) {
                Debug.LogError($"Grid World: couldn't unload area '{scene.id}' from {scene.path}.");
                return;
            }

            scene.state = SceneState.Unloading;
            scene.startTime = Time.realtimeSinceStartup;
            operation.completed += _ => {
                scene.state = SceneState.Unloaded;
                Debug.Log($"Grid World: unloaded area '{scene.id}' in {ElapsedMs(scene)} ms.");
            };
        }

        // One tile is one unit, so the offset in tiles is the offset in units.
        static void MoveToOffset(AreaScene scene) {
            if (scene.offset == Vector2Int.zero) {
                return;
            }
            var shift = new Vector3(scene.offset.x, scene.offset.y);
            foreach (var root in SceneManager.GetSceneByPath(scene.path).GetRootGameObjects()) {
                root.transform.position += shift;
            }
        }

        static int ElapsedMs(AreaScene scene) {
            return Mathf.RoundToInt((Time.realtimeSinceStartup - scene.startTime) * 1000f);
        }
    }
}
