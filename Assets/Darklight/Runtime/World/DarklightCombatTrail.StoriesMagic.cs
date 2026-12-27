using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCombatTrail
    {
        const float ArcaneLifetime = DarklightArcaneBurstGeometry.Lifetime;
        DarklightStoriesMagicView storiesMagic;
        int arcaneSerial = -1;
        float arcaneReleasedAt = float.NegativeInfinity, arcaneSize, arcaneLift;
        uint arcanePulses;
        bool arcaneTwisted, arcaneUltimate;
        Vector3 arcaneOrigin;
        Vector2 arcaneHeading;
        internal DarklightStoriesReveal Reveal { get; set; }
        readonly Vector3[] magicPoints = new Vector3[TraceSize];
        readonly float[] magicAlpha = new float[TraceSize];

        void PresentStoriesMagic(SpriteRenderer body, CombatModel model, int weapon, int form, float intensity, float impactAge, Vector3? anchor)
        {
            if (storiesMagic == null)
            {
                var child = new GameObject("Stories authored magic");
                child.transform.SetParent(transform, false);
                storiesMagic = child.AddComponent<DarklightStoriesMagicView>();
            }
            storiesMagic.Sort(body.sortingLayerID, body.sortingOrder + 1);
            int bladeLayer = form == 2 && storiesMagic.HasLayer(DarklightStoriesMagicView.UltimateCut)
                ? DarklightStoriesMagicView.UltimateCut : 0;
            bool embeddedTrail = AuthoredBlade(body.sprite);
            storiesMagic.Hide(embeddedTrail ? 0 : bladeLayer == 0 ? DarklightStoriesMagicView.UltimateCut : 0);
            if (embeddedTrail) storiesMagic.Hide(DarklightStoriesMagicView.UltimateCut);
            else PresentMagicRibbon(bladeLayer, bladeTrace, bladeCount, BladeLife, .18f, intensity);
            PresentHorizontalWake(body, model, intensity);
            PresentArcaneBurst(body, model, weapon, form, intensity, anchor);
            PresentFormMagic(body, model, form, intensity);
            bool holdingGuard = model.State == CombatState.Parry;
            float rawGuard = Mathf.Clamp01(model.StateTime / .26f);
            // Keep the runic ward open while Q is held instead of fading out at 0.26s.
            float guardProgress = holdingGuard && model.StateTime > .14f
                ? .45f + .18f * Mathf.Sin(model.Clock * 6.0f) * .5f + .09f
                : rawGuard;
            float guardGlow = holdingGuard
                ? (model.StateTime > .14f ? .92f + .08f * Mathf.Sin(model.Clock * 6.0f) : Mathf.Sin(Mathf.PI * Mathf.Min(rawGuard, .5f)))
                : 0;
            bool arcaneGuard = weapon == DarklightRuinFistsProfile.WeaponIndex && holdingGuard;
            Vector2 guardDir = model.Facing.sqrMagnitude > .01f ? model.Facing.normalized : Vector2.down;
            Vector3 bodyCenter = body.transform.position + Vector3.up * DarklightArcaneBurstGeometry.VisualPalmHeight;
            Vector3 guardFallback = body.transform.position + Vector3.up * .92f +
                new Vector3(guardDir.x * .55f, guardDir.y * (guardDir.y < 0 ? .26f : .55f), 0f);
            bool validGuardAnchor = arcaneGuard && anchor.HasValue &&
                Vector2.Dot((Vector2)(anchor.Value - bodyCenter), guardDir) >= -.25f;
            Vector3 guardCenter = validGuardAnchor ? anchor.Value : guardFallback;
            bool runicGuard = arcaneGuard && form == 2;
            bool shield = runicGuard && storiesMagic.HasLayer(DarklightStoriesMagicView.Ward);
            storiesMagic.Rune(DarklightStoriesMagicView.Ward, guardProgress, guardCenter,
                Vector2.one * 1.64f, shield ? intensity * .92f : 0, behind: guardDir.y > .1f);
            storiesMagic.Cel(DarklightStoriesMagicView.WardTips,guardProgress,guardCenter,
                Vector2.one * 1.71f, shield ? guardGlow * intensity : 0, guardDir.y > .1f);
            if (shield) guardGlow = 0;
            storiesMagic.Stamp(2, guardCenter, new Vector2(2.12f, 1.3f), intensity * guardGlow * .86f,
                behind: arcaneGuard && guardDir.y > .65f);
            float phase = Mathf.Clamp01(impactAge / .23f);
            storiesMagic.Stamp(3, parryPoint, Vector2.one * Mathf.Lerp(.35f, 1.15f, phase),
                impactAge >= 0 && impactAge < .23f ? intensity * (1-phase) * (1-phase) : 0);
        }

        void PresentArcaneBurst(SpriteRenderer body, CombatModel model, int weapon, int form, float intensity, Vector3? hand)
        {
            bool arcane = weapon == DarklightRuinFistsProfile.WeaponIndex;
            var attack = arcane && (model.State == CombatState.Attack || model.ActiveThisTick) ? model.Attack : null;
            float sinceContact = attack != null ? DarklightAttackFrameTiming.PresentationTime(model) - attack.startup : -1;
            float charge = 0;
            if (arcane && model.State == CombatState.Charging)
                charge = Mathf.Clamp01(model.StateTime / Mathf.Max(.03f, model.Loadout?.charged?.chargeSeconds ?? .4f));
            else if (attack != null)
                charge = sinceContact < 0 ? Mathf.InverseLerp(0, attack.startup, model.StateTime)
                    : 1 - Mathf.Clamp01(sinceContact / .024f);

            Vector2 axis = model.Facing.sqrMagnitude > .01f ? model.Facing.normalized : Vector2.down;
            Vector3 chestOrigin = body.transform.position + Vector3.up * DarklightArcaneBurstGeometry.VisualPalmHeight;
            Vector2 fallbackOff = DarklightArcaneBurstGeometry.PalmFloorOffset(axis);
            if (axis.y < 0f) fallbackOff.y *= .28f;
            Vector3 palmFallback = chestOrigin + (Vector3)fallbackOff;
            bool validPalm = hand.HasValue &&
                Vector2.Dot((Vector2)(hand.Value - chestOrigin), axis) >= -.25f;
            Vector3 palm = validPalm ? hand.Value : palmFallback;
            bool authoredCharge = storiesMagic.HasLayer(DarklightStoriesMagicView.ArcaneGather);
            int gatherFrame = sinceContact >= 0 ? 3 : charge >= .55f ? 2 : 1;
            bool readySpark = arcane && attack == null && model.State == CombatState.Neutral && hand.HasValue && Reveal?.Active != true;
            bool preparing = arcane && (model.State == CombatState.Charging || (attack != null && sinceContact < 0));
            float spark = .63f + .09f * Mathf.Sin(model.Clock * 4.2f);
            float readySize = form == 2 ? .54f : form == 1 ? .49f : .44f;
            float chargeEase = Mathf.SmoothStep(0, 1, charge);
            Vector2 gatherSize = Vector2.one * Mathf.Lerp(readySize, .83f, chargeEase);
            float gatherAlpha = (readySpark || preparing ? Mathf.Lerp(spark, .9f, chargeEase) : .9f * chargeEase) * intensity;
            bool rearCharge = axis.y > .1f;
            storiesMagic.Rune(DarklightStoriesMagicView.Orbit, chargeEase, palm, Vector2.one * 1.12f,
                preparing && form == 2 ? intensity : 0, behind: rearCharge);
            bool full = preparing && form == 2 && model.State == CombatState.Charging;
            storiesMagic.Cel(DarklightStoriesMagicView.Focus, Mathf.Repeat(model.Clock*1.5f,1), palm,
                Vector2.one*1.22f, full ? chargeEase*intensity*.8f : 0, rearCharge);
            storiesMagic.Stamp(4, palm, gatherSize, authoredCharge ? 0 : gatherAlpha, behind: rearCharge);
            storiesMagic.Stamp(DarklightStoriesMagicView.ArcaneGather, palm, gatherSize, gatherAlpha,
                axis: axis, behind: rearCharge, region: ArcaneFrame(gatherFrame, 2));

            bool firstPulse = arcaneSerial != model.AttackSerial;
            uint pulses = attack == null ? 0u : model.ContactPulses;
            if (!arcane || model.State == CombatState.Dead)
                arcaneReleasedAt = float.NegativeInfinity;
            else if (attack != null && sinceContact >= 0 && (firstPulse || (pulses & ~arcanePulses) != 0))
            {
                // Capture each release once, even if the combat tick is shown across multiple frames.
                arcaneSerial = model.AttackSerial;
                arcanePulses = (firstPulse ? 0u : arcanePulses) | pulses | 1u;
                arcaneReleasedAt = visualTime - (firstPulse ? Mathf.Min(sinceContact, .025f) : 0);
                arcaneOrigin = palm;
                arcaneHeading = axis;
                arcaneTwisted = DarklightStoriesBank.UsesBraidedArcanePulse(attack);
                arcaneUltimate = form == 2;
                if (arcaneUltimate)
                    DarklightRemaster.ContactLight(palm, DarklightRemaster.UltimateLokiEmerald, .38f * intensity, 3.4f, .12f);
                arcaneLift = attack.ruinStrike switch
                {
                    DarklightRuinStrike.Uppercut => .30f,
                    DarklightRuinStrike.AerialSlam => -.28f,
                    DarklightRuinStrike.GroundSlam => -.18f,
                    _ => 0
                };
                arcaneSize = DarklightArcaneBurstGeometry.Scale(attack, form);
            }

            float age = visualTime - arcaneReleasedAt;
            bool visible = age >= 0 && age < ArcaneLifetime;
            float phase = visible ? age / ArcaneLifetime : 0;
            float advance = Mathf.SmoothStep(0, 1, Mathf.Clamp01(phase * 1.65f));
            DarklightArcaneBurstGeometry.Sample(arcaneOrigin, arcaneHeading, arcaneSize, arcaneTwisted, phase,
                out Vector2 center2D, out Vector2 size);
            Vector3 center = new Vector3(center2D.x, center2D.y, arcaneOrigin.z) + Vector3.up * arcaneLift * advance;
            float alpha = visible ? intensity * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.57f, 1, phase))) : 0;
            bool useTimeline = arcaneUltimate && storiesMagic.HasLayer(DarklightStoriesMagicView.ArcaneTimeline);
            bool useTwist = !useTimeline && arcaneTwisted && storiesMagic.HasLayer(DarklightStoriesMagicView.ArcaneTwist);
            bool authoredFlight = useTimeline || useTwist || storiesMagic.HasLayer(DarklightStoriesMagicView.ArcaneFlight);
            int frame = Mathf.Min(5, (int)(phase * 6));
            Rect region = ArcaneFrame(frame, 3);
            bool rearFlight = arcaneHeading.y > .1f;
            storiesMagic.Rune(DarklightStoriesMagicView.Bolt, phase, center, size,
                arcaneUltimate ? alpha * .48f : 0, arcaneHeading, rearFlight);
            storiesMagic.Stamp(DarklightStoriesMagicView.ArcaneFlight, center, size, useTimeline || useTwist ? 0 : alpha,
                axis: arcaneHeading, behind: rearFlight, region: region);
            storiesMagic.Stamp(DarklightStoriesMagicView.ArcaneTwist, center, size, useTwist ? alpha : 0,
                axis: arcaneHeading, behind: rearFlight, region: region);
            storiesMagic.Stamp(DarklightStoriesMagicView.ArcaneTimeline, center, size, useTimeline ? alpha : 0,
                axis: arcaneHeading, behind: rearFlight, region: region);
            // Impact belongs to release position; it must not ride the travelling bolt.
            // Keep north-facing release flashes behind the intact character silhouette.
            float releaseFlash = visible ? 1 - Mathf.Clamp01(age / .075f) : 0;
            storiesMagic.Stamp(DarklightStoriesMagicView.ArcaneImpact, arcaneOrigin,
                Vector2.one * Mathf.Lerp(.28f, .62f, 1 - releaseFlash),
                releaseFlash * releaseFlash * intensity * .72f, behind: rearFlight);
            storiesMagic.Stamp(5, center, size, authoredFlight ? 0 : alpha * (1 - Mathf.InverseLerp(.32f, .58f, phase)),
                axis: arcaneHeading, behind: rearFlight);
            storiesMagic.Stamp(6, center, size, authoredFlight ? 0 : alpha * Mathf.InverseLerp(.32f, .58f, phase),
                axis: arcaneHeading, behind: rearFlight);
        }

        static Rect ArcaneFrame(int frame, int rows)
        {
            float height = 1f / rows;
            return new Rect(frame % 2 * .5f, 1 - (frame / 2 + 1) * height, .5f, height);
        }

        void PresentFormMagic(SpriteRenderer body, CombatModel model, int form, float intensity)
        {
            var game = DarklightCampaign.Instance;
            bool alive = model.State != CombatState.Dead;
            Vector3 floor = body.transform.position;
            Vector3 center = floor + Vector3.up * 1.36f;
            bool revealing = alive && Reveal?.Active == true;
            int auraForm = revealing ? (Reveal.To > 0 ? Reveal.To : Reveal.From) : form;
            float pulse = ((auraForm == 2 ? .69f : .57f) + .077f * Mathf.Sin(model.Clock * 5.24f)) * intensity;
            if (revealing)
            {
                pulse *= Reveal.To == 0 ? 1 - Reveal.Progress : Mathf.InverseLerp(.78f, 1, Reveal.Progress);
                if (Reveal.To == 2)
                    pulse += .05f * intensity * Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.52f, 1f, Reveal.Progress));
            }
            storiesMagic.Stamp(7, floor + Vector3.up * .515f, new Vector2(2.28f, 1.07f),
                alive && auraForm == 1 ? pulse : 0, behind: true);
            // Keep Ultimate Loki free of the green aura filter/swirls; only his particles remain.
            storiesMagic.Stamp(8, floor + Vector3.up * .935f, new Vector2(2.46f, 1.91f), 0, behind: true);
            bool ascending = revealing && Reveal.To == 2;
            float progress = ascending ? Reveal.Progress : 0;
            float cycle = Mathf.Repeat(model.Clock * .88f, 1f);
            storiesMagic.Cel(DarklightStoriesMagicView.Mantle, cycle, floor + Vector3.up*1.22f,
                new Vector2(2.9f,2.6f), 0);
            float rise = ascending ? Mathf.Sin(progress*Mathf.PI)*intensity : 0;
            storiesMagic.Cel(DarklightStoriesMagicView.Diadem, progress, floor + Vector3.up*2.28f,
                Vector2.one*2.35f, rise);
            storiesMagic.Cel(DarklightStoriesMagicView.Wake, cycle, floor + Vector3.up*.08f,
                new Vector2(2.8f,.87f), ascending ? rise : 0);
            storiesMagic.Rune(DarklightStoriesMagicView.Crown, progress, floor + Vector3.up * (.18f + progress * 1.87f),
                new Vector2(2.6f, .92f), ascending ? intensity * Mathf.Sin(progress * Mathf.PI) : 0);
            if (revealing)
            {
                PresentRevealBand(body, intensity * .44f);
                if (Reveal.To == 2)
                    DarklightRemaster.ContactLight(body.transform.position + Vector3.up * 1.0f,
                        DarklightRemaster.UltimateLokiEmerald, .42f * intensity, 4.2f, .10f);
            }
            else
            {
                storiesMagic.Hide(10);
                storiesMagic.Hide(DarklightStoriesMagicView.UltimateBand);
            }

            float transition = alive && !revealing && game?.Transforming == true
                ? Mathf.Sin(Mathf.PI * game.TransformationProgress) : 0;
            float size = Mathf.Lerp(1.45f, 3.32f, Mathf.Clamp01(transition));
            storiesMagic.Stamp(9, center, Vector2.one * size, transition * intensity * .80f, behind: true);
        }

        void PresentRevealBand(SpriteRenderer body, float intensity)
        {
            float p = Reveal.Progress;
            Vector3 band = body.transform.TransformPoint(new Vector3(0, Reveal.Boundary, 0));
            float bodyWidth = Mathf.Lerp(1.75f, 3.04f, Mathf.Sin(Mathf.PI * p));
            float opacity = Mathf.SmoothStep(0, 1, Mathf.Clamp01(p / .10f)) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.78f, 1, p)));
            if (Reveal.To == 0) opacity *= 1 - .65f * p;
            int bandLayer = (Reveal.From == 2 || Reveal.To == 2) &&
                storiesMagic.HasLayer(DarklightStoriesMagicView.UltimateBand) ? DarklightStoriesMagicView.UltimateBand : 10;
            storiesMagic.Hide(bandLayer == 10 ? DarklightStoriesMagicView.UltimateBand : 10);
            storiesMagic.Stamp(bandLayer, band, new Vector2(bodyWidth, .52f), opacity * intensity);

            // Small anchored strands become separated motes in the wake.
            if (opacity <= .015f) return;
            for (int i = 0; i < 9; i++)
            {
                float life = .16f + i % 4 * .07f;
                float age = Mathf.Repeat(Reveal.Elapsed + i * .041f, life);
                float fraction = age / life;
                float x = Mathf.Lerp(-.34f, .34f, i / 8f);
                float sway = Mathf.Sin(i * 2.1f + Reveal.Elapsed * 7f);
                Vector3 point = band - transform.position + new Vector3(
                    (x + sway * fraction * .08f) * bodyWidth,
                    Mathf.Lerp(.025f, .40f, fraction) * (i % 2 == 0 ? 1 : -.45f), 0);
                Vector3 stem = new Vector3(.021f + i % 3 * .010f, sway * .016f, 0);
                float strength = opacity * intensity * Mathf.Sin(Mathf.PI * fraction) * .62f;
                Thread(point - stem, point + stem, .005f + i % 3 * .0015f, strength);
            }
        }

        void PresentHorizontalWake(SpriteRenderer body, CombatModel model, float intensity)
        {
            if (dodgeCount < 2)
            {
                storiesMagic.Stamp(1, Vector3.zero, Vector2.zero, 0);
                return;
            }

            Sample head = dodgeTrace[dodgeCount - 1];
            Sample tail = head;
            for (int i = dodgeCount - 2; i >= 0; i--)
            {
                float age = visualTime - dodgeTrace[i].Time;
                if (age > .12f) break;
                tail = dodgeTrace[i];
            }

            Vector3 travel = head.Position - tail.Position;
            Vector2 direction = travel.sqrMagnitude > .0025f ? ((Vector2)travel).normalized : model.DodgeDirection.normalized;
            float span = Mathf.Clamp(travel.magnitude, .08f, 1.1f);
            float ageFactor = 1 - Mathf.Clamp01((visualTime - head.Time) / WakeLife);
            // The mark stays horizontal while its point of release follows the actual world-space wake.
            Vector3 center = head.Position - (Vector3)direction * (span * .46f + .31f);
            center.z = body.transform.position.z;
            center -= Vector3.up * .23f;
            center -= Vector3.right * (.50f * (1 - Mathf.Abs(direction.x)));
            float width = 1.53f + span * .83f;
            storiesMagic.Stamp(1, center, new Vector2(width, width * .25f),
                intensity * .82f * ageFactor * ageFactor, direction.x < -.12f, behind: true);
        }

        void PresentMagicRibbon(int layer, Sample[] trace, int count, float life, float halfWidth, float intensity)
        {
            for (int i = 0; i < count; i++)
            {
                magicPoints[i] = trace[i].Position;
                magicAlpha[i] = intensity * Mathf.Pow(1-Mathf.Clamp01((visualTime-trace[i].Time)/life), .7f);
            }
            storiesMagic.Ribbon(layer, magicPoints, magicAlpha, count, halfWidth);
        }
    }
}
