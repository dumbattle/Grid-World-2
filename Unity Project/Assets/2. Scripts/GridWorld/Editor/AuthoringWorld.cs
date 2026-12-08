using System.Collections.Generic;

namespace GridWorld {
    /// <summary>A world data asset in the <see cref="AuthoringWindow"/>, with its areas.</summary>
    public class AuthoringWorld {
        public string path;
        public string name;
        public List<AuthoringArea> areas = new List<AuthoringArea>();
    }
}
