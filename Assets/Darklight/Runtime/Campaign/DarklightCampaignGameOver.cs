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
            bodyText.text = "O SEU CAMINHO TERMINOU AQUI.";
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
            heading.font=font;
            DarklightHUD4Bank.SetLogicalFontSize(heading,24);
            heading.color = new Color(1f,.92f,.82f);
            heading.alignment = TextAnchor.MiddleCenter;
            heading.rectTransform.anchoredPosition = new Vector2(160,-101);
            DarklightHUD4Bank.SetLogicalSizeDelta(heading.rectTransform,new Vector2(320,38));
            bodyText.alignment=TextAnchor.MiddleCenter;bodyText.font=font;
            DarklightHUD4Bank.SetLogicalFontSize(bodyText,8);
            bodyText.rectTransform.anchoredPosition = new Vector2(140,-153);
            DarklightHUD4Bank.SetLogicalSizeDelta(bodyText.rectTransform,new Vector2(360,27));
            bodyText.lineSpacing = 1.25f;
            menuFooter.gameObject.SetActive(false);
            for(int i=0;i<buttons.Count;i++)
            {
                var button=buttons[i];
                PlaceGothic(button.rect,194,197+i*36,252,29);
                PlaceGothic(button.text.rectTransform,32,0,214,29);
                button.text.font=font;DarklightHUD4Bank.SetLogicalFontSize(button.text,9);button.text.alignment=TextAnchor.MiddleLeft;
                menuHalos[button.image]=DarklightCrimsonMenu.FocusEffect(button.rect);
                var arrow=TextAt(button.rect,"Indicador",11,0,15,29,9);
                arrow.text="›";arrow.alignment=TextAnchor.MiddleCenter;
            }
        }

        void StyleGameOverButton(int index)
        {
            var b = buttons[index];
            b.rect.gameObject.SetActive(true);
            b.rect.anchoredPosition = new Vector2(194,-(197+index*36));
            DarklightCrimsonMenu.Button(b.image,index==selection,b.enabled);
            if(menuHalos.TryGetValue(b.image,out var halo))
            {
                halo.enabled=index==selection;
                halo.color=new Color(1,1,1,ReducedFlashes?.38f:.83f);
            }
            b.text.color = new Color(.96f, .9f, .86f);
        }
    }
}
