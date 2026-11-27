using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        bool deathMenuPending;
        public bool PresentationThreat => encounterStarted && !chapterCleared;
        float deathMenuReadyAt;

        void BeginGameOver()
        {
            if (deathMenuPending) return;
            // Health can reach zero through hazards or direct health events as
            // well as strikes. Set the presentation state before pausing combat.
            if(lab.Player.Model.State!=CombatState.Dead)lab.Player.Model.Hurt(true);
            StopPower();
            // Never replace the last valid save with the defeat state.
            deathMenuPending = true;
            deathMenuReadyAt = Time.unscaledTime + DarklightDeathReversion.Duration;
            lab.SetPaused(true);
            AudioDirector?.StopCombat();
            music.Pause();
            ambient.Pause();
        }

        bool TickGameOver()
        {
            if (!deathMenuPending) return false;
            if (Time.unscaledTime >= deathMenuReadyAt)
            {
                deathMenuPending = false;
                Open("Death");
            }
            return true;
        }

        public void ResumeLastReturnPoint()
        {
            if(screenTransitionBusy)return;
            StartCoroutine(ReturnThroughSeal());
        }

        void BuildGameOver()
        {
            heading.text = "GAME OVER";
            bodyText.text = "O VÉU TE ALCANÇOU\n\nÚLTIMO PONTO SALVO\n" + DarklightStory.Places[Progress.chapter] +
                " · SELO " + Mathf.Clamp(Progress.checkpoint + 1, 1, 4);
            Button("RETOMAR ÚLTIMO PONTO", ResumeLastReturnPoint);
            Button("CARREGAR SALVAMENTO", () => Open("LoadGames"));
            Button("MENU PRINCIPAL", () => Open("Main"));
        }

        void LayoutGameOver()
        {
            SetHUDVisible(false);
            EnsureGameOverArtwork();gameOverArtwork.gameObject.SetActive(true);gameOverOpenedAt=Time.unscaledTime;
            menuBackdrop.color = Color.clear;
            menuRoot.Find("Moldura").gameObject.SetActive(false);
            menuRoot.anchoredPosition=Vector2.zero;menuRoot.sizeDelta=new Vector2(640,360);
            heading.fontSize = 20;
            heading.color = new Color(1f,.92f,.82f);
            heading.alignment = TextAnchor.MiddleCenter;
            heading.rectTransform.anchoredPosition = new Vector2(170, -84);
            heading.rectTransform.sizeDelta = new Vector2(300, 38);
            bodyText.alignment = TextAnchor.UpperCenter;
            bodyText.fontSize = 5;
            bodyText.rectTransform.anchoredPosition = new Vector2(170, -140);
            bodyText.rectTransform.sizeDelta = new Vector2(300, 45);
            bodyText.lineSpacing = 1.25f;
            menuFooter.text = "SETAS / LS: ESCOLHER   ENTER / A: CONFIRMAR";
            menuFooter.fontSize=4;menuFooter.rectTransform.anchoredPosition=new Vector2(176,-328);
            menuFooter.rectTransform.sizeDelta=new Vector2(284,12);
            for (int i = 0; i < buttons.Count; i++)
            {
                var button = buttons[i];
                button.rect.anchoredPosition = new Vector2(195, -(188 + i * 35));
                button.rect.sizeDelta = new Vector2(250, 28);
                button.text.rectTransform.anchoredPosition = new Vector2(8, 0);
                button.text.rectTransform.sizeDelta = new Vector2(234, 28);
                button.text.fontSize = 7;
                button.text.alignment = TextAnchor.MiddleCenter;
            }
        }

        void StyleGameOverButton(int index)
        {
            var b = buttons[index];
            b.rect.gameObject.SetActive(true);
            b.rect.anchoredPosition = new Vector2(195, -(188 + index * 35));
            DarklightCrimsonMenu.Button(b.image,index==selection,b.enabled);
            b.text.color = new Color(.96f, .9f, .86f);
        }
    }
}
