using System;
using System.Collections.Generic;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Every area's ID, world bounds, active flag, and loaded flag, by index in the order startup
    /// added them. An area is loaded while its features are. Logic reads these flags, never whether
    /// the area's scene is actually loaded.
    /// </summary>
    public class WorldAreas {
        List<string> ids = new List<string>();
        List<RectInt> bounds = new List<RectInt>();
        List<Vector2Int> offsets = new List<Vector2Int>();
        List<bool> active = new List<bool>();
        List<bool> loaded = new List<bool>();

        public int count => ids.Count;

        public void Add(string id, RectInt worldBounds, Vector2Int offset = default) {
            if (string.IsNullOrEmpty(id)) {
                throw new ArgumentException("An area needs an ID.", nameof(id));
            }
            if (ids.Contains(id)) {
                throw new InvalidOperationException($"Area '{id}' was added twice.");
            }

            ids.Add(id);
            bounds.Add(worldBounds);
            offsets.Add(offset);
            active.Add(false);
            loaded.Add(false);
        }

        /// <summary>What to add to the area's local tiles to get world tiles. Zero for outdoor areas.</summary>
        public Vector2Int GetOffset(int index) {
            return offsets[index];
        }

        /// <summary>The index of the area with this ID, or -1. IDs are compared exactly.</summary>
        public int IndexOf(string id) {
            return ids.IndexOf(id);
        }

        public string GetId(int index) {
            return ids[index];
        }

        public RectInt GetBounds(int index) {
            return bounds[index];
        }

        public bool IsActive(int index) {
            return active[index];
        }

        public void SetActive(int index, bool value) {
            active[index] = value;
        }

        public bool IsLoaded(int index) {
            return loaded[index];
        }

        public void SetLoaded(int index, bool value) {
            loaded[index] = value;
        }

        /// <summary>The index of the area holding <paramref name="tile"/>, or -1 if none does.</summary>
        public int IndexOf(Vector2Int tile) {
            for (int i = 0; i < bounds.Count; i++) {
                if (bounds[i].Contains(tile)) {
                    return i;
                }
            }
            return -1;
        }
    }
}
