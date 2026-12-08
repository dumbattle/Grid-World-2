using System.Collections.Generic;

namespace GridWorld {
    /// <summary>An area in the <see cref="AuthoringWindow"/>, with the spec and edit files that name it.</summary>
    public class AuthoringArea {
        public string areaId;
        public string scenePath;
        public bool interior;
        /// <summary>False for an area that only a spec names, which Build would create.</summary>
        public bool exists;
        public List<AuthoringFile> specs = new List<AuthoringFile>();
        public List<AuthoringFile> edits = new List<AuthoringFile>();
    }
}
