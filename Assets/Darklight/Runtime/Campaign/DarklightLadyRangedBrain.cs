using UnityEngine;

namespace Darklight
{
    /// <summary>What the archer wants to do this tick. Pure data: no engine dependency beyond Vector2.</summary>
    public enum LadyRangedState { Hold, FollowPlayer, Advance, Retreat, Flank, Fire, Staggered, Dodge }

    /// <summary>Everything the brain is allowed to know. The caller reads the world; the brain never does.</summary>
    public struct LadyRangedInput
    {
        public Vector2 self, player, target;
        public bool hasTarget;
        public bool lineClear;        // direct sight to the target
        public bool targetReserved;   // the player is already committed to this target
        public bool cooldownReady;
        public bool recentlyHurt;
        public float followDistance;  // how close she keeps to Fabius when there is nothing to shoot
        public float idealMin, idealMax, range;
        public float flankSign;       // +1 / -1, owned by the caller so the side does not flip every tick
        // Side step the caller already validated against walls; zero means there is nowhere safe to go.
        public Vector2 dodgeStep;
    }

    public struct LadyRangedOutput
    {
        public LadyRangedState state;
        public Vector2 move;          // desired direction, already normalised (or zero)
        public bool fire;
    }

    /// <summary>
    /// Ranged-ally tactics as a pure function.
    /// Kept out of MonoBehaviour on purpose: distance bands, retreat, flanking and the fire window
    /// are then verifiable in EditMode without a scene, a body or a frame.
    /// </summary>
    public static class DarklightLadyRangedBrain
    {
        public const float DefaultIdealMin = 3.0f;
        public const float DefaultIdealMax = 6.0f;
        public const float DefaultRange = 4.8f;
        public const float DefaultFollowDistance = 2.6f;

        public static LadyRangedOutput Evaluate(in LadyRangedInput input)
        {
            var result = new LadyRangedOutput();
            if (input.recentlyHurt)
            {
                // Damage interrupts the shot and pushes her off the target; she never trades while staggering.
                result.state = LadyRangedState.Staggered;
                result.move = Away(input.self, input.target);
                return result;
            }

            // An incoming shot outranks everything except being staggered: she steps aside first
            // and only resumes the duel once the arrow has passed. The caller validates the side
            // step against real walls before offering it, so she never dodges into geometry.
            if (input.dodgeStep.sqrMagnitude > .0001f)
            {
                result.state = LadyRangedState.Dodge;
                result.move = input.dodgeStep.normalized;
                return result;
            }

            if (!input.hasTarget)
            {
                Vector2 toPlayer = input.player - input.self;
                float distanceToPlayer = toPlayer.magnitude;
                if (distanceToPlayer > input.followDistance)
                {
                    result.state = LadyRangedState.FollowPlayer;
                    result.move = toPlayer / distanceToPlayer;
                }
                else result.state = LadyRangedState.Hold;
                return result;
            }

            Vector2 toTarget = input.target - input.self;
            float distance = toTarget.magnitude;
            if (distance <= 0.0001f)
            {
                result.state = LadyRangedState.Hold;
                return result;
            }
            Vector2 towardTarget = toTarget / distance;

            // Fire band: far enough to be safe, close enough to matter, sight clear and not stealing the player's kill.
            bool inBand = distance >= input.idealMin && distance <= input.idealMax;
            bool canFire = inBand && input.lineClear && input.cooldownReady && !input.targetReserved &&
                distance <= input.range;
            if (canFire)
            {
                result.state = LadyRangedState.Fire;
                result.fire = true;
                return result;
            }

            // Too close: back off, but keep facing the threat.
            if (distance < input.idealMin)
            {
                result.state = LadyRangedState.Retreat;
                result.move = -towardTarget;
                return result;
            }

            // Sight blocked: step sideways instead of walking into the obstacle.
            if (!input.lineClear)
            {
                result.state = LadyRangedState.Flank;
                float sign = input.flankSign >= 0f ? 1f : -1f;
                result.move = new Vector2(-towardTarget.y, towardTarget.x) * sign;
                return result;
            }

            // Out of band with sight: close the gap.
            if (distance > input.idealMax)
            {
                result.state = LadyRangedState.Advance;
                result.move = towardTarget;
                return result;
            }

            // Inside the band but the shot is not allowed yet (cooldown or reserved target): hold ground.
            result.state = LadyRangedState.Hold;
            return result;
        }

        static Vector2 Away(Vector2 self, Vector2 threat)
        {
            Vector2 delta = self - threat;
            float length = delta.magnitude;
            return length > 0.0001f ? delta / length : Vector2.zero;
        }
    }
}
