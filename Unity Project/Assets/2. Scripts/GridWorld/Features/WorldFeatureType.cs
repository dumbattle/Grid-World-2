using System;

namespace GridWorld {
    /// <summary>
    /// Turns one kind of baked feature record into a loaded feature. Pass any dependencies to the
    /// constructor, and register an instance in the <see cref="WorldFeatureCatalogue"/>.
    /// </summary>
    public abstract class WorldFeatureType<TData> : IWorldFeatureLoader where TData : WorldFeatureData {
        Type IWorldFeatureLoader.dataType => typeof(TData);
        bool IWorldFeatureLoader.loadsWithWorld => loadsWithWorld;

        /// <summary>
        /// True for records that load once at startup and never unload, such as the player spawn.
        /// Their <see cref="Load"/> adds them under the global parent, and their area never loads them.
        /// </summary>
        protected virtual bool loadsWithWorld => false;

        LoadedFeature IWorldFeatureLoader.LoadRecord(FeatureLoadContext ctx, LoadedArea parent, AreaDataSO area, WorldFeatureData record) {
            var feature = Load(ctx, parent, area, (TData)record);
            if (feature == null) {
                throw new InvalidOperationException($"{GetType().Name} loaded a record in area '{area.areaId}' but returned no feature.");
            }
            return feature;
        }

        /// <summary>
        /// Checks the record, throwing on bad data with a message naming the area, then adds its
        /// state and returns the feature that remembers it. Unloading that feature must remove
        /// exactly what this added. Records hold area-local tiles: convert them with
        /// <see cref="AreaDataSO.ToWorldTile"/>.
        /// </summary>
        protected abstract LoadedFeature Load(FeatureLoadContext ctx, LoadedArea parent, AreaDataSO area, TData data);
    }
}
