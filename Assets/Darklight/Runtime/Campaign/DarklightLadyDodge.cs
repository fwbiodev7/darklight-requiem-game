using System;
using UnityEngine;

namespace Darklight
{
    /// <summary>
    /// Chooses the side step that takes the archer out of a projectile's line without ever
    /// sending her into geometry. The wall test arrives as a delegate, so the decision stays
    /// pure and verifiable in EditMode with no scene, body or frame.
    /// </summary>
    public static class DarklightLadyDodge
    {
        public const float DefaultReach = 1.2f;

        /// <summary>
        /// Side step away from the flight path. Prefers the side she already occupies (crossing
        /// the arrow reads as a stumble), flips once when that side is blocked, and reports false
        /// instead of inventing a step into a wall.
        /// </summary>
        public static bool TryStep(Vector2 self, Vector2 threatPosition, Vector2 threatDirection,
            float preferredSide, float reach, Func<Vector2, Vector2, bool> clear, out Vector2 step)
        {
            step = Vector2.zero;
            if (threatDirection.sqrMagnitude <= .0001f) return false;
            Vector2 heading = threatDirection.normalized;
            Vector2 perpendicular = new Vector2(-heading.y, heading.x);
            float side = Mathf.Abs(preferredSide) > .01f ? Mathf.Sign(preferredSide) : 1f;
            float lateral = Vector2.Dot(self - threatPosition, perpendicular);
            if (Mathf.Abs(lateral) > .01f) side = Mathf.Sign(lateral);
            float distance = Mathf.Max(.2f, reach);
            if (TryCandidate(self, perpendicular * side, distance, clear, out step)) return true;
            if (TryCandidate(self, -perpendicular * side, distance, clear, out step)) return true;
            step = Vector2.zero;
            return false;
        }

        static bool TryCandidate(Vector2 self, Vector2 direction, float distance, Func<Vector2, Vector2, bool> clear, out Vector2 step)
        {
            step = direction.normalized;
            return clear == null || clear(self, self + step * distance);
        }
    }
}
