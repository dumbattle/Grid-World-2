using System;
using UnityEngine;

namespace GridWorld {
    /// <summary>One of a speaker's icons, which a dialogue page picks by name.</summary>
    [Serializable]
    public class SpeakerExpression {
        [Tooltip("What pages call it, such as 'happy'. Compared ignoring case.")]
        [SerializeField] string name = "";
        [SerializeField] Sprite icon;

        public string expressionName => name;
        public Sprite expressionIcon => icon;
    }
}
