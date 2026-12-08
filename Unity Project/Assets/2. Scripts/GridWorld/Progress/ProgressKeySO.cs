using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Names one progress value, such as a story flag or a count of battles won. The ID is the save
    /// key, so renaming the asset doesn't lose the value. Values only go up, and one never set reads 0.
    /// </summary>
    [CreateAssetMenu(menuName = "Grid World/Progress Key", fileName = "ProgressKey")]
    public class ProgressKeySO : ScriptableObject {
        [Tooltip("Saved under this, so keep it once the game ships. Letters, digits, '_' and '-', unique ignoring case.")]
        [SerializeField] string id = "";

        public string keyId => id;
    }
}
