using System;
using System.Collections.Generic;

namespace GridWorld {
    /// <summary>
    /// The <see cref="AuthoringWindow"/>'s filters. The search matches area IDs and file names, and
    /// an area whose ID matches shows all its files. A pending file is one whose check found
    /// something to do or a problem, or that hasn't been checked, so "only pending" hides nothing
    /// before the first check.
    /// </summary>
    [Serializable]
    public class AuthoringFilter {
        public string search = "";
        public bool onlyAreasWithFiles = true;
        public bool onlyPending;

        public bool Matches(string text) {
            return string.IsNullOrEmpty(search) || (text != null && text.IndexOf(search.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);
        }

        /// <summary>The area's spec and edit files to show, or null to hide the area.</summary>
        public List<AuthoringFile> FilesToShow(AuthoringArea area, Func<AuthoringFile, bool> isPending) {
            bool areaMatches = Matches(area.areaId);
            var shown = new List<AuthoringFile>();
            foreach (var file in area.specs) {
                // A spec for an area that isn't built always has something to do.
                if (Shows(file, areaMatches, area.exists ? isPending : f => true)) {
                    shown.Add(file);
                }
            }
            foreach (var file in area.edits) {
                if (Shows(file, areaMatches, isPending)) {
                    shown.Add(file);
                }
            }
            if (shown.Count > 0) {
                return shown;
            }
            bool showEmpty = areaMatches && !onlyAreasWithFiles && !onlyPending;
            return showEmpty ? shown : null;
        }

        /// <summary>For files outside an area: dialogue and asset files, and files that can't go under one.</summary>
        public bool Shows(AuthoringFile file, Func<AuthoringFile, bool> isPending) {
            return Shows(file, false, isPending);
        }

        bool Shows(AuthoringFile file, bool areaMatches, Func<AuthoringFile, bool> isPending) {
            if (!areaMatches && !Matches(file.name)) {
                return false;
            }
            return !onlyPending || file.error != null || isPending(file);
        }
    }
}
