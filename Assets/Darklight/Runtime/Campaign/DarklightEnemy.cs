using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightEnemy : MonoBehaviour
    {
        internal SpriteRenderer ContactRenderer=>art;
        public RequiemEnemyKind kind; public Sprite[] poses,attackFrames; public bool elite;
        HealthSystem _health;
        public HealthSystem Health => _health != null ? _health : (_health = GetComponent<HealthSystem>());
        public bool Boss => IsLucius || (int)kind>=5;
        SpriteRenderer art;
        Rigidbody2D _body;
        public Rigidbody2D body => _body != null ? _body : (_body = GetComponent<Rigidbody2D>());
        float timer,stagger,clock,corpse,controlReady,staggerReady;
        float damageTintUntil;
        public bool Vulnerable=>!Health.IsDead&&stagger>0;
        public bool Control(float duration){if(Boss||kind==RequiemEnemyKind.Armored||Health.IsDead||clock<controlReady)return false;controlReady=clock+2;stagger=Mathf.Max(stagger,Mathf.Clamp(duration,0,.65f));state=0;body.linearVelocity=Vector2.zero;return true;}
        readonly System.Collections.Generic.List<Vector2> route=new();float repath;bool staggeredRoute;Vector2 facing=Vector2.down;
        float nextSightCheck;
        bool cachedSight;
        Vector2 lastSightOrigin, lastSightTarget;
        float walkedDistance;
        bool presentingWalk;
        Vector2 walkSample;
        DarklightAttackWarning warning;
        float windup;
        int state, serial; Vector2 locked, dash; bool rewarded,phaseTwo;
        public string StateName => Health.IsDead?"Derrotado":state==1?"Preparando":state==2?"Ataque":"Vigiando";
        void Awake()
        {
            _health=GetComponent<HealthSystem>();art=GetComponentInChildren<SpriteRenderer>();_body=GetComponent<Rigidbody2D>();
            Health.OnDeath+=Reward;Health.OnDamageReceived+=MarkEnemyDamage;
        }
        void OnDestroy()
        {
            if(_health==null)return;
            _health.OnDeath-=Reward;_health.OnDamageReceived-=MarkEnemyDamage;
        }
        DarklightIdleMotion idleMotion;
        bool resting;
        void Update()
        {
            var game=DarklightCampaign.Instance;var lab=DarklightCombatLab.Instance;if(game==null||lab==null)return;
            float dt=lab.CombatDelta*game.EnemyTimeScale;
            if(!IsLucius&&warning!=null&&state!=1)warning.Hide();
            if(Health.IsDead&&warning!=null)warning.Hide();
            if(Health.IsDead&&!rewarded){rewarded=true;game.EnemyDefeated(this);GetComponent<Collider2D>().enabled=false;}
            if(dt<=0){body.linearVelocity=Vector2.zero;return;}
            resting = false;
            if(Health.IsDead)
            {
                if(IsLucius){TickAerial(dt);TickLucius(game,lab,dt);return;}
                TickAerial(dt);
                PresentEnemyDefeat(dt);
                return;
            }
            if(!IsLucius&&Visitor==DarklightVisitor.None&&(lab.Player==null||lab.Player.Model.State==CombatState.Dead))
            {
                TickAerial(dt);
                StopEnemyAttack();
                ResetEnemyStride();
                art.color=Color.white;
                Show(0);
                return;
            }
            if(TickExpandedBoss(game,dt))return;
            clock+=dt;timer-=dt;stagger-=dt;TickAerial(dt);
            if(IsLucius){TickLucius(game,lab,dt);return;}
            if(TickVisitor(game,lab,dt))return;
            Vector2 playerPosition=lab.Player.transform.position;
            Vector2 delta=playerPosition-body.position;float distance=delta.magnitude;
            art.sortingOrder=DarklightSorting.OrderForY(transform.position.y);
            if(Boss&&!ExpandedBoss&&!phaseTwo&&Health.HealthPercent<.5f)
            {
                phaseTwo=true;game.BossPhaseTwo();game.Notice("FASE 2: "+DarklightStory.Bosses[(int)kind-5]);
                StopEnemyAttack();timer=.85f;BeginCampaignBossPhasePresentation();
            }
            if(stagger>0){warning?.Hide();body.linearVelocity=Vector2.zero;SetEnemyTint(new Color(1,.7f,.7f));Show(0);ResetEnemyStride();return;}
            var threat=NextEnemyThreat;
            bool ranged=threat==DarklightThreat.Projectile;
            float range=EnemyAttackRange(threat);
            float speed=kind==RequiemEnemyKind.Hunter?3.3f:kind==RequiemEnemyKind.Armored?1.25f:2.15f;
            if(Boss)speed=ExpandedBoss?ExpandedSpeed:phaseTwo?3.15f:2.4f;
            speed*=game.DifficultyProfile.speed*game.EnemyTimeScale;
            bool sight=false;
            if(state==0)
            {
                Vector2 myPos=body.position;
                bool moved=(myPos-lastSightOrigin).sqrMagnitude>.1225f || (playerPosition-lastSightTarget).sqrMagnitude>.1225f;
                if(clock>=nextSightCheck || moved)
                {
                    cachedSight=DarklightNavigation.Clear(myPos,playerPosition);
                    lastSightOrigin=myPos;
                    lastSightTarget=playerPosition;
                    float staggerOffset=.012f*((GetEntityId().GetHashCode()&0x7fffffff)%7);
                    nextSightCheck=clock+.10f-staggerOffset;
                }
                sight=cachedSight;
            }
            if(TickTactics(game,dt,delta,distance,range,speed,ranged,sight))return;
            if(state!=0)
            {
                TickEnemyAttack(game,lab);
                return;
            }
            if(sight&&distance<range&&timer<=0&&game.RequestAttack(this))
            {
                BeginTacticalSequence(game);
                StartEnemyAttack(game,delta,threat,range);
                return;
            }
            MoveEnemy(dt,playerPosition,delta,distance,range,speed,ranged,sight);
        }

        void MarkEnemyDamage(float amount)
        {
            if (amount > 0 && !Health.IsDead && !IsLucius && Visitor == DarklightVisitor.None)
                damageTintUntil = clock + .12f;
        }

        void SetEnemyTint(Color baseColor)
        {
            float pulse = Mathf.Clamp01((damageTintUntil - clock) / .12f);
            if (pulse > 0)
            {
                float strength = DarklightCampaign.Instance?.ReducedFlashes == true ? .12f : .40f;
                baseColor = Color.Lerp(baseColor, new Color(1f, .48f, .44f), pulse * strength);
            }
            art.color = baseColor;
        }

        void PresentEnemyDefeat(float dt)
        {
            body.linearVelocity = Vector2.zero;
            if (visitorDefeat != null) art.sprite = visitorDefeat;
            else if (corpse == 0 && Visitor == DarklightVisitor.None)
            {
                if (HoldsGroundAttack) ShowAttack(3);
                if (!Airborne) ResetEnemyStride();
            }
            corpse += dt;
            if (HasCampaignBossFall) ShowCastFall(CampaignBossActor, corpse);
            if (Visitor != DarklightVisitor.None)
                art.color = new Color(.35f,.2f,.3f,Mathf.Clamp01(1f-corpse/1.3f));
            else
            {
                // Let the authentic silhouette read briefly before the existing fade removes it.
                float fade = Mathf.InverseLerp(HasCampaignBossFall ? .56f : .12f, 1.3f, corpse);
                art.color = Color.Lerp(Color.white, new Color(.35f, .2f, .3f, 0f), fade);
            }
            if (corpse > 1.4f) Destroy(gameObject);
        }

        void MoveEnemy(float dt, Vector2 playerPosition, Vector2 delta, float distance, float range, float speed, bool ranged, bool sight)
        {
            SetEnemyTint(Color.white);
            bool pursue = !sight || distance > range * .8f;
            Vector2 direction = delta.normalized;
            repath -= dt;
            if(sight){staggeredRoute=false;repath=0;}
            if (!sight)
            {
                if (repath <= 0)
                {
                    DarklightNavigation.Instance?.FindPath(body.position, playerPosition, route);
                    // Split the second path search across the pack without delaying first sight.
                    repath = .45f;
                    if(!staggeredRoute)
                    {
                        repath-=.015f*((GetEntityId().GetHashCode() & 0x7fffffff)%7);
                        staggeredRoute=true;
                    }
                }
                while (route.Count > 0 && Vector2.Distance(body.position, route[0]) < .35f) route.RemoveAt(0);
                direction = route.Count > 0 ? (route[0] - body.position).normalized : Vector2.zero;
            }
            SetEnemyFacing(sight ? delta : direction);
            if (ranged && sight && distance < 2.1f) direction *= -.7f;
            else if (!pursue) direction = Vector2.zero;
            // Steer around nearby allies only while closing in open space. Do not
            // change the attack heading, retreats, boss scripts or obstacle routing.
            if (sight && pursue && !Boss && direction.sqrMagnitude>.9f && distance>range &&
                DarklightCampaign.Instance?.MapEnemies is { } pack)
            {
                Vector2 side = new Vector2(-direction.y,direction.x);
                Vector2 origin = body.position;
                float bias = 0;
                bool passedSelf = false;
                for (int i=0;i<pack.Count;i++)
                {
                    var other=pack[i];
                    if (other==this) { passedSelf=true; continue; }
                    if (!other || !other.isActiveAndEnabled || !other.body) continue;
                    Vector2 gap = origin-other.body.position;
                    float d2=gap.sqrMagnitude;
                    if (d2>=1.44f || other.Health==null || other.Health.IsDead) continue;
                    float lateral=Vector2.Dot(gap,side);
                    float sign=Mathf.Abs(lateral)>.025f ? Mathf.Sign(lateral) :
                        (passedSelf ? -1f : 1f);
                    bias+=sign*(1-d2/1.44f);
                }
                direction=(direction+side*Mathf.Clamp(bias,-.42f,.42f)).normalized;
            }
            body.linearVelocity = DarklightNavigation.SlidingVelocity(body, direction * speed, Time.fixedDeltaTime);
            PresentEnemyLocomotion();
        }

        void ResetEnemyStride()
        {
            presentingWalk = false;
            walkedDistance = 0;
            if (art != null && art.transform != transform) art.transform.localPosition = Vector3.zero;
        }

        void PresentEnemyLocomotion()
        {
            Vector2 position = body.position;
            resting = !Airborne && body.linearVelocity.sqrMagnitude < .01f;
            if (body.linearVelocity.sqrMagnitude < .01f)
            {
                ResetEnemyStride();
                Show(0);
            }
            else
            {
                float stepLength = kind switch
                {
                    RequiemEnemyKind.Armored => .29f,
                    RequiemEnemyKind.Hunter => .34f,
                    RequiemEnemyKind.Kael or RequiemEnemyKind.KaelFractured => .36f,
                    _ => .28f
                };
                Vector2 displacement = position - walkSample;
                if (displacement.sqrMagnitude >= DarklightLivingPresentation.RelocationDistanceSquared)
                    walkedDistance = 0;
                else if (presentingWalk)
                {
                    bool first=walkedDistance<stepLength;
                    walkedDistance = Mathf.Repeat(walkedDistance + displacement.magnitude, stepLength * 2f);
                    if(first!=(walkedDistance<stepLength) && kind!=RequiemEnemyKind.Spectral)
                        DarklightAtmosphereController.Current?.EnemyFoot(position);
                }
                walkSample = position;
                presentingWalk = true;
                Show(walkedDistance < stepLength ? 1 : 2);
            }
            if (art.transform != transform && kind == RequiemEnemyKind.Spectral)
                art.transform.localPosition = Vector3.up * Mathf.PingPong(clock * .08f, .05f);
        }
        void ShowAttack(int index)
        {
            var transformed=FinalFormFrames;
            if(transformed!=null){ShowFinalForm(index+4);return;}
            if(TryPresentCampaignBossAttack(index))return;
            if(attackFrames?.Length!=4){Show(3);return;}
            if (UsesOfficialCombatArt)
            {
                int direction = DarklightCharacterView.DirectionIndex(locked);
                int phase = state == 1 ? 1 : index == 3 ? 4 : timer > recoveryDuration + impactDuration * .5f ? 2 : 3;
                string actor = kind == RequiemEnemyKind.Matriarch ? "MatriarcaRubra" : "Nero";
                Sprite authored = DarklightCastActionFrames.Get(actor, "Attack", direction, phase);
                if (authored != null)
                {
                    art.sprite = authored;
                    art.flipX = false;
                    art.transform.localScale = Vector3.one * PresentationScale;
                    return;
                }
                art.flipX = locked.x < -.15f;
            }
            art.sprite=attackFrames[index];
            art.transform.localScale=Vector3.one*PresentationScale;
        }
        internal bool UsesOfficialCombatArt {get;set;}
        bool HasMatriarchFall => kind == RequiemEnemyKind.Matriarch && UsesOfficialCombatArt;
        internal bool ReadyForCampaignClear => Resolved || Health.IsDead && (!HasMatriarchFall || corpse >= .56f);
        bool ShowCastFall(string actor, float elapsed)
        {
            int direction = DarklightCharacterView.DirectionIndex(facing);
            int phase = DarklightCastActionFrames.FallPhase(elapsed);
            Sprite sprite = DarklightCastActionFrames.GetCampaignBoss(actor, "Defeat", direction, phase);
            if(sprite == null) return false;
            art.sprite = sprite;
            art.flipX = false;
            art.transform.localScale = Vector3.one * PresentationScale;
            return true;
        }
        internal float PresentationScale=>Visitor!=DarklightVisitor.None?1f:
            UsesOfficialCombatArt?DarklightCharacterView.WorldVisualScale:DarklightWorldScale.EnemyHeight(kind)/poses[0].bounds.size.y;
        bool ShowEnemyPilot(string name)
        {
            var frames=DarklightSecondaryStyleBank.Load(name);
            if(frames.Length!=1)return false;
            art.sprite=frames[0];
            art.transform.localScale=Vector3.one*DarklightWorldScale.EnemyHeight(kind)/poses[0].bounds.size.y;
            return true;
        }
        void Show(int index)
        {
            if(FinalFormFrames!=null){ShowFinalForm(index);return;}
            if(TryPresentCampaignBossPose(index))return;
            if(UsesOfficialCombatArt)art.flipX=facing.x<-.15f;
            art.transform.localScale=Vector3.one*PresentationScale;
            if(poses!=null&&poses.Length>index)art.sprite=poses[index];
        }
        void Reward(){if(rewarded)return;rewarded=true;DarklightCampaign.Instance?.EnemyDefeated(this);GetComponent<Collider2D>().enabled=false;}
        public bool EvadeStrike()
        {
            var game=DarklightCampaign.Instance;
            if(game==null||(game.Training&&game.TrainingPassive)||dodgeReadAt<0||clock<dodgeReadAt||clock<guardReady)return false;
            if((kind!=RequiemEnemyKind.Kael&&kind!=RequiemEnemyKind.Hunter)||state!=0||serial%3!=1||timer>.3f)return false;
            Vector2 side=(Vector2)(Quaternion.Euler(0,0,90)*((Vector2)DarklightCombatLab.Instance.Player.transform.position-body.position).normalized);
            if(!TryEnemyEvasiveStep(side*.6f))return false;
            timer=.6f;serial++;guardReady=clock+1.8f;ResetEnemyStride();return true;
        }
        bool TryEnemyEvasiveStep(Vector2 offset)
        {
            if (offset.sqrMagnitude <= .0001f) return false;
            Vector2 start = body.position;
            if (!DarklightNavigation.Clear(start, start + offset))
            {
                offset = -offset;
                if (!DarklightNavigation.Clear(start, start + offset)) return false;
            }
            DarklightNavigation.SafeStep(body, offset);
            return (body.position - start).sqrMagnitude >= .04f;
        }
        public void Struck(float force,bool heavy)
        {
            if(IsLucius)return;
            bool armor=kind==RequiemEnemyKind.Armored||kind==RequiemEnemyKind.Sentinel;
            if((!armor||heavy)&&clock>=staggerReady&&(!Boss||heavy)) {stagger=Mathf.Max(stagger,Boss?.10f:.24f);staggerReady=clock+(Boss?2f:.55f);state=0;timer=Mathf.Max(timer,.45f);}
            if(!Boss)
            {
                float travel=armor?Mathf.Min(.32f,force*.4f):Mathf.Min(.8f,force);
                DarklightNavigation.SafeStep(body,DarklightCombatLab.Instance.Player.Model.Facing*travel);
            }
        }
        public void PullToward(Vector2 point,float distance)
        {
            if(Boss||kind==RequiemEnemyKind.Armored||Health.IsDead||clock<controlReady)return;
            Vector2 delta=point-body.position;float step=Mathf.Min(distance,Mathf.Max(0,delta.magnitude-1));
            DarklightNavigation.SafeStep(body,delta.normalized*step,.3f);body.linearVelocity=Vector2.zero;Control(.28f);
        }
        void FixedUpdate(){if(DarklightCombatLab.Instance?.CombatDelta<=0)body.linearVelocity=Vector2.zero;}
    }
    public sealed class DarklightProjectile : MonoBehaviour
    {
        const int RetainedLimit = 96;
        static readonly System.Collections.Generic.List<DarklightProjectile> pool = new();
        static readonly RaycastHit2D[] rayHits = new RaycastHit2D[64];
        public Vector2 direction;
        public float damage, speed;
        float age;
        bool pooled;
        bool fromAlly;
        DarklightProjectileStyle style;
        DarklightMapDefinition flightMap;
        SpriteRenderer art;

        // Active shots are never recycled to make room for a visual effect.
        public static int ActiveCount
        {
            get
            {
                int count = 0;
                foreach (var shot in pool) if (shot != null && shot.gameObject.activeSelf) count++;
                return count;
            }
        }

        /// <summary>
        /// Earliest hostile shot that would cross <paramref name="point"/> inside the look-ahead.
        /// Allies use it to decide whether stepping aside is worth it; it never mutates the pool.
        /// </summary>
        public static bool TryGetIncoming(Vector2 point, float radius, float lookahead,
            out Vector2 threatPosition, out Vector2 threatDirection)
        {
            threatPosition = threatDirection = Vector2.zero;
            float best = float.MaxValue;
            bool found = false;
            foreach (var shot in pool)
            {
                if (shot == null || !shot.gameObject.activeSelf || shot.fromAlly || shot.speed <= 0f) continue;
                float reach = shot.speed * Mathf.Max(.05f, lookahead);
                Vector2 toPoint = point - (Vector2)shot.transform.position;
                float forward = Vector2.Dot(toPoint, shot.direction);
                if (forward <= 0f || forward > reach) continue;
                float lateral = Mathf.Abs(Vector2.Dot(toPoint, new Vector2(-shot.direction.y, shot.direction.x)));
                if (lateral > Mathf.Max(.05f, radius)) continue;
                float time = forward / shot.speed;
                if (time >= best) continue;
                best = time;
                threatPosition = shot.transform.position;
                threatDirection = shot.direction;
                found = true;
            }
            return found;
        }

        public static void Spawn(DarklightCampaign game, Vector3 position, Vector2 heading, float amount, float velocity,
            DarklightProjectileStyle style = DarklightProjectileStyle.Veil, bool fromAlly = false)
        {
            DarklightProjectile shot = null;
            for (int i = pool.Count - 1; i >= 0; i--)
            {
                if (pool[i] == null) { pool.RemoveAt(i); continue; }
                if (!pool[i].gameObject.activeSelf) shot = pool[i];
            }
            if (shot == null)
            {
                var obj = new GameObject("CorteDoVeu");
                obj.SetActive(false);
                shot = obj.AddComponent<DarklightProjectile>();
                shot.art = obj.AddComponent<SpriteRenderer>();
                shot.pooled = true;
                pool.Add(shot);
            }
            shot.transform.SetParent(game.transform, false);
            shot.transform.position = position;
            shot.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(heading.y, heading.x) * Mathf.Rad2Deg);
            shot.art.sprite = style switch
            {
                DarklightProjectileStyle.Arrow => DarklightCombatFX.LadyArrowSprite(),
                DarklightProjectileStyle.SylvieArrow => DarklightCombatFX.SylvieArrowSprite(),
                DarklightProjectileStyle.Bullet => DarklightCombatFX.LadyBulletSprite(),
                DarklightProjectileStyle.Spectral => DarklightCombatFX.SpectralShardSprite(),
                _ => DarklightCombatFX.VeilBoltSprite()
            };
            shot.art.sharedMaterial = game.pixelMaterial;
            shot.art.sortingOrder = 140;
            shot.art.color = DarklightProjectilePresentation.Tint(style);
            shot.art.flipX = shot.art.flipY = false;
            shot.art.SetPropertyBlock(null);
            DarklightRemaster.InvalidateSpriteBinding(shot.art);
            float visualHeight = style switch
            {
                DarklightProjectileStyle.Arrow or DarklightProjectileStyle.SylvieArrow => .22f,
                DarklightProjectileStyle.Bullet => .14f,
                _ => .30f
            };
            shot.transform.localScale = Vector3.one * visualHeight / shot.art.sprite.bounds.size.y;
            shot.direction = heading; shot.damage = amount; shot.speed = velocity;
            shot.age = 0; shot.flightMap = game.Map; shot.style = style;
            // Faction travels with the shot: a pooled projectile must never keep the previous owner's side.
            shot.fromAlly = fromAlly;
            shot.gameObject.SetActive(true);
            DarklightProjectilePresentation.Configure(shot.art, heading, fromAlly, style);
        }

        public static void ClearPool()
        {
            foreach (var shot in pool) if (shot != null) { shot.gameObject.SetActive(false); Destroy(shot.gameObject); }
            pool.Clear();
        }

        void PresentContact(Vector2 point)
        {
            if (art != null) DarklightCombatFX.ProjectileContact(point, DarklightProjectilePresentation.TrailTint(style));
        }

        void Retire()
        {
            if (!pooled) { Destroy(gameObject); return; }
            gameObject.SetActive(false);
            int idle = 0;
            foreach (var shot in pool) if (shot != null && !shot.gameObject.activeSelf) idle++;
            if (idle > RetainedLimit) { pool.Remove(this); Destroy(gameObject); }
        }

        void OnDisable()
        {
            age = damage = speed = 0;
            direction = Vector2.zero; flightMap = null; fromAlly = false;
            if (art != null) DarklightProjectilePresentation.Clear(art);
        }

        void Update()
        {
            var game = DarklightCampaign.Instance;
            if (pooled && game?.Map != flightMap) { Retire(); return; }
            var lab=DarklightCombatLab.Instance;if(lab==null)return;float dt=lab.CombatDelta*(game?.EnemyTimeScale??1);if(dt<=0)return;
            Vector2 origin=transform.position;Vector2 step=direction*speed*dt;
            int count=Physics2D.Raycast(origin,direction,new ContactFilter2D{useTriggers=true,useLayerMask=false},rayHits,step.magnitude+.12f);
            if(count>=rayHits.Length){Retire();return;}
            for(int i=0;i<count;i++)
            {
                var hit=rayHits[i];
                var actor=hit.collider.GetComponentInParent<DarklightCombatant>();
                if (actor != null)
                {
                    // Enemy shots only reach the player; ally arrows only reach hostiles, never the player or another ally.
                    bool canHit = fromAlly
                        ? !actor.player && actor.GetComponentInParent<DarklightCampaignAlly>() == null
                        : actor.player;
                    if (!canHit) continue;
                    if (fromAlly && (style == DarklightProjectileStyle.Arrow || style == DarklightProjectileStyle.SylvieArrow) &&
                        !DarklightCampaignAlly.CanArrowHit(game, lab, actor.GetComponent<DarklightEnemy>())) continue;
                    if (actor.Receive(damage, direction, contact: hit.point)) PresentContact(hit.point);
                    Retire();
                    return;
                }
                if (hit.collider.isTrigger) continue;
                PresentContact(hit.point);
                Retire();
                return;
            }
            transform.position+=(Vector3)step;age+=dt;if(age>4)Retire();
        }
    }
}
