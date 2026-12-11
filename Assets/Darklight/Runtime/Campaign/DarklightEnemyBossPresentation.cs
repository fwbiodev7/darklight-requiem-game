using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightEnemy
    {
        float campaignBossPhasePoseUntil;
        bool UsesCampaignBossMotion => UsesOfficialCombatArt &&
            (kind == RequiemEnemyKind.Matriarch || kind == RequiemEnemyKind.KaelFractured);
        string CampaignBossActor => kind == RequiemEnemyKind.Matriarch ? "MatriarcaRubra" : "Nero";
        bool HasCampaignBossFall => UsesCampaignBossMotion;

        bool PresentCampaignBossFrame(string action, int direction, int phase)
        {
            var sprite = DarklightCastActionFrames.GetCampaignBoss(CampaignBossActor, action, direction, phase);
            if (sprite == null) return false;
            art.sprite = sprite;
            art.flipX = false;
            art.transform.localScale = Vector3.one * PresentationScale;
            return true;
        }

        bool TryPresentCampaignBossPose(int index)
        {
            if (!UsesCampaignBossMotion || index != 0 || Health.IsDead || purificationReady || Resolved)
                return false;
            // Damage acknowledgement uses the existing complete guard figure.
            // It never interrupts a committed attack or changes invulnerability.
            if (state == 0 && (damageTintUntil > clock || campaignBossPhasePoseUntil > clock) &&
                poses != null && poses.Length > 3)
            {
                art.sprite = poses[3];
                art.flipX = false;
                art.transform.localScale = Vector3.one * PresentationScale;
                return true;
            }
            int direction = DarklightCharacterView.DirectionIndex(facing);
            // Ready/settled poses form a restrained idle without moving the feet,
            // scaling the body, or substituting attack contact frames.
            int phase = Mathf.Repeat(clock, 1.8f) < .32f ? 4 : 0;
            return PresentCampaignBossFrame("Attack", direction, phase);
        }

        void BeginCampaignBossPhasePresentation()
        {
            if (UsesCampaignBossMotion) campaignBossPhasePoseUntil = clock + .5f;
        }

        bool TryPresentCampaignBossAttack(int index)
        {
            if (!UsesCampaignBossMotion || state == 0 || Health.IsDead) return false;
            int phase = DarklightCastActionFrames.EnemyAttackPhase(state == 1, timer,
                windup, impactDuration, recoveryDuration);
            return PresentCampaignBossFrame("Attack", DarklightCharacterView.DirectionIndex(locked), phase);
        }

        void PresentExpandedBossTransition()
        {
            if (!UsesCampaignBossMotion) { Show(0); return; }
            // A stable guard resolves back to ready during the existing .85 s
            // transition. No new attack, flash, gameplay timer or phase is added.
            if (phaseTransition > .35f && poses != null && poses.Length > 3)
            {
                art.sprite = poses[3];
                art.flipX = false;
                art.transform.localScale = Vector3.one * PresentationScale;
            }
            else if (!PresentCampaignBossFrame("Attack", DarklightCharacterView.DirectionIndex(facing), 4))
                Show(0);
        }
    }
}
