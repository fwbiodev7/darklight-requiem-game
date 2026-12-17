using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    /// <summary>Map-scoped assistance. Allies never enter the hostile registry or own boss damage.</summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(DarklightCombatant))]
    public sealed class DarklightCampaignAlly : MonoBehaviour
    {
        public enum AllyState { Follow, Wait, Reposition, Attack, Recovery, Incapacitated, Dodge }
        // Arrow flight speed in metres per second; tuned so a 4.8 m shot is readable but dodgeable.
        const float ArrowSpeed = 11f;
        // How far ahead the archer reads incoming shots, and how far she steps aside.
        const float DodgeLookahead = .55f;
        const float DodgeWidth = .7f;
        const float DodgeReach = DarklightLadyDodge.DefaultReach;
        public AllyState State { get; private set; }
        public CombatModel Model { get; private set; }
        public DarklightEnemy Target => target;

        DarklightCampaign game;
        DarklightCombatLab lab;
        DarklightMapDefinition map;
        Rigidbody2D body;
        HealthSystem health;
        SpriteRenderer art;
        Sprite idle;
        DarklightLadyPresentation ladyPresentation;
        DarklightAttackWarning telegraph;
        GameObject telegraphObject;
        int skin;
        Color restingTint;
        AttackDefinition assist;
        DarklightEnemy target;
        readonly List<Vector2> route = new();
        Vector2 desiredVelocity;
        float cooldown, recovery, repath, recentPlayerHurtUntil;
        // Which side she flanks on. Persisted across ticks on purpose: flipping every frame reads as a tremor.
        float flankSign = 1f;
        bool ranged, initialized;

        public void Initialize(DarklightCampaign campaign, DarklightCombatLab combatLab, bool ranged,
            int skin = DarklightLadySkins.Requiem)
        {
            Stop();
            if (health != null) health.OnDamageReceived -= Hurt;
            ReleaseDefinition();
            game = campaign;
            lab = combatLab;
            map = campaign != null ? campaign.Map : null;
            this.ranged = ranged;
            this.skin = skin;
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<HealthSystem>();
            art = GetComponentInChildren<SpriteRenderer>();
            idle = art != null ? art.sprite : null;
            ladyPresentation = null;
            if (art != null) restingTint = art.color;
            var combatant = GetComponent<DarklightCombatant>();
            // Refuse an accidentally reused enemy/player actor rather than converting its faction.
            initialized = game != null && lab != null && map != null && body != null &&
                health != null && combatant != null && !combatant.player &&
                GetComponent<DarklightEnemy>() == null && GetComponent<DarklightFighter>() == null;
            if (!initialized) { enabled = false; return; }
            if (ranged && art != null)
            {
                ladyPresentation = new DarklightLadyPresentation(art, body.position, skin);
                // A floor mark on the release wind-up: the arrow is readable before it exists.
                telegraphObject = new GameObject("AvisoDaFlecha");
                telegraphObject.transform.SetParent(transform, false);
                telegraph = telegraphObject.AddComponent<DarklightAttackWarning>();
                telegraph.Hide();
            }
            assist = ScriptableObject.CreateInstance<AttackDefinition>();
            assist.hideFlags = HideFlags.HideAndDontSave;
            assist.displayName = ranged ? "Apoio de Lady" : "Intervenção de Nero";
            assist.damage = ranged ? 7f : 10f;
            assist.range = ranged ? 4.8f : 1.65f;
            assist.startup = ranged ? .32f : .26f;
            assist.active = .1f;
            assist.recovery = .55f;
            // Private definitions avoid mutating an approved weapon or sharing state between allies.
            Model = new CombatModel(new CombatLoadout { lights = new[] { assist } });
            health.OnDamageReceived += Hurt;
            target = null;
            route.Clear();
            cooldown = .25f;
            recovery = repath = recentPlayerHurtUntil = 0;
            State = AllyState.Wait;
            enabled = true;
        }

        bool CanTick => initialized && game != null && lab != null && game.Active &&
            game.Map == map && lab.CombatDelta > 0 && lab.Player != null &&
            lab.Player.Model.State != CombatState.Dead && health != null && !health.IsDead;

        void Update()
        {
            if (!initialized) return;
            // Parent destruction normally handles transitions; this also closes deferred-destroy gaps.
            if (game == null || lab == null || game.Map != map) { Stop(); Destroy(gameObject); return; }
            if (health == null || health.IsDead)
            {
                State = AllyState.Incapacitated;
                if (game.Active) ladyPresentation?.PresentDefeat(lab.CombatDelta);
                Stop();
                return;
            }
            if (!CanTick) { Stop(); return; }
            float dt = lab.CombatDelta;
            cooldown = Mathf.Max(0, cooldown - dt);
            recovery = Mathf.Max(0, recovery - dt);
            repath -= dt;
            Model.Tick(dt, default);
            desiredVelocity=Vector2.zero;
            telegraph?.Hide();
            if (recovery > 0)
                State = AllyState.Recovery;
            else if (Model.State == CombatState.Attack)
            {
                State = Model.StateTime >= assist.startup + assist.active ? AllyState.Recovery : AllyState.Attack;
                TelegraphWindup();
                if (!CanAssistTarget(target) || (ranged && ReservedForPlayer(target))) Model.FinishAttackContact();
                else if (Model.ActiveThisTick &&
                    Vector2.Distance(body.position, target.transform.position) <= assist.range &&
                    DarklightNavigation.Clear(body.position, target.transform.position) && Model.RegisterHit(target))
                {
                    // No area overlap: only the validated hostile receives this contact.
                    var receiver = target.GetComponent<DarklightCombatant>();
                    if (receiver != null && !receiver.player)
                    {
                        Vector2 foe = (Vector2)target.transform.position + Vector2.up * .62f;
                        Vector2 origin = ladyPresentation != null ? ladyPresentation.AimAt(foe, Model.AttackSerial, true) : (Vector2)body.position;
                        Vector2 heading = (foe - origin).normalized;
                        if (ranged)
                        {
                            // The release frame only launches the arrow. Damage lands when the arrow reaches the hostile,
                            // so the trajectory, the speed and the obstacle collision are real and the target can step out of it.
                            DarklightProjectile.Spawn(game, origin, heading, assist.damage, ArrowSpeed,
                                skin == DarklightLadySkins.Sylvie ? DarklightProjectileStyle.SylvieArrow : DarklightProjectileStyle.Arrow,
                                fromAlly: true);
                        }
                        else
                        {
                            bool hit = receiver.Receive(assist.damage, heading);
                            if (ladyPresentation != null) DarklightCombatFX.LadyShot(origin, foe, hit);
                        }
                    }
                }
            }
            else
            {
                if (lab.Player.Model.State == CombatState.Hurt) recentPlayerHurtUntil = Time.time + 2.5f;
                if (target != null && !CanAssistTarget(target)) target = null;
                target = SelectTarget();
                Vector2 player = lab.Player.transform.position;
                float playerDistance = Vector2.Distance(body.position, player);
                if (playerDistance > 8f)
                {
                    FollowPlayer(player,playerDistance);
                }
                else if (target != null)
                {
                    Vector2 foe = target.transform.position;
                    float distance = Vector2.Distance(body.position, foe);
                    bool sight = DarklightNavigation.Clear(body.position, foe);
                    if (ranged)
                    {
                        // Only the caller can see walls, so the side step is validated here and the
                        // brain only decides that dodging outranks shooting this tick.
                        Vector2 dodgeStep = Vector2.zero;
                        if (skin != DarklightLadySkins.Sylvie && DarklightProjectile.TryGetIncoming(body.position, DodgeWidth, DodgeLookahead,
                                out Vector2 threat, out Vector2 threatDirection))
                            DarklightLadyDodge.TryStep(body.position, threat, threatDirection, flankSign, DodgeReach,
                                (from, to) => DarklightNavigation.Clear(from, to), out dodgeStep);
                        // Tactics come from the pure brain so they stay testable without a scene.
                        var input = new LadyRangedInput
                        {
                            self = body.position,
                            player = player,
                            target = foe,
                            hasTarget = true,
                            lineClear = sight,
                            targetReserved = ReservedForPlayer(target),
                            cooldownReady = cooldown <= 0,
                            recentlyHurt = recovery > 0,
                            followDistance = DarklightLadyRangedBrain.DefaultFollowDistance,
                            idealMin = DarklightLadyRangedBrain.DefaultIdealMin,
                            // Keep the far edge inside the weapon reach, so "in band" always means "can reach".
                            idealMax = Mathf.Min(DarklightLadyRangedBrain.DefaultIdealMax, assist.range * .9f),
                            range = assist.range,
                            flankSign = flankSign,
                            dodgeStep = dodgeStep
                        };
                        var decision = DarklightLadyRangedBrain.Evaluate(input);
                        if (decision.fire)
                        {
                            Model.TriggerAttack(assist, foe - body.position);
                            ladyPresentation?.AimAt(foe + Vector2.up * .62f, Model.AttackSerial, false);
                            cooldown = 1.15f;
                            State = AllyState.Attack;
                        }
                        else if (decision.state == LadyRangedState.Dodge && decision.move.sqrMagnitude > .0001f)
                        {
                            State = AllyState.Dodge;
                            MoveToward(body.position + decision.move * 1.5f, 6f);
                        }
                        else if (decision.move.sqrMagnitude > .0001f)
                        {
                            Vector2 step = decision.move * 1.5f;
                            if (decision.state == LadyRangedState.Flank &&
                                !DarklightNavigation.Clear(body.position, body.position + step) &&
                                DarklightNavigation.Clear(body.position, body.position - step))
                            {
                                flankSign = -flankSign;
                                step = -step;
                            }
                            State = AllyState.Reposition;
                            MoveToward(body.position + step);
                        }
                        else State = AllyState.Wait;
                    }
                    else if (cooldown <= 0 && distance <= assist.range && sight)
                    {
                        Model.TriggerAttack(assist, foe - body.position);
                        cooldown = 1.65f;
                        State = AllyState.Attack;
                    }
                    else if (distance > assist.range * .85f || !sight)
                    {
                        State = AllyState.Reposition;
                        MoveToward(foe);
                    }
                    else State = AllyState.Wait;
                }
                else FollowPlayer(player,playerDistance);
            }
            if (art != null && !ranged)
            {
                art.sortingOrder = DarklightSorting.OrderForY(body.position.y);
                int direction = DarklightCharacterView.DirectionIndex(Model.Facing);
                art.sprite = Model.State == CombatState.Attack
                    ? DarklightCastActionFrames.Get("Nero", "Attack", direction, DarklightCastActionFrames.AttackPhase(Model, assist)) ?? idle
                    : idle;
                art.color = State == AllyState.Attack
                    ? Color.Lerp(restingTint, new Color(.8f, .75f, 1f), .18f) : restingTint;
            }
        }

        // Keep health, position, combat state and projectile ownership.
        internal void ChangeLadyBody(int next, Sprite master)
        {
            if (!ranged || art == null || master == null || skin == next) return;
            if (next == DarklightLadySkins.Sylvie && State == AllyState.Dodge)
            {
                State = AllyState.Wait;
                desiredVelocity = body.linearVelocity = Vector2.zero;
            }
            skin = next;
            idle = art.sprite = master;
            ladyPresentation = new DarklightLadyPresentation(art, transform.position, skin);
        }

        void LateUpdate()
        {
            if(ladyPresentation==null)return;
            Vector2 position=transform.position;
            if(!CanTick){ladyPresentation.Pause(position);return;}
            // Match Fabius' camera pixel grid without quantizing the physics root.
            if (art.transform != transform)
                art.transform.position = DarklightCharacterView.SnapRenderPosition(transform.position);
            art.sortingOrder=DarklightSorting.OrderForY(position.y);
            ladyPresentation.SetDodge(State == AllyState.Dodge, desiredVelocity);
            ladyPresentation.Present(position,body.linearVelocity,Model,assist,lab.CombatDelta);
        }

        void FollowPlayer(Vector2 player,float distance)
        {
            float approachDistance=ranged&&State==AllyState.Follow?1.95f:2.6f;
            if(distance<=approachDistance){State=AllyState.Wait;return;}
            State=AllyState.Follow;
            float speed=ranged?DarklightMovementConfig.CanonicalWalkSpeed:Mathf.Lerp(4.8f,6.2f,Mathf.InverseLerp(5f,8f,distance));
            if (ranged)
            {
                // Brake at the follow radius rather than overshooting it and restarting the walk.
                float gap = Mathf.Max(0, distance - 1.95f);
                speed = Mathf.Min(speed, Mathf.Sqrt(2f * 30f * gap), gap / Time.fixedDeltaTime);
            }
            MoveToward(player,speed);
        }

        /// <summary>Faction is determined by the campaign registry, never by collider proximity.</summary>
        public bool CanAssistTarget(DarklightEnemy enemy) =>
            initialized && game != null && game.Map == map && CanAssistTarget(game, enemy);

        internal static bool CanArrowHit(DarklightCampaign game, DarklightCombatLab lab, DarklightEnemy enemy) =>
            CanAssistTarget(game, enemy) && !ReservedForPlayer(lab, enemy);

        static bool CanAssistTarget(DarklightCampaign game, DarklightEnemy enemy)
        {
            if (game == null || enemy == null || !enemy.isActiveAndEnabled ||
                enemy.Boss || enemy.IsLucius || enemy.Visitor != DarklightVisitor.None || enemy.Resolved ||
                enemy.Health == null || enemy.Health.IsDead || !enemy.AcceptDamage ||
                enemy.GetComponent<DarklightCampaignAlly>() != null) return false;
            var receiver = enemy.GetComponent<DarklightCombatant>();
            if (receiver == null || receiver.player) return false;
            foreach (var current in game.MapEnemies) if (current == enemy) return true;
            return false;
        }

        bool ReservedForPlayer(DarklightEnemy enemy) => ReservedForPlayer(lab, enemy);

        static bool ReservedForPlayer(DarklightCombatLab lab, DarklightEnemy enemy)
        {
            if (enemy == null || lab == null || lab.Player == null) return true;
            // Preserve launch, stagger/finisher openings and the player's active air juggle.
            return enemy.Airborne || enemy.Vulnerable || lab.Player.AirCombo?.Target == enemy;
        }

        DarklightEnemy SelectTarget()
        {
            DarklightEnemy best = null;
            float bestScore = float.MinValue;
            Vector2 player = lab.Player.transform.position;
            var playerModel = lab.Player.Model;
            bool playerFighting = playerModel.State == CombatState.Attack || playerModel.State == CombatState.Charging || playerModel.ComboCount > 0;
            bool playerHurt = Time.time <= recentPlayerHurtUntil || playerModel.State == CombatState.Hurt;
            foreach (var enemy in game.MapEnemies)
            {
                if (!CanAssistTarget(enemy) || ReservedForPlayer(enemy)) continue;
                float toPlayer = Vector2.Distance(enemy.transform.position, player);
                float toAlly = Vector2.Distance(enemy.transform.position, body.position);
                if (toPlayer > 8.5f || toAlly > 10.5f) continue;
                bool attacking = enemy.StateName == "Preparando" || enemy.StateName == "Ataque";
                bool facingEnemy = playerFighting && toPlayer <= 4.2f &&
                    Vector2.Angle(playerModel.Facing, (Vector2)enemy.transform.position - player) <= 75f;
                bool clearSight = DarklightNavigation.Clear(body.position, enemy.transform.position);
                float score = (attacking ? 20f : 0f)
                    + (playerHurt && toPlayer < 3.5f ? 14f : 0f)
                    + (facingEnemy ? 10f : 0f)
                    + (clearSight ? 6f : 0f)
                    + (enemy == target ? 2.5f : 0f)
                    - toPlayer - toAlly * .35f;
                if (score <= bestScore) continue;
                best = enemy;
                bestScore = score;
            }
            return best;
        }

        internal void Regroup()
        {
            if(!initialized||!ranged)return;
            if(health.IsDead)
            {
                health.SetMaxHealth(health.MaxHealth,false);
                Model=new CombatModel(new CombatLoadout {lights=new[] {assist}});
                ladyPresentation?.ResetDefeat();
                recovery=0;
            }
            target=null;
            route.Clear();
            repath=0;
            Model.FinishAttackContact();
        }

        void MoveToward(Vector2 destination,float speed=DarklightMovementConfig.CanonicalWalkSpeed)
        {
            Rect bounds = map.Bounds;
            const float margin = .4f;
            destination.x = Mathf.Clamp(destination.x, bounds.xMin + margin, bounds.xMax - margin);
            destination.y = Mathf.Clamp(destination.y, bounds.yMin + margin, bounds.yMax - margin);
            Vector2 direction = destination - body.position;
            if (!DarklightNavigation.Clear(body.position, destination))
            {
                if (repath <= 0)
                {
                    DarklightNavigation.Instance?.FindPath(body.position, destination, route);
                    repath = .5f;
                }
                while (route.Count > 0 && Vector2.Distance(body.position, route[0]) < .35f) route.RemoveAt(0);
                direction = route.Count > 0 ? route[0] - body.position : Vector2.zero;
            }
            else route.Clear();
            desiredVelocity = direction.sqrMagnitude > .04f ? direction.normalized * speed : Vector2.zero;
        }

        void FixedUpdate()
        {
            if (body == null) return;
            if(!CanTick){body.linearVelocity=Vector2.zero;return;}
            float step=Time.fixedDeltaTime;
            bool locomotion=State==AllyState.Follow||State==AllyState.Reposition||
                State==AllyState.Wait||State==AllyState.Dodge;
            Vector2 requested=ranged&&locomotion
                ? Vector2.MoveTowards(body.linearVelocity,desiredVelocity,30f*step)
                : desiredVelocity;
            body.linearVelocity=DarklightNavigation.SlidingVelocity(body,requested,step);
        }

        void Hurt(float amount)
        {
            if (amount <= 0) return;
            recovery = .65f;
            Model?.Hurt(health.IsDead, recovery);
            State = health.IsDead ? AllyState.Incapacitated : AllyState.Recovery;
            Stop();
        }

        void Stop()
        {
            desiredVelocity = Vector2.zero;
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        /// <summary>Floor mark that announces the arrow during the release wind-up.</summary>
        void TelegraphWindup()
        {
            if (target == null) return;
            if (Model.StateTime >= assist.startup) return;
            Vector2 foe = (Vector2)target.transform.position + Vector2.up * .62f;
            Vector2 origin = ladyPresentation != null
                ? ladyPresentation.AimAt(foe, Model.AttackSerial, false) : body.position;
            if (telegraph == null) return;
            Vector2 heading = foe - origin;
            float distance = heading.magnitude;
            if (distance <= .01f) return;
            telegraph.Show(origin, heading / distance, Mathf.Max(1.2f, distance),
                DarklightThreat.Projectile, Mathf.Clamp01(Model.StateTime / Mathf.Max(.01f, assist.startup)));
        }

        void OnDisable()
        {
            Stop();
            Model?.FinishAttackContact();
            if (art != null) art.color = restingTint;
        }

        void OnDestroy()
        {
            if (health != null) health.OnDamageReceived -= Hurt;
            if (telegraphObject != null) Destroy(telegraphObject);
            ReleaseDefinition();
        }

        void ReleaseDefinition()
        {
            if (assist == null) return;
            if (Application.isPlaying) Destroy(assist);
            else DestroyImmediate(assist);
            assist = null;
        }
    }
}
