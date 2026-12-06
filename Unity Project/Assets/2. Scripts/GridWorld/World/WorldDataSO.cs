using System.Collections.Generic;
using UnityEngine;

namespace GridWorld {
    [CreateAssetMenu(fileName = "WorldData", menuName = "Grid World/World Data")]
    public class WorldDataSO : ScriptableObject {
        [SerializeField] WorldSettingsSO worldSettings;
        [SerializeField] TilePropertyTableSO tilePropertyTable;
        [Tooltip("Builds the feature type catalogue. Leave empty to use only the built-in types.")]
        [SerializeField] WorldFeatureTypesSO featureTypes;
        // The bake adds each area it bakes.
        [SerializeField] List<AreaDataSO> areaList = new List<AreaDataSO>();

        public WorldSettingsSO settings => worldSettings;
        public TilePropertyTableSO tileProperties => tilePropertyTable;
        public IReadOnlyList<AreaDataSO> areas => areaList;

        /// <summary>A new catalogue from the feature types asset, or of the built-in types if there's none.</summary>
        public WorldFeatureCatalogue BuildFeatureCatalogue() {
            if (featureTypes != null) {
                return featureTypes.BuildCatalogue();
            }
            var catalogue = new WorldFeatureCatalogue();
            WorldFeatureTypesSO.RegisterBuiltIn(catalogue);
            return catalogue;
        }

        /// <summary>For the bake. Returns false if the area was already listed.</summary>
        public bool AddArea(AreaDataSO area) {
            if (area == null || areaList.Contains(area)) {
                return false;
            }
            areaList.Add(area);
            return true;
        }

        /// <summary>For deleting an area. Returns false if the area wasn't listed.</summary>
        public bool RemoveArea(AreaDataSO area) {
            return areaList.Remove(area);
        }
    }
}
