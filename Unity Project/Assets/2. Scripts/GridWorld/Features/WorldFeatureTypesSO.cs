using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Builds the world feature catalogue, for the root at startup and for the Editor's load check.
    /// A world data asset with none uses the built-in types. A game subclasses it to add its own
    /// types, calling the base first, and adds a <c>CreateAssetMenu</c> to its subclass.
    /// </summary>
    public class WorldFeatureTypesSO : ScriptableObject {
        public WorldFeatureCatalogue BuildCatalogue() {
            var catalogue = new WorldFeatureCatalogue();
            Register(catalogue);
            return catalogue;
        }

        /// <summary>Registers the built-in types. Pass dependencies from serialized fields.</summary>
        protected virtual void Register(WorldFeatureCatalogue catalogue) {
            RegisterBuiltIn(catalogue);
        }

        public static void RegisterBuiltIn(WorldFeatureCatalogue catalogue) {
            catalogue.Register(new PlayerSpawnFeatureType());
            catalogue.Register(new NpcFeatureType());
            catalogue.Register(new SpawnZoneFeatureType<SpawnZoneData>());
            catalogue.Register(new InteractTileFeatureType());
            catalogue.Register(new TriggerFeatureType());
            catalogue.Register(new DoorFeatureType());
        }
    }
}
