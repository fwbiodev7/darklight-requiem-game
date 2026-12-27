using UnityEngine;
namespace Darklight
{
    public sealed partial class DarklightProgress
    {
        // Kept separate from the original 24 awards and transformation progression.
        public int divineLegacyFlags, divineMemoryMask;
        public bool EternityLegacy => (divineLegacyFlags & 1) != 0;
        public bool ThunderLegacy => (divineLegacyFlags & 2) != 0;
        public bool BrothersOath => (divineLegacyFlags & 4) != 0;
        public int DivineAchievementMask => (divineLegacyFlags & 7) << 25;
        public void NormalizeDivineLegacy()
        {
            divineLegacyFlags &= 7; divineMemoryMask &= 63;
            if ((divineLegacyFlags & 3) != 3) divineLegacyFlags &= 3;
        }
        internal void PreserveDivineLegacy(DarklightProgress primary, DarklightProgress backup)
        {
            divineLegacyFlags |= (primary?.divineLegacyFlags ?? 0) | (backup?.divineLegacyFlags ?? 0);
            divineMemoryMask |= (primary?.divineMemoryMask ?? 0) | (backup?.divineMemoryMask ?? 0);
            NormalizeDivineLegacy();
            for (int i = 25; i < 28; i++)
            {
                string date = GetAwardDate(i) ?? primary?.GetAwardDate(i) ?? backup?.GetAwardDate(i);
                if (date == null) continue;
                if (awardDates == null || awardDates.Length < 28) System.Array.Resize(ref awardDates,28);
                awardDates[i] = date;
            }
        }
        public bool ConsecrateDivineLegacy(int legacy)
        {
            if (legacy < 0 || legacy > 2 || (legacy == 2 && (divineLegacyFlags & 3) != 3)) return false;
            int bit = 1 << legacy;
            if ((divineLegacyFlags & bit) != 0) return false;
            divineLegacyFlags |= bit; RecordAwardUnlocked(25 + legacy); return true;
        }
    }
    public static class DarklightDivineLore
    {
        public static readonly string[] Awards = { "Além do Fim dos Tempos", "O Trovão Nunca Morre", "O Juramento dos Dois Irmãos" };
        public static readonly string[] Tasks = { "Leia as memórias, vença os ecos e escolha preservar o futuro no Santuário da Eternidade.", "Resista à tempestade, vença o guardião e retire o martelo no Santuário da Última Tempestade.", "Consagre os dois legados e reúna o selo dos irmãos em qualquer santuário." };
        public static readonly string[] MemoryTitles = { "O ABRIGO", "A PONTE", "O AMANHÃ", "OS NOMES NO ESCUDO", "A ARMA DOS VIVOS", "DUAS MÃOS" };
        public static readonly string[] Memories = {
            "Depois da ponte, um abrigo. Na Guerra do Silêncio Branco, o irmão das possibilidades fechou a fenda por dentro; cada mundo salvo virou outra parede de sua prisão.",
            "Sob as raízes suspensas, um relógio partido marca a ponte: o primeiro futuro salvo começa quando alguém pode atravessar.",
            "Por último, um amanhã. Do outro lado do selo, seu irmão ergue o martelo para que uma criança atravesse. A inscrição termina antes do golpe.",
            "As estátuas não celebram vitórias. Contam os mortais que passaram vivos entre seus escudos. Uma delas continua sem rosto.",
            "Dizem que o guerreiro repousa em Valhalla. Seu martelo ficou aqui: um morto não precisa de armas; os vivos ainda precisam de abrigo.",
            "Duas mãos gravaram o mesmo juramento: enquanto houver uma casa acesa, nenhum mundo será esquecido. Por isso apagaram seus próprios nomes." };
        public static bool AcceptPossibility(int step, int choice) => step switch { 0 => choice == 1, 1 => choice == 0, 2 => choice == 2, _ => false };
    }
}
