using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Darklight
{
    public enum DarklightAwardRarity { Comum = 0, Incomum = 1, Rara = 2, Epica = 3, Lendaria = 4, Suprema = 5 }

    public sealed partial class DarklightProgress
    {
        public string[] awardDates;
        public int lastAwardIndex = -1;

        public int AchievementMask
        {
            get
            {
                int mask = ((expansionFlags & 15) << 20) | (challengeMask & DarklightChallengeCatalog.Mask);
                for (int i = 0; i < 10; i++)
                {
                    if (relics != null && i < relics.Length && relics[i]) mask |= 1 << (10 + i);
                }
                return mask;
            }
        }

        public int Earned
        {
            get
            {
                int n = 0;
                for (int bits = AchievementMask; bits != 0; bits &= bits - 1) n++;
                return n;
            }
        }

        public string GetAwardDate(int index)
        {
            if (awardDates == null || index < 0 || index >= awardDates.Length) return null;
            return string.IsNullOrEmpty(awardDates[index]) ? null : awardDates[index];
        }

        public bool RecordAwardUnlocked(int index)
        {
            if (index < 0 || index >= 28) return false;
            if (awardDates == null || awardDates.Length < 28) Array.Resize(ref awardDates, 28);
            if (!string.IsNullOrEmpty(awardDates[index])) return false;
            awardDates[index] = DateTime.Now.ToString("yyyy-MM-dd");
            lastAwardIndex = index;
            return true;
        }
    }

    public sealed partial class DarklightCampaign
    {
        static readonly Color Brass = new(.94f, .72f, .36f);
        static readonly Color Jade = new(.24f, .87f, .68f);
        static readonly Color Ink = new(.03f, .05f, .066f);

        static readonly string[] RarityLabels = { "COMUM", "INCOMUM", "RARA", "ÉPICA", "LENDÁRIA", "SUPREMA" };
        static readonly Color[] RarityColors =
        {
            new(.76f, .80f, .86f), // Comum
            new(.24f, .87f, .68f), // Incomum
            new(.38f, .68f, 1.00f), // Rara
            new(.74f, .42f, 1.00f), // Épica
            new(1.00f, .62f, .24f), // Lendária
            new(1.00f, .86f, .38f)  // Suprema
        };
        static readonly float[] RarityToastDurations = { 2.8f, 3.1f, 3.4f, 3.8f, 4.2f, 5.0f };

        static readonly string[] Goals =
        {
            "Memória ancestral",
            "Sobreviventes",
            "Purificação",
            "Domínio das armas",
            "Além da Eternidade"
        };
        static readonly string[] Tasks =
        {
            "Recupere a memória ancestral (capítulo 7).",
            "Salve os sobreviventes (capítulo 8).",
            "Purifique Nero no capítulo 9.",
            "Domine Katana e Punhos no capítulo final.",
            "Alcance 100% de conclusão em Darklight: Severance."
        };
        static readonly string[] GoalLore =
        {
            "As inscrições antigas revelam o preço do sangue híbrido.",
            "Em meio às cinzas, alguns ainda aguardam o amanhecer.",
            "A redenção de Nero ecoa além da corrupção do Véu.",
            "Lâmina e punhos em perfeita harmonia no coração do eclipse.",
            "Todos os selos foram despertados. A coroa de Obsidiana aguarda."
        };
        static readonly string[] SecretClues =
        {
            "Pista: ouça a voz antiga nas profundezas do capítulo 7.",
            "Pista: conduza aqueles que resistem ao crepúsculo no capítulo 8.",
            "Pista: nem toda batalha no capítulo 9 exige destruição."
        };

        static DarklightAwardRarity AwardRarity(int n)
        {
            if (n >= 25) return n == 27 ? DarklightAwardRarity.Lendaria : DarklightAwardRarity.Epica;
            if (n == 24) return DarklightAwardRarity.Suprema;
            if (n == 23 || n == 9 || n == 19) return DarklightAwardRarity.Lendaria;
            if (n == 22 || n == 8 || n == 18 || n == 7) return DarklightAwardRarity.Epica;
            if (n == 20 || n == 21 || (n >= 4 && n <= 6) || (n >= 14 && n <= 17)) return DarklightAwardRarity.Rara;
            if ((n >= 2 && n <= 3) || (n >= 11 && n <= 13)) return DarklightAwardRarity.Incomum;
            return DarklightAwardRarity.Comum;
        }

        static string AwardCategory(int n)
        {
            if (n >= 25) return "LEGADOS DIVINOS";
            if (n < 10) return "DESAFIOS";
            if (n < 20) return "EXPLORAÇÃO";
            if (n < 24) return "ASCENSÃO";
            return "LEGADO";
        }

        static bool IsSecretAward(int n) => n >= 20 && n <= 22;

        static string AwardName(int n) =>
            n >= 25 ? DarklightDivineLore.Awards[n - 25] : n < 10 ? DarklightChallengeCatalog.Names[n] : n < 20 ? "Relíquia de " + DarklightStory.Places[n - 10] : Goals[n - 20];

        static string AwardTask(int n) =>
            n >= 25 ? DarklightDivineLore.Tasks[n - 25] : n < 10 ? DarklightChallengeCatalog.Tasks[n] : n < 20 ? "Encontre a relíquia do capítulo " + (n - 9) + "." : Tasks[n - 20];

        static string AwardReward(int n) => n == 25 ? "Legado: Deus das Linhas Temporais" : n == 26 ? "Legado: Deus da Trovoada e Martelo da Trovoada Eterna" : n == 24 ? "Recompensa: Menu Obsidiana Dourada" : n == 19 ? "Recompensa: +1 Elixir / Registro" : "";

        static string AwardDisplayLore(int n)
        {
            if (n >= 25) return DarklightDivineLore.Tasks[n - 25];
            if (n < 10) return DarklightChallengeCatalog.Tasks[n];
            if (n < 20) return "Fragmento preservado em " + DarklightStory.Places[n - 10] + ".";
            return GoalLore[n - 20];
        }

        RectTransform awards, awardToast, treeViewport, featuredFrame;
        Text awardName, awardInfo, awardStatus, awardMeta, awardProgressText, toastKicker, toastTitle, toastDesc;
        Image awardFill, toastAccent, toastTop, toastBottom, featuredBorder;
        RawImage toastMedal, featuredMedal;
        readonly RectTransform[] nodes = new RectTransform[28];
        readonly Image[] rims = new Image[28];
        readonly Image[] nodeFrames = new Image[28];
        int indexAward, awardMask, awardCount, queued, observed, toastIndex, lastAwardFocus = -1;
        float awardTime, repeatAward, toastTime, toastDuration = 3f, treeZoom = 1f;
        Vector2 treePan;
        DarklightProgress observedProfile;
        bool awardsOpen;
        AchievementIcon toastIcon;
        readonly AudioClip[] rarityBells = new AudioClip[6];
        RectTransform backAward;

        Image Plate(Transform p, float x, float y, float w, float h, Color color)
        {
            var b = ImageAt(p, "Painel", x, y, w, h, null);
            b.color = color;
            return b;
        }

        Text Inscription(Transform p, float x, float y, float w, float h, int size, string label, Color tint)
        {
            var a = TextAt(p, "Inscrição", x, y, w, h, size);
            a.text = label; a.color = tint; a.alignment = TextAnchor.MiddleCenter;
            return a;
        }

        Texture2D medalSheet;
        static Rect MedalUV(int i) { i = Mathf.Min(i,24); return new Rect(i % 5 * .2f + .003f, (4 - i / 5) * .2f + .003f, .194f, .194f); }

        void FrameAwards(float top, float bottom)
        {
            Color edge = new(.64f, .075f, .13f);
            Plate(awards, 9, top, 622, 1, edge);
            Plate(awards, 9, bottom, 622, 1, edge);
            foreach (int x in new[] { 9, 630 })
            {
                Plate(awards, x, top, 1, bottom - top, edge);
                foreach (float y in new[] { top, bottom })
                {
                    int sx = x == 9 ? 1 : -1, sy = y == top ? 1 : -1;
                    for (int i = 0; i < 6; i++) Plate(awards, x + sx * (12 - 2 * i), y + sy * 2 * i, 2, 2, edge);
                    Plate(awards, x + sx * 5 - 1, y + sy * 5 - 1, 3, 3, Brass);
                }
            }
        }

        static int CountBits(int mask, int start, int count)
        {
            int n = 0;
            for (int i = start; i < start + count; i++) if ((mask & (1 << i)) != 0) n++;
            return n;
        }

        internal void ShowAwards()
        {
            var data = panel == "Main" ? DarklightProgress.Load() : Progress;
            awardMask = (data?.AchievementMask ?? 0) | (data?.DivineAchievementMask ?? 0);
            awardCount = data?.Earned ?? 0;
            lastAwardFocus = data?.lastAwardIndex ?? -1;
            awardsOpen = true; awardTime = 0; treeZoom = 1f; treePan = new Vector2(0f, 53f);
            indexAward = awardCount == 24 ? 24 : 0;

            if (awards) Destroy(awards.gameObject);
            awards = Plate(overlay, 0, 0, 640, 360, new Color(.012f, .021f, .034f, .995f)).rectTransform;
            awards.gameObject.AddComponent<CanvasGroup>().alpha = 0;

            var art = DarklightDeliveryAssets.Load<Texture2D>("Darklight/Menu/Crimson/LegacyScene");
            if (art)
            {
                var bg = RectAt(awards, "Árvore das Histórias", 0, 0, 640, 360).gameObject.AddComponent<RawImage>();
                bg.texture = art; bg.color = new Color(.34f, .42f, .45f); bg.raycastTarget = false;
            }

            Plate(awards, 0, 0, 640, 53, new Color(.01f, .025f, .04f, .92f));
            Plate(awards, 0, 263, 640, 97, new Color(.01f, .025f, .04f, .95f));
            Plate(awards, 0, 262, 640, 1, Brass);
            FrameAwards(5, 354);
            FrameAwards(262, 349);

            Inscription(awards, 0, 6, 640, 19, 12, "CONQUISTAS", new Color(1, .94f, .8f));
            medalSheet = DarklightDeliveryAssets.Load<Texture2D>("Darklight/Rendering/Medals31");
            if (medalSheet) medalSheet.filterMode = FilterMode.Point;

            Inscription(awards, 0, 25, 640, 13, 7,
                awardCount == 24 ? "100% — CONCLUÍDO   24/24" : $"{awardCount} / 24    •    {awardCount * 100 / 24}%",
                awardCount == 24 ? Brass : Jade);

            Plate(awards, 139, 42, 362, 5, Brass);
            Plate(awards, 140, 43, 360, 3, Ink);
            awardFill = Plate(awards, 140, 43, 0, 3, Jade);

            // Keep pivot at top-left (0, 1) to match RectAt coordinate math so the full tree stays centered in viewport.
            var vpObj = RectAt(awards, "Viewport", 0, 53, 640, 209);
            vpObj.gameObject.AddComponent<RectMask2D>();
            treeViewport = RectAt(vpObj, "TreeRoot", 0, -53, 640, 360);

            int chapDone = CountBits(awardMask, 0, 10);
            int relDone = CountBits(awardMask, 10, 10);
            int objDone = CountBits(awardMask, 20, 4);
            Inscription(treeViewport, 28, 57, 148, 15, 7, $"DESAFIOS {chapDone}/10", Brass);
            Inscription(treeViewport, 464, 57, 148, 15, 7, $"RELÍQUIAS {relDone}/10", Brass);
            Inscription(treeViewport, 245, 245, 150, 15, 6, $"ASCENSÃO {objDone}/4", Brass);

            var branches = RectAt(treeViewport, "Ramos", 0, 0, 640, 360).gameObject;
            branches.AddComponent<CanvasRenderer>();
            var tree = branches.AddComponent<AwardTree>();
            tree.mask = awardMask; tree.raycastTarget = false;

            int visibleNodes = 28;
            for (int i = 0; i < visibleNodes; i++)
            {
                var pos = AwardTree.Point(i);
                var rarity = AwardRarity(i);
                var rim = Plate(treeViewport, pos.x - 15, pos.y - 15, 30, 30, RarityColors[(int)rarity]);
                rim.enabled = false;
                rims[i] = rim; nodes[i] = rim.rectTransform;

                float size = i == 24 ? 42 : i >= 20 ? 28 : 34;
                var frame = Plate(nodes[i], 15 - size * .52f, 15 - size * .52f, size * 1.04f, size * 1.04f,
                    Unlocked(i) ? RarityColors[(int)rarity] * 0.85f : new Color(.20f, .24f, .28f, .65f));
                frame.enabled = false;
                frame.raycastTarget = false;
                nodeFrames[i] = frame;

                var glyph = RectAt(nodes[i], "Selo", 15 - size / 2, 15 - size / 2, size, size).gameObject.AddComponent<AchievementIcon>();
                glyph.rarityColor = RarityColors[(int)rarity];
                glyph.isRecent = (i == lastAwardFocus && Unlocked(i));
                if (medalSheet && i < 25)
                {
                    var icon = glyph.gameObject.transform;
                    var raw = RectAt(icon, "Medalhão", 0, 0, size, size).gameObject.AddComponent<RawImage>();
                    raw.texture = medalSheet; raw.uvRect = MedalUV(i); raw.raycastTarget = false;
                    raw.color = Unlocked(i) ? Color.white : (IsSecretAward(i) ? new Color(.18f, .20f, .26f) : new Color(.44f, .49f, .56f));
                    glyph.medallion = true;
                }
                glyph.Assign(i, Unlocked(i) ? RarityColors[(int)rarity] : new Color(.36f, .42f, .49f));
            }

            // Detailed inspection panel.
            featuredFrame = Plate(awards, 146, 269, 46, 46, Brass).rectTransform;
            featuredBorder = featuredFrame.GetComponent<Image>();
            Plate(featuredFrame, 1, 1, 44, 44, Ink);
            featuredMedal = RectAt(featuredFrame, "Insígnia", 3, 3, 40, 40).gameObject.AddComponent<RawImage>();
            featuredMedal.texture = medalSheet; featuredMedal.enabled = medalSheet != null;

            Plate(awards, 202, 269, 1, 48, Brass);
            awardName = Inscription(awards, 214, 265, 290, 14, 8, "", Brass);
            awardMeta = Inscription(awards, 214, 278, 290, 11, 5, "", Jade);
            awardStatus = Inscription(awards, 214, 289, 290, 11, 5, "", Jade);
            awardInfo = Inscription(awards, 214, 300, 290, 20, 5, "", Color.white);
            awardInfo.horizontalOverflow = HorizontalWrapMode.Wrap;
            awardInfo.verticalOverflow = VerticalWrapMode.Overflow;
            awardProgressText = Inscription(awards, 514, 274, 108, 36, 5, "", Brass);

            backAward = Plate(awards, 258, 323, 124, 21, new Color(.16f, .022f, .048f)).rectTransform;
            Plate(backAward, 0, 0, 124, 1, Brass); Plate(backAward, 0, 20, 124, 1, Brass);
            Inscription(backAward, 0, 0, 124, 21, 7, "VOLTAR", Brass);

            UpdateAwardSelection();
        }

        bool Unlocked(int n) => n == 24 ? awardCount == 24 : (awardMask & (1 << n)) != 0;

        void UpdateAwardSelection()
        {
            var data = panel == "Main" ? DarklightProgress.Load() : Progress;
            int visibleNodes = 28;
            for (int i = 0; i < visibleNodes; i++)
            {
                bool sel = i == indexAward;
                nodes[i].localScale = Vector3.one * (sel ? 1.17f : 1f);
                var icon = nodes[i].GetComponentInChildren<AchievementIcon>();
                if (icon != null) icon.Focus(sel);
            }

            var rarity = AwardRarity(indexAward);
            Color rCol = RarityColors[(int)rarity];
            bool unlocked = Unlocked(indexAward);
            bool hiddenSecret = !unlocked && IsSecretAward(indexAward);

            featuredBorder.color = unlocked ? rCol : new Color(.38f, .42f, .48f);
            featuredMedal.uvRect = MedalUV(indexAward);
            featuredMedal.enabled = medalSheet != null && indexAward < 25;
            featuredMedal.color = unlocked ? Color.white : (hiddenSecret ? new Color(.16f, .18f, .24f) : Color.gray);

            awardName.color = unlocked ? rCol : Brass;
            awardName.text = hiddenSecret ? "CONQUISTA SECRETA" : AwardName(indexAward);
            awardMeta.color = rCol;
            awardMeta.text = $"{AwardCategory(indexAward)}  •  {RarityLabels[(int)rarity]}";

            string date = unlocked ? data?.GetAwardDate(indexAward) : null;
            awardStatus.color = unlocked ? Jade : new Color(.78f, .70f, .52f);
            awardStatus.text = indexAward == 24
                ? (date != null ? $"CONQUISTA SUPREMA  •  {date}" : "CONQUISTA SUPREMA")
                : unlocked
                    ? (date != null ? $"DESBLOQUEADA  •  {date}" : "DESBLOQUEADA")
                    : (hiddenSecret ? "SECRETA — PISTA DISPONÍVEL" : "BLOQUEADA");

            string reward = AwardReward(indexAward);
            if (hiddenSecret)
                awardInfo.text = SecretClues[indexAward - 20];
            else
                awardInfo.text = string.IsNullOrEmpty(reward) ? AwardTask(indexAward) : $"{AwardTask(indexAward)}  {reward}";

            string prog = indexAward < 10
                ? $"DESAFIOS\n{CountBits(awardMask, 0, 10)} / 10\n{(unlocked ? "1 / 1" : "0 / 1")}"
                : indexAward < 20
                    ? $"RELÍQUIAS\n{CountBits(awardMask, 10, 10)} / 10\n{(unlocked ? "1 / 1" : "0 / 1")}"
                    : indexAward == 24
                        ? $"CONCLUSÃO\n{awardCount} / 24\n{awardCount * 100 / 24}%"
                        : indexAward >= 25 ? $"LEGADOS DIVINOS\n{CountBits(awardMask, 25, 3)} / 3" : $"ASCENSÃO\n{CountBits(awardMask, 20, 4)} / 4\n{(unlocked ? "1 / 1" : "0 / 1")}";
            awardProgressText.text = prog + (treeZoom > 1.01f ? "\n[Z] 1x" : "\n[Z] ZOOM");
        }

        void NavigateAwards()
        {
            awardTime += Time.unscaledDeltaTime;
            var cg = awards.GetComponent<CanvasGroup>();
            if (awardTime < .4f) cg.alpha = Mathf.Clamp01(awardTime * 6f);
            else if (cg.alpha < 1f) cg.alpha = 1f;

            awardFill.rectTransform.sizeDelta = new Vector2(360f * awardCount / 24f * Mathf.SmoothStep(0, 1, awardTime * 1.4f), 3);
            if (awardCount == 24)
                awardFill.color = Color.Lerp(Brass, Color.white, .22f + .19f * Mathf.Sin(awardTime * 3));

            var input = lab.Input;
            var nav = input.Menu("Navigate").ReadValue<Vector2>();
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            bool click = mouse?.leftButton.wasPressedThisFrame == true;
            bool Over(RectTransform r) => RectTransformUtility.RectangleContainsScreenPoint(r, mouse.position.ReadValue(), awardName.canvas.worldCamera);

            if (input.Menu("Cancel").WasPressedThisFrame() || input.Menu("Pause").WasPressedThisFrame() || click && Over(backAward))
            {
                awardsOpen = false; awards.gameObject.SetActive(false); MenuSound(); return;
            }

            if (kb != null && kb.zKey.wasPressedThisFrame)
            {
                treeZoom = treeZoom > 1.1f ? 1f : 1.42f;
                UpdateAwardSelection();
            }
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (scroll > 0.1f) treeZoom = Mathf.Min(1.55f, treeZoom + 0.15f);
                else if (scroll < -0.1f) treeZoom = Mathf.Max(1f, treeZoom - 0.15f);
            }

            int visibleNodes = 28;
            int old = indexAward;
            if (mouse != null && (click || mouse.delta.ReadValue().sqrMagnitude > 0))
                for (int i = 0; i < visibleNodes; i++) if (Over(nodes[i])) indexAward = i;

            if (nav.sqrMagnitude < .2f) repeatAward = 0;
            else if (Time.unscaledTime >= repeatAward)
            {
                repeatAward = Time.unscaledTime + .18f;
                Vector2 axis = Mathf.Abs(nav.x) > Mathf.Abs(nav.y) ? Vector2.right * Mathf.Sign(nav.x) : Vector2.down * Mathf.Sign(nav.y);
                float best = float.MaxValue;
                for (int j = 0; j < visibleNodes; j++)
                {
                    var delta = AwardTree.Point(j) - AwardTree.Point(old);
                    float along = Vector2.Dot(delta, axis);
                    if (along < 8) continue;
                    float score = delta.sqrMagnitude / along;
                    if (score < best) { indexAward = j; best = score; }
                }
            }
            if (old != indexAward) { MenuSound(); UpdateAwardSelection(); }

            // Smooth zoom & auto-center on selected node (top-left pivot at (0, 53) in awards space).
            if (treeViewport != null)
            {
                Vector2 targetPan = new Vector2(0f, 53f);
                if (treeZoom > 1.01f)
                {
                    Vector2 p = AwardTree.Point(indexAward);
                    targetPan = new Vector2(320f - p.x * treeZoom, 157f - (p.y - 53f) * (treeZoom - 1f));
                }
                treePan = Vector2.Lerp(treePan, targetPan, Mathf.Clamp01(Time.unscaledDeltaTime * 9f));
                treeViewport.localScale = Vector3.Lerp(treeViewport.localScale, Vector3.one * treeZoom, Mathf.Clamp01(Time.unscaledDeltaTime * 9f));
                treeViewport.anchoredPosition = treePan;
            }
        }

        AudioClip GetRarityBell(DarklightAwardRarity rarity)
        {
            int idx = Mathf.Clamp((int)rarity, 0, rarityBells.Length - 1);
            if (rarityBells[idx] != null) return rarityBells[idx];
            int rate = 24000;
            float dur = rarity switch
            {
                DarklightAwardRarity.Suprema => 1.6f,
                DarklightAwardRarity.Lendaria => 1.25f,
                DarklightAwardRarity.Epica => 1.05f,
                DarklightAwardRarity.Rara => 0.9f,
                _ => 0.72f
            };
            int len = Mathf.RoundToInt(rate * dur);
            var samples = new float[len];
            float[] freqs = rarity switch
            {
                DarklightAwardRarity.Suprema => new[] { 523.25f, 659.25f, 783.99f, 1046.50f },
                DarklightAwardRarity.Lendaria => new[] { 440f, 554.37f, 659.25f, 880f },
                DarklightAwardRarity.Epica => new[] { 392f, 493.88f, 587.33f },
                DarklightAwardRarity.Rara => new[] { 392f, 523.25f },
                DarklightAwardRarity.Incomum => new[] { 440f, 554.37f },
                _ => new[] { 587.33f }
            };
            for (int j = 0; j < len; j++)
            {
                float t = j / (float)rate;
                float sum = 0f;
                for (int k = 0; k < freqs.Length; k++)
                {
                    float delay = k * 0.085f;
                    if (t < delay) continue;
                    float lt = t - delay;
                    float env = Mathf.Min(1f, lt * 85f) * Mathf.Exp(-(rarity == DarklightAwardRarity.Suprema ? 3.2f : 5.5f) * lt);
                    sum += env * (Mathf.Sin(lt * freqs[k] * Mathf.PI * 2f) + 0.35f * Mathf.Sin(lt * freqs[k] * Mathf.PI * 4f));
                }
                samples[j] = Mathf.Clamp(sum * 0.14f, -0.45f, 0.45f);
            }
            var clip = AudioClip.Create($"Award_{rarity}", len, 1, rate, false);
            clip.SetData(samples, 0);
            rarityBells[idx] = clip;
            return clip;
        }

        void ObserveAwards()
        {
            if (observedProfile != Progress)
            {
                observedProfile = Progress;
                observed = (Progress?.AchievementMask ?? 0) | (Progress?.DivineAchievementMask ?? 0);
                queued = 0; toastTime = 0;
                if (awardToast) awardToast.gameObject.SetActive(false);
            }
            if (Progress == null || Training || previewMode) return;
            int current = Progress.AchievementMask | Progress.DivineAchievementMask;
            int newlyUnlocked = current & ~observed;
            if ((current & 0xffffff) == 0xffffff && (observed & 0xffffff) != 0xffffff) newlyUnlocked |= 1 << 24;
            if (newlyUnlocked != 0)
            {
                for (int b = 0; b < 28; b++)
                    if ((newlyUnlocked & (1 << b)) != 0) Progress.RecordAwardUnlocked(b);
                SaveCheckpoint();
            }
            queued |= newlyUnlocked;
            observed |= current;

            if (!Active)
            {
                if (awardToast) awardToast.gameObject.SetActive(false);
                return;
            }

            if (toastTime <= 0)
            {
                if (queued == 0) return;
                toastIndex = 0;
                while ((queued & (1 << toastIndex)) == 0) toastIndex++;
                queued &= ~(1 << toastIndex);

                var rarity = AwardRarity(toastIndex);
                Color rCol = RarityColors[(int)rarity];
                toastDuration = RarityToastDurations[(int)rarity];

                if (!awardToast)
                {
                    awardToast = Plate(uiRoot, 0, 0, 260, 44, new Color(.016f, .032f, .048f, .96f)).rectTransform;
                    toastAccent = Plate(awardToast, 0, 0, 3, 44, Brass);
                    toastTop = Plate(awardToast, 0, 0, 260, 1, Brass);
                    toastBottom = Plate(awardToast, 0, 43, 260, 1, Brass);
                    toastIcon = RectAt(awardToast, "Selo", 8, 8, 28, 28).gameObject.AddComponent<AchievementIcon>();
                    toastMedal = RectAt(toastIcon.transform, "Medalhão", 0, 0, 28, 28).gameObject.AddComponent<RawImage>();
                    toastMedal.raycastTarget = false;
                    toastKicker = Inscription(awardToast, 40, 3, 214, 11, 5, "", Jade);
                    toastTitle = Inscription(awardToast, 40, 14, 214, 14, 7, "", Brass);
                    toastDesc = Inscription(awardToast, 40, 28, 214, 12, 5, "", Color.white);
                }

                if (!medalSheet) medalSheet = DarklightDeliveryAssets.Load<Texture2D>("Darklight/Rendering/Medals31");
                if (medalSheet && toastIndex < 25) { medalSheet.filterMode = FilterMode.Point; toastMedal.texture = medalSheet; toastMedal.uvRect = MedalUV(toastIndex); toastMedal.enabled = true; toastIcon.medallion = true; }
                else { toastMedal.enabled = false; toastIcon.medallion = false; }

                toastAccent.color = rCol;
                toastTop.color = rCol;
                toastBottom.color = rCol * 0.7f;
                toastKicker.color = rCol;
                toastKicker.text = $"CONQUISTA {RarityLabels[(int)rarity]}  •  {AwardCategory(toastIndex)}";
                toastTitle.color = rarity == DarklightAwardRarity.Suprema ? new Color(1f, .94f, .62f) : Color.white;
                toastTitle.text = AwardName(toastIndex);
                toastDesc.text = AwardTask(toastIndex);
                toastIcon.rarityColor = rCol;
                toastIcon.Assign(toastIndex, rCol);
                toastTime = toastDuration;

                if (lab?.Player != null)
                {
                    string pfx = rarity == DarklightAwardRarity.Suprema ? "level-up" : "achievement";
                    DarklightPixelFXBank.Play(pfx, lab.Player.transform.position + Vector3.up * 1.45f, rCol, rarity == DarklightAwardRarity.Suprema ? 1.15f : 0.9f, 0, -1);
                }

                if (!DarklightAutomation.Silent)
                {
                    if (!awardToast.TryGetComponent<AudioSource>(out var audio)) audio = awardToast.gameObject.AddComponent<AudioSource>();
                    awardToast.gameObject.SetActive(true);
                    audio.PlayOneShot(GetRarityBell(rarity), CategoryVolume(DarklightAudioCategory.Interface));
                }
            }

            toastTime -= Time.unscaledDeltaTime;
            bool visible = toastTime > 0;
            awardToast.gameObject.SetActive(visible);
            if (visible)
            {
                float progressIn = Mathf.Clamp01((toastDuration - toastTime) * 4.2f);
                float progressOut = Mathf.Clamp01(toastTime * 3.5f);
                float slide = Mathf.SmoothStep(0f, 1f, Mathf.Min(progressIn, progressOut));
                awardToast.anchoredPosition = new Vector2(Mathf.Lerp(652f, 372f, slide), -74f);
                toastIcon.Glow(toastTime);
            }
        }
    }

    internal sealed class AwardTree : MaskableGraphic
    {
        public int mask;
        int lastBeat;
        void Update()
        {
            int beat = (int)(Time.unscaledTime * 8);
            if (beat == lastBeat || DarklightCampaign.Instance?.ReducedFlashes == true) return;
            lastBeat = beat;
            if (mask != 0) SetVerticesDirty();
        }
        static readonly Vector2[] branch = { new(235, 205), new(171, 232), new(99, 211), new(46, 175), new(184, 160), new(113, 146), new(64, 106), new(236, 116), new(183, 94), new(126, 91) };
        static readonly int[] parents = { 20, 0, 1, 2, 0, 4, 5, 4, 7, 8 };
        public static Vector2 Point(int i)
        {
            if (i >= 25) return i == 25 ? new Vector2(278,219) : i == 26 ? new Vector2(362,219) : new Vector2(362,176);
            if (i >= 20) return new Vector2(320, 227 - (i - 20) * 36);
            var p = branch[i % 10]; return i < 10 ? p : new Vector2(640 - p.x, p.y);
        }
        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            for (int i = 0; i < (mask == 0xffffff ? 25 : 24); i++)
            {
                if (i == 20) continue;
                int parent = i >= 20 ? i - 1 : parents[i % 10];
                var a = Point(parent + (i >= 10 && i < 20 && parent < 10 ? 10 : 0));
                var b = Point(i);
                for (int layer = 0; layer < 3; layer++)
                {
                    Color c = layer == 0 ? new Color(.028f, .018f, .035f) : layer == 1 ? new Color(.37f, .23f, .12f) :
                        i == 24 || (mask & (1 << i)) != 0 ? new Color(1, .76f, .35f) : new Color(.38f, .42f, .45f);
                    for (int j = 0; j <= 36; j++)
                    {
                        float t = j / 36f;
                        var p = new Vector2(Mathf.Lerp(a.x, b.x, t), Mathf.SmoothStep(a.y, b.y, t));
                        float r = (layer == 0 ? 4 : layer == 1 ? 2 : 1) * (i >= 20 ? 1.4f : 1);
                        var v = rectTransform.rect.min + new Vector2(Mathf.Round(p.x), 360 - Mathf.Round(p.y)) - Vector2.one * r;
                        int k = m.currentVertCount;
                        Color shade = layer == 2 && (mask & (1 << i)) != 0 && (lastBeat + j + i) % 37 < 3 ? new Color(.55f, 1, .8f) : c;
                        m.AddVert(v, shade, Vector2.zero); m.AddVert(v + Vector2.up * r * 2, shade, Vector2.zero);
                        m.AddVert(v + Vector2.one * r * 2, shade, Vector2.zero); m.AddVert(v + Vector2.right * r * 2, shade, Vector2.zero);
                        m.AddTriangle(k, k + 1, k + 2); m.AddTriangle(k, k + 2, k + 3);
                        if (layer == 2 && i < 20 && (j == 12 || j == 24))
                        {
                            bool lit = (mask & (1 << i)) != 0;
                            float side = (j == 12 ? 1 : -1) * 4.5f;
                            var leafPos = v + new Vector2(side * (i < 10 ? -1 : 1), 3.5f);
                            Color leafCol = lit ? new Color(.24f, .72f, .56f, .85f) : new Color(.16f, .22f, .24f, .72f);
                            int lk = m.currentVertCount;
                            m.AddVert(leafPos, leafCol, Vector2.zero); m.AddVert(leafPos + Vector2.up * 2.5f, leafCol, Vector2.zero);
                            m.AddVert(leafPos + Vector2.one * 2.5f, leafCol, Vector2.zero); m.AddVert(leafPos + Vector2.right * 2.5f, leafCol, Vector2.zero);
                            m.AddTriangle(lk, lk + 1, lk + 2); m.AddTriangle(lk, lk + 2, lk + 3);
                        }
                    }
                }
            }
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class AchievementIcon : MaskableGraphic
    {
        static readonly ulong[] seals = {
            0x1e386060703e0c00,0x814224183c7e1800,0x0818387cfeee7c00,0x3c42818181423c00,
            0x183c7eff7e241800,0x183c66c3663c1800,0x081c3e7f3e1c0800,0x08492a6b7f6b6b00,
            0x42427e7e427e4200,0x1818187e18183c18,0x18183c7e5a3c1800,0x3c7ec39981c37e3c,
            0x7e7e3c1818183c00,0x3c18183c42667e00,0x665a3c183a581800,0x183c5aff5a3c1800,
            0x3c7e5a7e3c241800,0x18187e1818181800,0x183c7edb7e3c1800,0x66ffff7e3c180000,
            0x0066ffdbdbdb6600,0x66185a7e7e240000,0x81422418187e1800,0x814224182442a500,0x0099dbff7e007e00};
        public bool medallion;
        public bool isRecent;
        public Color rarityColor = new(.32f, 1, .77f);
        bool focus;
        public void Focus(bool value) { focus = value; SetVerticesDirty(); }
        int id;
        float pulse;
        public void Assign(int n, Color tint) { id = n; color = tint; raycastTarget = false; SetVerticesDirty(); }
        public void Glow(float t) { pulse = t; SetVerticesDirty(); }
        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            var r = rectTransform.rect;
            void Dot(float x, float y, float s, Color c)
            {
                int k = m.currentVertCount;
                Vector2 p = r.min + new Vector2(x, y);
                m.AddVert(p, c, Vector2.zero); m.AddVert(p + Vector2.up * s, c, Vector2.zero);
                m.AddVert(p + Vector2.one * s, c, Vector2.zero); m.AddVert(p + Vector2.right * s, c, Vector2.zero);
                m.AddTriangle(k, k + 1, k + 2); m.AddTriangle(k, k + 2, k + 3);
            }
            if (medallion)
            {
                if (focus || isRecent)
                {
                    Color ring = focus ? rarityColor : new Color(.24f, .87f, .68f, .75f);
                    float radius = r.width * (focus ? .55f : .52f);
                    int dots = focus ? 48 : 24;
                    for (int i = 0; i < dots; i++)
                    {
                        float angle = i * Mathf.PI * 2f / dots;
                        Dot(r.width * .5f + Mathf.Cos(angle) * radius - 1, r.height * .5f + Mathf.Sin(angle) * radius - 1, 2, ring);
                    }
                }
                return;
            }
            float u = r.width / 18;
            for (int y = -10; y <= 10; y++)
                for (int x = -10; x <= 10; x++)
                {
                    int d = x * x + y * y;
                    if (d > 81 && !(focus && (x == 0 || y == 0))) continue;
                    Color edge = focus ? new Color(1, .84f, .38f) : color.r < .4f && color.g < .5f ? Color.gray : new Color(.76f, .51f, .23f);
                    Color c = d >= 73 ? Color.black : d >= 55 ? edge * (y >= 0 ? 1 : .73f) : new Color(.025f, .045f, .08f);
                    if (x == 0 && Mathf.Abs(y) >= 8 || y == 0 && Mathf.Abs(x) >= 8) c = edge;
                    Dot((x + 8.5f) * u, (y + 8.5f) * u, u, c);
                }
            float step = r.width / 15;
            for (int i = 0; i < 64; i++) if ((seals[id % seals.Length] & (1UL << i)) != 0)
                    Dot((i % 8 + 3.5f) * step, (i / 8 + 3.5f) * step, step, Color.Lerp(color, Color.white, i / 8 * .055f));
            if (pulse > 0) for (int i = 0; i < 7; i++)
                {
                    float t = Mathf.Repeat(i * .31f - pulse, 1);
                    Dot(i * 5 - 3, t * 32, 1.7f, new Color(rarityColor.r, rarityColor.g, rarityColor.b, Mathf.Sin(t * Mathf.PI)));
                }
        }
    }
}
