using UnityEngine;
using UnityEngine.UI;

namespace Darklight
{
    public static class DarklightCrimsonMenu
    {
        const string Root = "Darklight/Menu/Crimson/";
        static Sprite panel, button, focusedButton;

        public static Sprite Artwork(string name) => DarklightDeliveryAssets.Load<Sprite>(Root + name);

        public static void Frame(Image image, bool fill = true)
        {
            if (panel == null) panel = Artwork("Panel");
            image.material = null;
            image.sprite = panel;
            image.type = Image.Type.Sliced;
            image.fillCenter = fill;
            image.pixelsPerUnitMultiplier = 1.8f;
            image.raycastTarget = false;
            image.color = Color.white;
        }

        public static void Button(Image image, bool focused, bool enabled)
        {
            if (button == null) button = Artwork("Button");
            if (focusedButton == null) focusedButton = Artwork("ButtonFocus");
            image.material = null;
            image.type = Image.Type.Sliced;
            image.sprite = focused ? focusedButton : button;
            image.pixelsPerUnitMultiplier = 1.8f;
            image.color = enabled ? Color.white : new Color(.5f, .46f, .5f);
        }
    }
}
