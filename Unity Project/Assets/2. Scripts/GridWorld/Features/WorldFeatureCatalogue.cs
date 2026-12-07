using System;
using System.Collections.Generic;

namespace GridWorld {
    /// <summary>
    /// The world feature types the root registers before the world loads, keyed by their data type.
    /// </summary>
    public class WorldFeatureCatalogue {
        Dictionary<Type, IWorldFeatureLoader> type2loader = new Dictionary<Type, IWorldFeatureLoader>();

        public void Register<TData>(WorldFeatureType<TData> featureType) where TData : WorldFeatureData {
            if (featureType == null) {
                throw new ArgumentNullException(nameof(featureType));
            }

            var loader = (IWorldFeatureLoader)featureType;
            if (type2loader.TryGetValue(loader.dataType, out var existing)) {
                throw new InvalidOperationException(
                    $"{loader.dataType.Name} already has a world feature type: {existing.GetType().Name}. Can't also register {featureType.GetType().Name}.");
            }
            type2loader[loader.dataType] = loader;
        }

        public bool Contains(Type dataType) {
            return type2loader.ContainsKey(dataType);
        }

        internal bool TryGet(Type dataType, out IWorldFeatureLoader loader) {
            return type2loader.TryGetValue(dataType, out loader);
        }

        internal IWorldFeatureLoader Get(Type dataType, string areaId) {
            if (!type2loader.TryGetValue(dataType, out var loader)) {
                throw new InvalidOperationException(
                    $"Area '{areaId}' has a {dataType.Name} record, but no world feature type is registered for it.");
            }
            return loader;
        }
    }
}
