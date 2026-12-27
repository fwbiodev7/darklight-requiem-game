using System;
using UnityEngine;

namespace Darklight
{
    public enum DarklightChallenge
    {
        BladeDance, AbyssalPrecision, BeyondTime, WeaponMaster, Untouchable,
        PastEchoes, Brothers, AgainstFate, VeilExplorer, ChaosHarmony
    }

    public static class DarklightChallengeCatalog
    {
        public const int Count = 10, Mask = (1 << Count) - 1;
        public static readonly string[] Names = {
            "Dança das Lâminas", "Precisão Abissal", "Além do Tempo", "Mestre das Armas", "Intocável",
            "Ecos do Passado", "Entre Irmãos", "Contra o Destino", "Explorador do Véu", "Harmonia do Caos"
        };
        public static readonly string[] Tasks = {
            "Derrote cinco inimigos consecutivos sem sofrer dano.",
            "Acerte dez ataques pesados consecutivos, sem errar um pesado.",
            "Vença um chefe na forma Deus das Linhas Temporais.",
            "Acerte com Katana e Punhos durante o mesmo confronto.",
            "Vença um confronto sem sofrer dano.",
            "Leia um vestígio secreto de outro mundo.",
            "Vença Lucius sem receber cura durante o duelo.",
            "Vença um confronto após ficar com menos de 15% de vida.",
            "Descubra o esconderijo do Motor Selado na Cripta dos Primeiros.",
            "Acerte ataques nas três formas durante o mesmo confronto."
        };
    }

    public sealed partial class DarklightProgress
    {
        public int challengeMask;
        public string[] legacyChapterAwardDates;
        public bool UnlockChallenge(DarklightChallenge challenge)
        {
            int index = (int)challenge;
            if (index < 0 || index >= DarklightChallengeCatalog.Count || (challengeMask & (1 << index)) != 0) return false;
            challengeMask |= 1 << index;
            RecordAwardUnlocked(index);
            return true;
        }

        // Chapter records and their original dates remain available as campaign history.
        void MigrateChallenges()
        {
            if (version < 3)
            {
                bool allChapters = stageResults != null && stageResults.Length >= 10;
                bool allRelics = relics != null && relics.Length >= 10;
                for (int i = 0; i < 10; i++)
                {
                    allChapters &= stageResults != null && i < stageResults.Length && stageResults[i]?.completed == true;
                    allRelics &= relics != null && i < relics.Length && relics[i];
                }
                obsidianUnlocked |= allChapters && allRelics && (expansionFlags & 15) == 15;
                legacyChapterAwardDates = new string[10];
                if (awardDates != null)
                {
                    Array.Copy(awardDates, legacyChapterAwardDates, Math.Min(10, awardDates.Length));
                    Array.Clear(awardDates, 0, Math.Min(10, awardDates.Length));
                }
                if (lastAwardIndex >= 0 && lastAwardIndex < 10) lastAwardIndex = -1;
                challengeMask = 0;
            }
            challengeMask &= DarklightChallengeCatalog.Mask;
        }
    }

    // Transient attempts belong to a live confrontation, never to chapter completion flags.
    public sealed class DarklightChallengeAttempt
    {
        DarklightProgress progress;
        int killsWithoutDamage, heavyHits, weaponMask, formMask, encounterKills;
        int observedSerial = -1, hitSerial = -1;
        bool pendingHeavy, pendingHit, damaged, healed, endangered;
        public bool Active { get; private set; }

        public void Begin(DarklightProgress profile, float healthFraction)
        {
            if (profile == null) return;
            if (progress != profile) { Reset(); progress = profile; }
            if (Active) return;
            Active = true;
            weaponMask = formMask = encounterKills = 0;
            damaged = healed = false;
            endangered = healthFraction > 0 && healthFraction < .15f;
        }

        public void Reset()
        {
            Active = false; progress = null;
            killsWithoutDamage = heavyHits = 0;
            observedSerial = hitSerial = -1;
            pendingHeavy = pendingHit = false;
        }

        public void ObserveAttack(int serial, bool heavy, bool attacking)
        {
            if (!Active) return;
            if (serial != observedSerial)
            {
                FinishAttack(); observedSerial = serial;
                pendingHeavy = attacking && heavy; pendingHit = false;
            }
            if (!attacking) FinishAttack();
        }

        void FinishAttack()
        {
            if (pendingHeavy && !pendingHit) heavyHits = 0;
            pendingHeavy = false;
        }

        public void Hit(int serial, bool heavy, int weapon, int form)
        {
            if (!Active) return;
            if (weapon == 0 || weapon == 2) weaponMask |= 1 << weapon;
            if (form >= 0 && form <= 2) formMask |= 1 << form;
            if ((weaponMask & 5) == 5) progress.UnlockChallenge(DarklightChallenge.WeaponMaster);
            if ((formMask & 7) == 7) progress.UnlockChallenge(DarklightChallenge.ChaosHarmony);
            if (serial <= hitSerial) return;
            ObserveAttack(serial, heavy, true);
            hitSerial = serial; pendingHit = true;
            if (heavy && ++heavyHits >= 10) progress.UnlockChallenge(DarklightChallenge.AbyssalPrecision);
        }

        public void Damage(float amount, float healthFraction)
        {
            if (!Active || amount <= 0) return;
            damaged = true; killsWithoutDamage = 0;
            if (healthFraction > 0 && healthFraction < .15f) endangered = true;
            if (healthFraction <= 0) Reset();
        }

        public void Heal(float actualAmount) { if (Active && actualAmount > 0) healed = true; }

        public void Defeat(bool boss, int form, bool storiesForm = false)
        {
            if (!Active) return;
            encounterKills++;
            if (++killsWithoutDamage >= 5) progress.UnlockChallenge(DarklightChallenge.BladeDance);
            if (boss && form == 2 && storiesForm) progress.UnlockChallenge(DarklightChallenge.BeyondTime);
        }

        public void Finish(bool lucius = false)
        {
            if (!Active) return;
            FinishAttack();
            if (encounterKills > 0)
            {
                if (!damaged) progress.UnlockChallenge(DarklightChallenge.Untouchable);
                if (endangered) progress.UnlockChallenge(DarklightChallenge.AgainstFate);
                if (lucius && !healed) progress.UnlockChallenge(DarklightChallenge.Brothers);
            }
            Active = false;
        }
    }
}
