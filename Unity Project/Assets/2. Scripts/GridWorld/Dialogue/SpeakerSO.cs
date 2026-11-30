using System;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Who's talking: the name in the text box's name tab and the icon beside the text. Either can be
    /// left empty. An entity's definition names its speaker, and a dialogue or page can replace it.
    /// </summary>
    [CreateAssetMenu(menuName = "Grid World/Speaker", fileName = "Speaker")]
    public class SpeakerSO : ScriptableObject {
        [Tooltip("Shown in the name tab. Leave empty for no name.")]
        [SerializeField] string displayName = "";
        [Tooltip("Shown when a page picks no expression, or one this speaker doesn't have. Leave empty for no icon.")]
        [SerializeField] Sprite defaultIcon;
        [Tooltip("Other icons, which a page picks by name.")]
        [SerializeField] SpeakerExpression[] expressions = new SpeakerExpression[0];
        [Tooltip("Plays as this speaker's letters appear. Empty uses the text box's default blip.")]
        [SerializeField] AudioClip textBlip;

        public string speakerName => displayName;
        public Sprite icon => defaultIcon;
        public AudioClip blip => textBlip;

        /// <summary>
        /// The icon for an expression, compared ignoring case. An empty expression gives the default
        /// icon. One this speaker doesn't have also gives the default icon, but returns false.
        /// </summary>
        public bool TryGetIcon(string expression, out Sprite sprite) {
            sprite = defaultIcon;
            if (string.IsNullOrEmpty(expression)) {
                return true;
            }
            if (expressions == null) {
                return false;
            }
            foreach (var candidate in expressions) {
                if (candidate != null && string.Equals(candidate.expressionName, expression, StringComparison.OrdinalIgnoreCase)) {
                    sprite = candidate.expressionIcon;
                    return true;
                }
            }
            return false;
        }
    }
}
