using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCombatTrail
    {
        const int TraceSize = 12;
        const float BladeLife = .16f;
        const float WakeLife = .24f;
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
            temporalModel = null;
            bladeCount = dodgeCount = 0;
            temporalSerial = -1;
            bladeStarted=false;lastBladeTip=null;
            parryAt = float.NegativeInfinity;
        }

        void PresentTemporal(SpriteRenderer body, int weapon, CombatModel model, Vector3? bladeTip)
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
                bladeCount = 0;
                bladeStarted=false;lastBladeTip=null;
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
            float intensity = reduced ? .38f : 1f;
            if (weapon == 0 && model.State == CombatState.Attack && bladeTip.HasValue && !model.ActiveThisTick && !bladeStarted)
                lastBladeTip=bladeTip;
            if (weapon == 0 && model.ActiveThisTick && bladeTip.HasValue)
            {
                if (!bladeStarted && lastBladeTip.HasValue)
                {
                    Vector3 start = lastBladeTip.Value, end = bladeTip.Value;
                    Vector3 difference=end-start;
                    if (difference.sqrMagnitude>.015f && difference.sqrMagnitude<14f)
                    {
                        Vector3 bend=Vector3.ClampMagnitude(new Vector3(-difference.y,difference.x)*.15f,.24f);
                        for (int i=0;i<6;i++)
                        {
                            float t=i/6f;
                            AddSample(bladeTrace,ref bladeCount,Vector3.Lerp(start,end,t)+bend*(4*t*(1-t)));
                        }
                    }
                }
                bladeStarted=true;
                AddSample(bladeTrace, ref bladeCount, bladeTip.Value);
                Vector3 localTip = bladeTip.Value - transform.position;
                Thread(localTip - (Vector3)model.Facing*.09f, localTip, .009f, intensity*.75f);
            }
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
            PresentTrace(bladeTrace, bladeCount, BladeLife, intensity, false);
            PresentTrace(dodgeTrace, dodgeCount, WakeLife, intensity*.62f, true);

            if (model.State == CombatState.Parry)
                PresentGuard(model, intensity);

            float impactAge = visualTime - parryAt;
            if (impactAge >= 0 && impactAge < .23f)
                PresentPulse(parryPoint-transform.position, parryNormal, impactAge/.23f, intensity, true);
            if (model.State == CombatState.Hurt && model.StateTime < .18f)
                PresentPulse(Vector3.up*.84f, model.Facing, model.StateTime/.18f, intensity*.54f, false);
            if (model.State == CombatState.Dead && model.StateTime < .57f)
                PresentPulse(Vector3.up*.7f, model.Facing, model.StateTime/.57f, intensity*.62f, false);

            display.enabled = quads > 0;
            if (!display.enabled) return;
            mesh.Clear();
            mesh.SetVertices(vertices, 0, quads*4);
            mesh.SetColors(colors, 0, quads*4);
            mesh.SetTriangles(indices, 0, quads*6, 0, false);
            mesh.RecalculateBounds();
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

        void PresentTrace(Sample[] trace, int count, float life, float intensity, bool dodge)
        {
            for (int i = 1; i < count; i++)
            {
                float alpha = 1-Mathf.Clamp01((visualTime-trace[i].Time)/life);
                if (alpha <= 0) continue;
                Vector3 a = trace[i-1].Position-transform.position;
                Vector3 b = trace[i].Position-transform.position;
                Vector3 axis = (b-a).normalized;
                Vector3 normal = new(-axis.y, axis.x);
                Vector3 mid = (a+b)*.5f + normal*Mathf.Sin(visualTime*18+i*2.2f)*.045f;
                float width = dodge ? .013f : .019f;
                Thread(a, mid, width, intensity*alpha);
                if(!dodge)Thread(a+normal*.065f,mid-normal*.045f,width*.54f,intensity*alpha*.60f);
                Thread(mid, b, width, intensity*alpha);
                if ((i & 1) == 0)
                                    {
                    Vector3 fork=mid-axis*.12f+normal*Mathf.Sin(i*2.8f)*(dodge?.13f:.21f);
                    Thread(mid, fork, width*.58f, intensity*alpha*.72f);
                    Thread(fork, fork-axis*.10f+normal*.07f, width*.34f,intensity*alpha*.49f);
                    Thread(fork-axis*.17f, fork-axis*.19f+normal*.025f,.005f,intensity*alpha*.59f);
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
