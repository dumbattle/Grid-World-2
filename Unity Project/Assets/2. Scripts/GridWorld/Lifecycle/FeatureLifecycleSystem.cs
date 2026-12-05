using System.Collections.Generic;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Runs in the despawn phase, first in the tick. Hands each unload request to the feature's
    /// parent, in request order, and logs requests that unloaded nothing.
    /// </summary>
    public class FeatureLifecycleSystem {
        List<string> requests = new List<string>();

        public void RunDespawnPhase(FeatureUnloadContext ctx) {
            requests.Clear();
            ctx.TakeUnloadRequests(requests);
            for (int i = 0; i < requests.Count; i++) {
                Unload(ctx, requests[i]);
            }
            requests.Clear();
        }

        static void Unload(FeatureUnloadContext ctx, string featureId) {
            if (!ctx.TryGetFeature(featureId, out var feature)) {
                Debug.Log($"Grid World: a request to unload '{featureId}' unloaded nothing, because it isn't loaded.");
                return;
            }
            if (!feature.parent.TryUnloadChild(ctx, feature)) {
                Debug.LogWarning($"Grid World: a request to unload '{featureId}' unloaded nothing, because its parent {feature.parent.GetType().Name} refused.");
            }
        }
    }
}
