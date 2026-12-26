using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        readonly DarklightChallengeAttempt challengeAttempt = new();
        float challengeHealth, challengeMaxHealth;
        bool pendingChallengeDuel, pendingChallengeStories;int pendingChallengeDuelForm;

        bool CanRecordChallenges => !Training && !previewMode && Progress != null && health != null;
        void BeginChallengeEncounter()
        {
            if (CanRecordChallenges) challengeAttempt.Begin(Progress, health.HealthPercent);
        }
        void FinishPendingChallengeDuel()
        {
            if (!pendingChallengeDuel) return;
            pendingChallengeDuel=false;
            if (!CanRecordChallenges) return;
            challengeAttempt.Defeat(true,pendingChallengeDuelForm,pendingChallengeStories);
            challengeAttempt.Finish(true);
        }
        void TickChallenges()
        {
            if (!CanRecordChallenges) { challengeAttempt.Reset(); return; }
            var model = lab.Player.Model;
            bool attacking = model.State == CombatState.Attack;
            bool heavy = model.Attack != null && model.Attack.kind is StrikeKind.Heavy or StrikeKind.Charged;
            challengeAttempt.ObserveAttack(model.AttackSerial, heavy, attacking);
            if (MapRegion == 6 && Vector2.Distance(lab.Player.transform.position, AbyssSecretPoint) < 1.25f)
                Progress.UnlockChallenge(DarklightChallenge.VeilExplorer);
        }
        void ChallengeHealthChanged(float current, float maximum)
        {
            if (CanRecordChallenges && maximum == challengeMaxHealth)
                challengeAttempt.Heal(current - challengeHealth);
            challengeHealth = current; challengeMaxHealth = maximum;
        }
        void ChallengeHit(AttackDefinition attack, int serial)
        {
            if (!CanRecordChallenges) return;
            challengeAttempt.Hit(serial, attack.kind is StrikeKind.Heavy or StrikeKind.Charged, (int)Weapons.Equipped.id, Form);
        }
        void ChallengeDefeated(DarklightEnemy enemy)
        {
            if (CanRecordChallenges) challengeAttempt.Defeat(enemy.Boss || enemy.IsLucius, Form, OnlyUltimateLokiForm && Form==2);
        }
    }
}
