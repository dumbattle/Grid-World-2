using System;
using System.Collections.Generic;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Places interiors in the world. They're authored at their own origin, so the bake gives each
    /// one an offset: a row below the lowest outdoor area, sorted by area ID, with a gap wide enough
    /// that an interior never activates another area.
    /// </summary>
    public static class InteriorLayout {
        /// <summary>
        /// The gap around each interior: the view's longer side plus the deactivate margin, which is
        /// more than area activation can reach. Uses the default settings when there are none.
        /// </summary>
        public static int GapFor(WorldSettingsSO settings) {
            var view = settings != null ? settings.viewTiles : new Vector2Int(15, 11);
            int margin = settings != null ? settings.deactivateMarginTiles : 8;
            return Mathf.Max(view.x, view.y) + margin;
        }

        /// <summary>
        /// The offset for each area, in the same order. Outdoor areas keep theirs. Missing areas get
        /// zero and are skipped.
        /// </summary>
        public static Vector2Int[] Compute(IReadOnlyList<AreaDataSO> areas, int gap) {
            if (gap < 1) {
                throw new ArgumentOutOfRangeException(nameof(gap), "Interiors need a gap of at least 1 tile, or they'd touch.");
            }

            var offsets = new Vector2Int[areas.Count];
            var interiors = new List<int>();
            bool anyOutdoor = false;
            int minX = 0;
            int minY = 0;

            for (int i = 0; i < areas.Count; i++) {
                var area = areas[i];
                if (area == null) {
                    continue;
                }
                if (area.isInterior) {
                    interiors.Add(i);
                    continue;
                }

                offsets[i] = area.offset;
                var bounds = area.worldBounds;
                minX = anyOutdoor ? Mathf.Min(minX, bounds.xMin) : bounds.xMin;
                minY = anyOutdoor ? Mathf.Min(minY, bounds.yMin) : bounds.yMin;
                anyOutdoor = true;
            }

            // Sorted by ID, so the layout doesn't depend on the order areas were baked in.
            interiors.Sort((a, b) => string.CompareOrdinal(areas[a].areaId, areas[b].areaId));

            // Every interior's top edge lines up, a gap below the outdoor areas.
            int top = minY - gap;
            int x = minX;
            for (int i = 0; i < interiors.Count; i++) {
                var area = areas[interiors[i]];
                var local = area.localBounds;
                offsets[interiors[i]] = new Vector2Int(x - local.xMin, top - local.height - local.yMin);
                x += local.width + gap;
            }
            return offsets;
        }
    }
}
