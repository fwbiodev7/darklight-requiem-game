using UnityEngine;

namespace Darklight
{
    // A single whole pose owns the silhouette. The magic band travels independently,
    // so different hand and blade positions never overlap at the form change.
    internal sealed class DarklightStoriesReveal
    {
        public bool Active { get; private set; }
        public int From { get; private set; }
        public int To { get; private set; }
        public float Progress { get; private set; }
        public float Elapsed { get; private set; }
        public float Boundary { get; private set; }

        public void Present(SpriteRenderer body, int from, int to, int direction, float seconds, float duration, bool arcane = false)
        {
            From = from;
            To = to;
            Elapsed = seconds;
            Progress = Mathf.Clamp01(seconds / duration);
            Boundary = Mathf.Lerp(2.25f, -.12f, Mathf.SmoothStep(0f, 1f, Progress));
            int form = Progress < .52f ? from : to;
            Sprite idle;
            Active = arcane ? DarklightStoriesBank.TryArcaneIdle(direction, out idle, form)
                : DarklightStoriesBank.TryRevealPose(form, direction, out idle);
            if (!Active) return;
            int stance = Mathf.Clamp(Mathf.FloorToInt(Progress * 8f), 0, 7);
            body.sprite = DarklightStoriesBank.GuardPose(form, direction, arcane, stance, idle);
            DarklightWeaponRedesignBank.ApplyAuthoredOwnership(body, true);
        }

        public void Hide() => Active = false;
    }
}
