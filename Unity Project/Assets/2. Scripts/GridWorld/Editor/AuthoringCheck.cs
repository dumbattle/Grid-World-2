using System.Collections.Generic;

namespace GridWorld {
    /// <summary>
    /// What applying or importing a file would do, worked out by its command's <c>Check</c> without
    /// changing anything: a short summary for the window's row, and the lines behind it.
    /// </summary>
    public class AuthoringCheck {
        public AuthoringCheckState state;
        public string summary;
        public List<string> details = new List<string>();

        public bool isPending => state != AuthoringCheckState.UpToDate;

        public static AuthoringCheck Of(AuthoringCheckState state, string summary, List<string> details = null) {
            return new AuthoringCheck { state = state, summary = summary, details = details ?? new List<string>() };
        }

        public static AuthoringCheck Failed(List<string> errors) {
            var summary = errors.Count == 1 ? "error" : $"{errors.Count} errors";
            return Of(AuthoringCheckState.Error, summary, new List<string>(errors));
        }
    }
}
