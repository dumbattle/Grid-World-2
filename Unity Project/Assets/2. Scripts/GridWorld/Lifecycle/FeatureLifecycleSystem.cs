using System;
using System.Collections.Generic;
using System.Diagnostics;
using Debug = UnityEngine.Debug;

namespace GridWorld {
    /// <summary>
    /// Loads and unloads areas' features to follow their active flags, and resolves unload requests.
    /// In the despawn phase, first in the tick, it unloads every loaded area that's no longer active,
    /// then hands each unload request to the feature's parent, in request order. In the spawn phase
    /// it loads every active area that isn't loaded. Each area load and unload is logged with its time.
    /// </summary>
    public class FeatureLifecycleSystem {
        readonly WorldFeatureCatalogue catalogue;
        List<string> requests = new List<string>();

        public FeatureLifecycleSystem(WorldFeatureCatalogue catalogue) {
            this.catalogue = catalogue ?? throw new ArgumentNullException(nameof(catalogue));
        }

        public void RunDespawnPhase(AreaUnloadingContext ctx) {
            var unload = ctx.GetFeatureUnloadContext();
            UnloadInactiveAreas(ctx, unload);

            requests.Clear();
            ctx.TakeUnloadRequests(requests);
            for (int i = 0; i < requests.Count; i++) {
                Unload(ctx, unload, requests[i]);
            }
            requests.Clear();
        }

        /// <summary>
        /// In the spawn phase, before spawn zones tick. The root also calls it once at startup,
        /// after the first activation, so the first frame shows the starting areas' features.
        /// </summary>
        public void LoadActiveAreas(AreaLoadingContext ctx) {
            var load = ctx.GetFeatureLoadContext();
            int count = ctx.GetAreaCount();
            for (int i = 0; i < count; i++) {
                if (!ctx.IsAreaActive(i) || ctx.IsAreaLoaded(i)) {
                    continue;
                }

                long start = Stopwatch.GetTimestamp();
                int loaded = 0;
                var areaId = ctx.GetAreaId(i);
                if (ctx.TryGetLoadedArea(areaId, out var area)) {
                    loaded = area.LoadAll(load, catalogue);
                }
                ctx.MarkAreaLoaded(i);
                Debug.Log($"Grid World: loaded {loaded} features in area '{areaId}' in {ElapsedMs(start)} ms.");
            }
        }

        void UnloadInactiveAreas(AreaUnloadingContext ctx, FeatureUnloadContext unload) {
            int count = ctx.GetAreaCount();
            for (int i = 0; i < count; i++) {
                if (ctx.IsAreaActive(i) || !ctx.IsAreaLoaded(i)) {
                    continue;
                }

                long start = Stopwatch.GetTimestamp();
                int unloaded = 0;
                var areaId = ctx.GetAreaId(i);
                if (ctx.TryGetLoadedArea(areaId, out var area)) {
                    unloaded = area.UnloadAll(unload);
                }
                ctx.MarkAreaUnloaded(i);
                Debug.Log($"Grid World: unloaded {unloaded} features in area '{areaId}' in {ElapsedMs(start)} ms.");
            }
        }

        static void Unload(AreaUnloadingContext ctx, FeatureUnloadContext unload, string featureId) {
            if (!ctx.TryGetFeature(featureId, out var feature)) {
                Debug.Log($"Grid World: a request to unload '{featureId}' unloaded nothing, because it isn't loaded.");
                return;
            }
            if (!feature.parent.TryUnloadChild(unload, feature)) {
                Debug.LogWarning($"Grid World: a request to unload '{featureId}' unloaded nothing, because its parent {feature.parent.GetType().Name} refused.");
            }
        }

        static string ElapsedMs(long start) {
            double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
            return ms.ToString("0.0");
        }
    }
}
