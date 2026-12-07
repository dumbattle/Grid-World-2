using System;
using System.Collections.Generic;
using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>Loaded features, their IDs and parents, and unload requests.</summary>
    public static class FeatureFunctions {
        /// <summary>
        /// Gives a feature that isn't one entity, such as a spawn zone, its parent and ID, and makes
        /// it findable by ID. A null ID generates one from the parent's prefix. To add an entity,
        /// use <see cref="SpawnFunctions.SpawnEntity"/>.
        /// </summary>
        public static void AddFeature<T>(this T ctx, LoadedFeature feature, IFeatureParent parent, string featureId = null)
                    where T : IWorldFunctionContext, IPerm_LoadFeatures {
            Attach(ctx.data, feature, parent, featureId);
        }

        /// <summary>The parent of features that never unload, such as the player's.</summary>
        public static GlobalFeatureParent GetGlobalParent<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_LoadFeatures {
            return ctx.data.globalParent;
        }

        /// <summary>
        /// Adds the parent of an area's records, which loads them from <paramref name="data"/>.
        /// Startup adds one for every area. With no data, the area loads nothing.
        /// </summary>
        public static LoadedArea AddLoadedArea<T>(this T ctx, string areaId, AreaDataSO data = null)
                    where T : IWorldFunctionContext, IPerm_InitializeWorld {
            var areas = ctx.data.areaId2loadedArea;
            if (areas.ContainsKey(areaId)) {
                throw new InvalidOperationException($"Area '{areaId}' has already been added.");
            }
            var area = new LoadedArea(areaId, data);
            areas.Add(areaId, area);
            return area;
        }

        /// <summary>The parent of an area's records, by area ID compared ignoring case.</summary>
        public static bool TryGetLoadedArea<T>(this T ctx, string areaId, out LoadedArea area)
                    where T : IWorldFunctionContext, IPerm_QueryFeatures {
            area = null;
            return !string.IsNullOrEmpty(areaId) && ctx.data.areaId2loadedArea.TryGetValue(areaId, out area);
        }

        /// <summary>The loaded feature with this ID, compared ignoring case.</summary>
        public static bool TryGetFeature<T>(this T ctx, string featureId, out LoadedFeature feature)
                    where T : IWorldFunctionContext, IPerm_QueryFeatures {
            feature = null;
            return !string.IsNullOrEmpty(featureId) && ctx.data.featureId2feature.TryGetValue(featureId, out feature);
        }

        /// <summary>The loaded feature an entity belongs to. False if the entity doesn't exist.</summary>
        public static bool TryGetFeatureOf<T>(this T ctx, EntityID id, out LoadedFeature feature)
                    where T : IWorldFunctionContext, IPerm_QueryFeatures {
            feature = null;
            return ctx.data.components.featureId.TryGet(id, out var featureId)
                && ctx.data.featureId2feature.TryGetValue(featureId, out feature);
        }

        /// <summary>
        /// Asks for the feature to be unloaded in the next despawn phase, at the start of the next
        /// tick. Its parent unloads it. A request that unloads nothing is logged.
        /// </summary>
        public static void RequestUnloadFeature<T>(this T ctx, string featureId)
                    where T : IWorldFunctionContext, IPerm_RequestUnloads {
            if (string.IsNullOrEmpty(featureId)) {
                throw new ArgumentException("A feature ID can't be empty.", nameof(featureId));
            }
            ctx.data.unloadRequests.Add(featureId);
        }

        /// <summary>Asks for the entity's feature to be unloaded, as <see cref="RequestUnloadFeature"/> does.</summary>
        public static void RequestRemoveEntity<T>(this T ctx, EntityID id)
                    where T : IWorldFunctionContext, IPerm_RequestUnloads {
            if (!ctx.data.components.featureId.TryGet(id, out var featureId)) {
                Debug.Log($"Grid World: a request to remove {id} removed nothing, because it doesn't exist.");
                return;
            }
            ctx.data.unloadRequests.Add(featureId);
        }

        /// <summary>Moves every queued request into <paramref name="into"/>, in order, and clears the queue.</summary>
        public static void TakeUnloadRequests<T>(this T ctx, List<string> into)
                    where T : IWorldFunctionContext, IPerm_ManageUnloads {
            var requests = ctx.data.unloadRequests;
            into.AddRange(requests);
            requests.Clear();
        }

        /// <summary>The context areas load their features through. Only for passing to <see cref="LoadedArea.LoadAll"/>.</summary>
        public static FeatureLoadContext GetFeatureLoadContext<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_ManageLoads {
            return ctx.data.GetContext<FeatureLoadContext>();
        }

        /// <summary>The context parents unload their features through. Only for passing to parents.</summary>
        public static FeatureUnloadContext GetFeatureUnloadContext<T>(this T ctx)
                    where T : IWorldFunctionContext, IPerm_ManageUnloads {
            return ctx.data.GetContext<FeatureUnloadContext>();
        }

        /// <summary>Only <see cref="LoadedFeature.Unload"/> calls this.</summary>
        internal static void RemoveFeature<T>(this T ctx, LoadedFeature feature)
                    where T : IWorldFunctionContext, IPerm_UnloadFeatures {
            var features = ctx.data.featureId2feature;
            if (features.TryGetValue(feature.featureId, out var existing) && existing == feature) {
                features.Remove(feature.featureId);
            }
        }

        // Shared by AddFeature and SpawnEntity, so only they can give out IDs.
        internal static void Attach(WorldInstance data, LoadedFeature feature, IFeatureParent parent, string featureId) {
            if (feature == null) {
                throw new ArgumentNullException(nameof(feature));
            }
            if (parent == null) {
                throw new ArgumentNullException(nameof(parent));
            }
            if (featureId == null) {
                featureId = GenerateId(data, parent);
            }
            else if (featureId.Length == 0) {
                throw new ArgumentException("A feature ID can't be empty. Pass null to generate one.", nameof(featureId));
            }

            var features = data.featureId2feature;
            if (features.ContainsKey(featureId)) {
                throw new InvalidOperationException($"Feature ID '{featureId}' already belongs to a loaded feature.");
            }
            feature.Attach(featureId, parent);
            features.Add(featureId, feature);
        }

        // <prefix>#<n>, from one counter that only goes up, so no generated ID is reused.
        static string GenerateId(WorldInstance data, IFeatureParent parent) {
            var prefix = parent.generatedIdPrefix;
            if (string.IsNullOrEmpty(prefix)) {
                throw new InvalidOperationException($"{parent.GetType().Name} has no prefix for generated feature IDs.");
            }
            data.nextGeneratedFeatureId++;
            return $"{prefix}#{data.nextGeneratedFeatureId}";
        }
    }
}
