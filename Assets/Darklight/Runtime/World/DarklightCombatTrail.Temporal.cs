using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCombatTrail
    {
        const int TraceSize = 16;
        const float BladeLife = .22f;
        const float WakeLife = .28f;
        static readonly Color TemporalCore = new(.91f, 1f, .78f);
        static readonly Color TemporalBody = new(.37f, 1f, .18f);
        static readonly Color TemporalGlow = new(.06f, .58f, .16f);
        static readonly float[] GuardDepth = { .62f, .79f, .95f, .78f, .61f, .78f, .95f, .79f };

        struct Sample
        {
            public Vector3 Position;
            public float Time;
        }

        readonly Sample[] bladeTrace = new Sample[TraceSize];
        readonly Sample[] dodgeTrace = new Sample[TraceSize];
        int bladeCount, dodgeCount, temporalSerial = -1;
        CombatModel temporalModel;
        CombatState temporalState;
        float priorStateTime, visualTime, parryAt = float.NegativeInfinity;
        Vector3 parryPoint;
        Vector3? lastBladeTip;
        bool bladeStarted;
        int bladeForm = -1;
        int bladeDirection = -1;
        Sprite lastBladeArt;
        bool authoredBlade;
        bool AuthoredBlade(Sprite art)
        {
            if (!ReferenceEquals(lastBladeArt,art))
            {
                lastBladeArt=art;
                authoredBlade=DarklightStoriesBank.HasEmbeddedTrail(art);
            }
            return authoredBlade;
        }
        Vector2 parryNormal;

        public void QueueTemporalParry(Vector2 contact, Vector2 normal)
        {
            if (temporalModel == null) return;
            parryPoint = contact;
            parryNormal = normal.sqrMagnitude > .0001f ? normal.normalized : Vector2.up;
            parryAt = visualTime;
        }

        public void ClearTemporalPresentation()
        {
            if (storiesMagic != null) storiesMagic.Hide();
            temporalModel = null;
            dodgeCount = 0;
            temporalSerial = -1;
            arcaneSerial = -1;
            arcaneReleasedAt = float.NegativeInfinity;
            ClearBladeTrace();
            parryAt = float.NegativeInfinity;
        }

        void PresentTemporal(SpriteRenderer body, int weapon, CombatModel model, int form, Vector3? anchor)
        {
            if (temporalModel != model)
            {
                ClearTemporalPresentation();
                temporalModel = model;
                visualTime = model.Clock;
                temporalState = model.State;
            }
            else
                visualTime = Mathf.Max(visualTime, model.Clock);
            if (model.State == CombatState.Dead && temporalState == CombatState.Dead)
                visualTime += Mathf.Max(0, model.StateTime - priorStateTime);

            bool changed = temporalState != model.State || model.StateTime < priorStateTime;
            if (changed && model.State == CombatState.Dodge) dodgeCount = 0;
            if (temporalSerial != model.AttackSerial)
            {
                temporalSerial = model.AttackSerial;
                ClearBladeTrace();
            }
            temporalState = model.State;
            priorStateTime = model.StateTime;

            transform.position = body.transform.position;
            transform.rotation = Quaternion.identity;
            transform.localScale = Vector3.one;
            display.sortingLayerID = body.sortingLayerID;
            display.sortingOrder = body.sortingOrder + 1;
            quads = 0;

            bool reduced = DarklightCampaign.Instance?.ReducedFlashes == true;
            float intensity = (reduced ? .38f : 1f) * (form == 1 ? 1.16f : form == 2 ? 1.08f : 1f);
            PresentBlade(body.sprite, weapon, model, form, anchor, intensity);
            if (model.State == CombatState.Dodge)
            {
                Vector3 dodgePoint = body.transform.position + Vector3.up * .63f;
                if (dodgeCount == 0)
                {
                    Vector2 back = model.DodgeDirection.sqrMagnitude > .001f ? model.DodgeDirection.normalized : model.Facing;
                    AddSample(dodgeTrace, ref dodgeCount, dodgePoint - (Vector3)back * .06f);
                }
                AddSample(dodgeTrace, ref dodgeCount, dodgePoint);
            }
            PresentDodgeParticles(intensity * .28f);

            if (model.State == CombatState.Parry)
                PresentGuard(model, intensity);

            float impactAge = visualTime - parryAt;
            if (impactAge >= 0 && impactAge < .23f)
                PresentPulse(parryPoint-transform.position, parryNormal, impactAge/.23f, intensity, true);
            if (model.State == CombatState.Hurt && model.StateTime < .18f)
                PresentPulse(Vector3.up*.84f, model.Facing, model.StateTime/.18f, intensity*.54f, false);
            if (model.State == CombatState.Dead && model.StateTime < .57f)
                PresentPulse(Vector3.up*.7f, model.Facing, model.StateTime/.57f, intensity*.62f, false);

            PresentStoriesMagic(body, model, weapon, form, intensity, impactAge, anchor);

            display.enabled = quads > 0;
            if (!display.enabled)
            {
                if (mesh.vertexCount > 0) mesh.Clear();
                return;
            }
            mesh.Clear();
            mesh.SetVertices(vertices, 0, quads*4);
            mesh.SetColors(colors, 0, quads*4);
            mesh.SetTriangles(indices, 0, quads*6, 0, false);
            mesh.RecalculateBounds();
        }

        void ClearBladeTrace()
        {
            bladeCount = 0;
            bladeStarted = false;
            lastBladeTip = null;
        }

        void PresentBlade(Sprite art, int weapon, CombatModel model, int form, Vector3? bladeTip, float intensity)
        {
            bool contact = model.ActiveThisTick;
            bool windup = model.State == CombatState.Attack && model.Attack != null &&
                model.StateTime < model.Attack.startup;
            if (weapon != 0 || AuthoredBlade(art) || !bladeTip.HasValue || (!contact && !windup))
            {
                ClearBladeTrace();
                return;
            }

            int direction = DarklightCharacterView.DirectionIndex(model.Facing);
            if (bladeForm != form || bladeDirection != direction)
                ClearBladeTrace();
            bladeForm = form;
            bladeDirection = direction;

            Vector3 tip = bladeTip.Value;
            if (!contact)
            {
                lastBladeTip = tip;
                return;
            }

            if (!bladeStarted && lastBladeTip.HasValue)
            {
                Vector3 start = lastBladeTip.Value;
                Vector3 difference = tip - start;
                if (difference.sqrMagnitude > .015f && difference.sqrMagnitude < 14f)
                {
                    Vector3 bend = Vector3.ClampMagnitude(new Vector3(-difference.y, difference.x) * .15f, .24f);
                    for (int i = 0; i < 6; i++)
                    {
                        float t = i / 6f;
                        AddSample(bladeTrace, ref bladeCount, Vector3.Lerp(start, tip, t) + bend * (4 * t * (1 - t)));
                    }
                }
            }
            bladeStarted = true;
            AddSample(bladeTrace, ref bladeCount, tip);
            Vector3 localTip = tip - transform.position;
            Thread(localTip - (Vector3)model.Facing * .09f, localTip, .009f, intensity * .75f);
            PresentBladeTrace(intensity);
        }

        void AddSample(Sample[] trace, ref int count, Vector3 point)
        {
            if (count > 0)
            {
                float jump = (point-trace[count-1].Position).sqrMagnitude;
                if (jump > 2.25f) count = 0;
                else if (jump < .00045f) return;
            }
            if (count == TraceSize)
            {
                for (int i = 1; i < count; i++) trace[i-1] = trace[i];
                count--;
            }
            trace[count++] = new Sample { Position = point, Time = visualTime };
        }

        void PresentDodgeParticles(float intensity)
        {
            for (int i = 1; i < dodgeCount; i++)
            {
                Sample a = dodgeTrace[i - 1], b = dodgeTrace[i];
                float age = visualTime - (a.Time + b.Time) * .5f;
                float opacity = 1 - Mathf.Clamp01(age / WakeLife);
                if (opacity <= 0) continue;

                // Positions follow the actual path. Each accent keeps the
                // horizontal shape of the drawn wake through vertical travel.
                float phase = Mathf.Sin(b.Time * 24f);
                Vector3 center = (a.Position + b.Position) * .5f - transform.position;
                center += new Vector3(-.36f + phase * .035f, -.14f, 0);
                Vector3 size = Vector3.right * Mathf.Lerp(.035f, .065f, opacity);
                Thread(center - size, center + size, .009f, intensity * opacity);
                if ((i & 1) == 0)
                {
                    Vector3 mote = center + new Vector3(-.11f, .025f * phase, 0);
                    Thread(mote - size * .35f, mote + size * .35f, .005f, intensity * opacity * .66f);
                }
            }
        }

        void PresentBladeTrace(float intensity)
        {
            var trace = bladeTrace;
            const float life = BladeLife;
            for (int i = 1; i < bladeCount; i++)
            {
                // Both ends must still belong to the wake. A frame gap must not
                // reconnect a fresh sword tip to a position that already faded.
                float age = visualTime-trace[i].Time;
                float alpha = 1-Mathf.Clamp01(age/life);
                float tailAlpha = 1-Mathf.Clamp01((visualTime-trace[i-1].Time)/life);
                if (alpha <= 0 || tailAlpha <= 0) continue;
                Vector3 a = trace[i-1].Position-transform.position;
                Vector3 b = trace[i].Position-transform.position;
                Vector3 axis = (b-a).normalized;
                Vector3 normal = new(-axis.y, axis.x);
                float length = Vector3.Distance(a,b);
                // Seed by emission time: branches stay attached to their sample
                // as the fixed buffer shifts, instead of flickering every frame.
                float seed = trace[i].Time*27.3f;
                float bend = Mathf.Min(.055f, length*.25f);
                Vector3 mid = (a+b)*.5f+normal*Mathf.Sin(seed)*bend;
                float width = .024f*Mathf.Sqrt(alpha);
                float brightness = intensity*Mathf.Sqrt(alpha*tailAlpha);
                Thread(a, mid, width, brightness);
                Thread(mid, b, width*.85f, brightness);
                Vector3 curl = normal*.075f*Mathf.Sin(seed+1);
                Thread(a+curl, mid-curl*.6f, width*.43f, brightness*.58f);
                Thread(mid-curl*.6f, b+curl*.3f, width*.32f, brightness*.42f);
                if ((i & 1) == 0)
                {
                    Vector3 fork = mid-axis*.08f+normal*Mathf.Sin(seed*1.7f)*.18f;
                    Thread(mid, fork, width*.52f, brightness*.72f);
                    Thread(fork, fork-axis*.08f+normal*.05f, width*.29f, brightness*.47f);
                    // A detached mote drifts backwards and outwards as it dies.
                    Vector3 mote = fork-axis*(.045f+age*.32f)+normal*Mathf.Cos(seed)*age*.24f;
                    float size = .024f*Mathf.Sqrt(alpha);
                    Thread(mote-axis*size, mote+axis*size, .006f, brightness*.70f);
                }
            }
        }

        void PresentGuard(CombatModel model, float intensity)
        {
            Vector2 forward = model.Facing;
            Vector2 arc = new(forward.x < -.1f ? -1 : 1,0);
            Vector2 across = new(-forward.y, forward.x);
            float depth = GuardDepth[DarklightCharacterView.DirectionIndex(forward)];
            Vector3 center = Vector3.up*1.30f+(Vector3)forward*.46f;
            if(Mathf.Abs(forward.x)<.1f)center+=(Vector3)arc*.46f;
            float pulse = model.StateTime*17;
            for (int strand = 0; strand < 3; strand++)
            {
                Vector3 previous = GuardPoint(0, strand, pulse, depth, center, arc, across);
                for (int i = 1; i <= 22; i++)
                {
                    float t = i/22f;
                    Vector3 point = GuardPoint(t, strand, pulse, depth, center, arc, across);
                    float alpha = Mathf.Sin(Mathf.PI*(i-.5f)/22)*intensity;
                    Thread(previous, point, strand == 0 ? .015f : .008f, alpha*(strand == 0 ? .82f : .50f));
                    if (strand == 0 && (i == 5 || i == 11 || i == 17))
                    {
                        Vector3 fork = point+(Vector3)forward*(.12f+.04f*Mathf.Sin(pulse+i));
                        Thread(point, fork+(Vector3)across*.046f, .007f, alpha*.71f);
                        Thread(fork, fork+(Vector3)across*.11f, .005f, alpha*.48f);
                    }
                    previous = point;
                }
            }
            Hourglass(center+Vector3.up*.19f+(Vector3)arc*.28f, intensity*(.63f+.16f*Mathf.Sin(pulse)));
            Hourglass(center-Vector3.up*.23f+(Vector3)arc*.30f, intensity*(.60f+.15f*Mathf.Cos(pulse)));
        }

        static Vector3 GuardPoint(float t, int strand, float pulse, float depth, Vector3 center, Vector2 forward, Vector2 across)
        {
            float angle = Mathf.Lerp(-1.31f, 1.31f, t);
            float bend = Mathf.Cos(angle);
            float wave = Mathf.Sin(t*19+pulse+strand*2.09f)*.058f*bend;
            Vector2 displacement = forward*((.48f+strand*.041f)*bend*depth+wave)+across*(wave*.68f);
            return center+(Vector3)displacement+Vector3.up*(Mathf.Sin(angle)*(.92f+strand*.032f));
        }

        void Hourglass(Vector3 center, float alpha)
        {
            Vector3 u = Vector3.up*.047f, w = Vector3.right*.032f;
            Thread(center+u-w,center+u+w,.006f,alpha);
            Thread(center-u-w,center-u+w,.006f,alpha);
            Thread(center+u-w,center-u+w,.006f,alpha);
            Thread(center+u+w,center-u-w,.006f,alpha);
        }

        void PresentPulse(Vector3 center, Vector2 normal, float phase, float intensity, bool perfect)
        {
            float spin = Mathf.Atan2(normal.y,normal.x);
            int rays = perfect ? 9 : 5;
            float alpha = intensity*(1-phase)*(1-phase);
            for (int ray = 0; ray < rays; ray++)
            {
                float angle = spin+ray*2*Mathf.PI/rays;
                Vector3 heading = new(Mathf.Cos(angle),Mathf.Sin(angle)*.82f);
                Vector3 tangent = new(-heading.y,heading.x);
                float length = (.14f+phase*(perfect ? .54f : .27f))*(.75f+.22f*Mathf.Sin(ray*5.3f+1));
                Vector3 a = center+heading*(length*.22f);
                Vector3 b = center+heading*(length*.63f)+tangent*Mathf.Sin(ray*1.9f+phase*8)*.07f;
                Vector3 c = center+heading*length;
                Thread(a,b,perfect ? .019f : .010f,alpha);
                Thread(b,c,.009f,alpha*.64f);
                Thread(b,b+heading*length*.33f-tangent*.087f,.006f,alpha*.55f);
            }
        }

        void Thread(Vector3 a, Vector3 b, float width, float alpha)
        {
            if (alpha < .015f || quads > 509) return;
            Vector3 origin = transform.position;
            a = DarklightCharacterView.SnapRenderPosition(a+origin)-origin;
            b = DarklightCharacterView.SnapRenderPosition(b+origin)-origin;
            if ((a-b).sqrMagnitude < .000001f) return;
            Segment(a,b,width*3.2f,WithAlpha(TemporalGlow,alpha*.19f));
            Segment(a,b,width*1.7f,WithAlpha(TemporalBody,alpha*.65f));
            Segment(a,b,width*.67f,WithAlpha(TemporalCore,alpha*.95f));
        }

        static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}
