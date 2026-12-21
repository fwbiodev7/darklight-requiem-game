using UnityEngine;

namespace Darklight
{
    [RequireComponent(typeof(HealthSystem))]
    public sealed class DarklightCombatant : MonoBehaviour
    {
        public bool player;
        public bool IsCampaignAlly => TryGetComponent<DarklightCampaignAlly>(out _);
        HealthSystem _health;
        public HealthSystem Health => _health != null ? _health : (_health = GetComponent<HealthSystem>());
        DarklightFighter _fighter;
        DarklightFighter fighter => _fighter != null ? _fighter : (_fighter = GetComponent<DarklightFighter>());
        DarklightEnemy _enemy;
        DarklightEnemy enemy => _enemy != null ? _enemy : (_enemy = GetComponent<DarklightEnemy>());
        void Awake()
        {
            _health = GetComponent<HealthSystem>();
            if (_health != null) _health.SetInvincibilityDuration(player && DarklightCampaign.Instance!=null?.28f:0);
            _fighter = GetComponent<DarklightFighter>();
            _enemy = GetComponent<DarklightEnemy>();
        }
        public bool Receive(float damage, Vector2 force,bool unblockable=false,Vector2? contact=null)
        {
            if (IsCampaignAlly || Health.IsDead) return false;
            var enemy=player?null:GetComponent<DarklightEnemy>();
            if(enemy!=null&&(!enemy.AcceptDamage||enemy.TryGuardHit(force)||enemy.EvadeStrike()))return false;
            var combatModel=fighter?.Model??enemy?.CombatModel;
            if (combatModel != null && combatModel.Defend(-force, unblockable))
            { DarklightCombatLab.Instance?.Feedback(transform.position + Vector3.up, true);DarklightCombatLab.Instance?.Coach?.Record(combatModel.Invulnerable?DarklightLesson.Dodge:DarklightLesson.Parry); if(player&&combatModel.Invulnerable)DarklightCampaign.Instance?.Evaded(combatModel.Clock-combatModel.StateTime);else if(player&&combatModel.PerfectParry&&!unblockable){DarklightAtmosphereController.Current?.Strike(contact??((Vector2)transform.position+Vector2.up*.65f),-force,false,false,false,0,true);
                GetComponent<DarklightCharacterView>()?.PresentTemporalContact(force.sqrMagnitude>.0001f?-force.normalized:combatModel.Facing,contact);DarklightCampaign.Instance?.Defended();} return false; }
            if(player)damage *= DarklightCampaign.Instance?.IncomingMultiplier ?? 1;
            if(player && (Health.IsInvincible||DarklightCampaign.Instance?.ShadowInvulnerable==true))return false;
            if(player&&DarklightCampaign.Instance?.Training==true&&!DarklightCampaign.Instance.TrainingDamage)return false;
            if(player&&DarklightCampaign.Instance!=null)damage=DarklightCampaign.Instance.ProtectAwakening(damage);
            if(enemy!=null && !Health.IsInvincible)damage=enemy.ProtectPurification(damage);
            float before=Health.CurrentHealth;Health.TakeDamage(damage);float lost=before-Health.CurrentHealth;
            if(lost<=0)return false;
            if(player) { if(DarklightCampaign.Instance != null)Health.SetInvincibilityDuration(.28f); DarklightCampaign.Instance?.Damaged(lost); }
            if(enemy?.IsLucius==true)enemy.ReactToLuciusDamage();
            else combatModel?.Hurt(Health.IsDead,DarklightCampaign.Instance?.ResistsStagger==true?.12f:.18f);
            DarklightCombatLab.Instance?.Feedback(transform.position + Vector3.up, false);
            return true;
        }
    }
}
