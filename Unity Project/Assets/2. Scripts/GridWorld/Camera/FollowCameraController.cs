using LPE;
using UnityEngine;

namespace GridWorld {
    /// <summary>
    /// Keeps an entity exactly centred, using the same blended position as its sprite.
    /// </summary>
    public class FollowCameraController : ICameraController {
        static readonly Vector2 tileCentre = new Vector2(0.5f, 0.5f);

        public readonly EntityID target;
        // Where the target last was, so the camera stays put once it's gone.
        Vector2 lastTarget;
        Vector2 lastView;

        public FollowCameraController(EntityID target) {
            this.target = target;
        }

        public Vector2 GetTarget(RenderContext ctx) {
            if (ctx.TryGetTile(target, out var tile)) {
                lastTarget = (Vector2)tile + tileCentre;
            }
            return lastTarget;
        }

        public Vector2 GetViewPosition(RenderContext ctx, float alpha) {
            if (ctx.TryGetBlendedPosition(target, alpha, out var position)) {
                lastView = position + tileCentre;
            }
            return lastView;
        }
    }
}
