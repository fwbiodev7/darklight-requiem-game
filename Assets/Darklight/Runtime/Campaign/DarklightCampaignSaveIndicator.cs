using UnityEngine;
using UnityEngine.UI;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        RectTransform saveIndicator;
        Image saveIcon;
        Text saveLabel;
        float saveStarted;
        bool saveWriting, saveSucceeded;

        void BeginSaveIndicator()
        {
            if (uiRoot == null) return;
            if (saveIndicator == null)
            {
                saveIndicator = RectAt(uiRoot,"SeloDeGravacao",500,302,132,25);
                var shade = ImageAt(saveIndicator,"Fundo",0,0,132,25,null);
                shade.color = new Color(.045f,.035f,.075f,.94f);
                saveIcon = ImageAt(saveIndicator,"Selo",3,1,23,23,DarklightPixelFXBank.SaveGlyph(0));
                saveLabel = TextAt(saveIndicator,"Resultado",29,0,101,25,7);
                saveLabel.alignment = TextAnchor.MiddleLeft;
            }
            saveIndicator.SetAsLastSibling();
            saveStarted = Time.unscaledTime;
            saveWriting = true;
            saveLabel.text = "SALVANDO";
            saveIndicator.gameObject.SetActive(true);
            TickSaveIndicator();
        }

        void FinishSaveIndicator(bool success)
        {
            if (saveIndicator == null) return;
            // Synchronous persistence has already returned. Never delay a write for animation.
            saveWriting = false;
            saveSucceeded = success;
            saveStarted = Time.unscaledTime;
            saveLabel.text = success ? "JOGO SALVO" : "FALHA AO SALVAR";
            TickSaveIndicator();
        }

        void TickSaveIndicator()
        {
            if (saveIndicator == null || !saveIndicator.gameObject.activeSelf) return;
            float age = Time.unscaledTime - saveStarted;
            if (!saveWriting && age > (saveSucceeded ? 1.25f : 2.8f))
            {
                saveIndicator.gameObject.SetActive(false);
                return;
            }
            int tick = ReducedFlashes ? 0 : (int)(age * 14);
            int frame = saveWriting ? tick % 5 : saveSucceeded ? 5 + Mathf.Min(4,tick) : 10 + tick % 2;
            saveIcon.sprite = DarklightPixelFXBank.SaveGlyph(frame);
            saveIcon.enabled = saveIcon.sprite != null;
        }
    }
}
