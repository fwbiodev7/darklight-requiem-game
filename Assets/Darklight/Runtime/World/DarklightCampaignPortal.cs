using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Darklight
{
    public sealed class DarklightCampaignPortal : MonoBehaviour
    {
        const string Folder = "Darklight/CampaignPortals/";
        const float RevealDuration = 1.4f;
        public const float EntryDuration = .75f;
        public bool IsReady => reveal >= 1f && !entering;
        internal Light2D Light => thresholdLight;

        [Serializable]
        sealed class Catalog { public PortalTheme[] themes; }

        [Serializable]
        sealed class PortalTheme
        {
            public string id, energy, highlight;
            public SourceRect frame, doorway;
            public int footY, pixelsPerUnit, runes, arms;
            public float flow, lightIntensity;
        }

        [Serializable]
        struct SourceRect
        {
            public int x, y, width, height;

            // Art direction measures the PNG from its top-left corner.
            public Rect ToUnity(int imageHeight) => new Rect(x, imageHeight - y - height, width, height);
            public Vector4 ToUV(Texture2D sheet) => new Vector4(
                (float)x / sheet.width, (float)(sheet.height - y - height) / sheet.height,
                (float)width / sheet.width, (float)height / sheet.height);
        }

        static readonly int PhaseId = Shader.PropertyToID("_Phase");
        static Catalog catalog;
        PortalTheme theme;
        SpriteRenderer architecture;
        Light2D thresholdLight;
        readonly Material[] effectMaterials = new Material[4];
        Vector3 architectureScale;
        Sprite frame;
        readonly SpriteRenderer[] entryPixels = new SpriteRenderer[3];
        static readonly string[] EntryPixelKeys =
            { "portal065-threshold", "portal065-footsteps", "portal065-convergence" };
        Color entryTint = Color.white;
        float reveal, entry, clock;
        bool entering, reducedOnCreate;

        public static DarklightCampaignPortal Create(Transform parent, int chapter, Vector3 position,
            bool reducedFlashes, bool restore = false)
        {
            var root = new GameObject("Portal");
            root.transform.SetParent(parent, false);
            root.transform.position = position;
            root.AddComponent<SortingGroup>().sortingOrder = DarklightSorting.OrderForY(position.y) - 1;

            var portal = root.AddComponent<DarklightCampaignPortal>();
            portal.reducedOnCreate = reducedFlashes;
            portal.reveal = restore ? 1f : 0f;
            portal.Build(chapter);
            portal.BuildEntryPixels();
            portal.architectureScale = portal.architecture.transform.localScale;
            portal.Present();
            return portal;
        }

        void Build(int chapter)
        {
            if (catalog == null)
            {
                var json = DarklightDeliveryAssets.Load<TextAsset>(Folder + "PortalThemes");
                if (json != null) catalog = JsonUtility.FromJson<Catalog>(json.text);
            }
            var sheet = DarklightDeliveryAssets.Load<Texture2D>(Folder + "PortalFrames");
            architecture = CreateLayer("Arquitetura", 0);
            var stone = Resources.Load<Material>("Darklight/Rendering/SpriteLit");
            if (stone != null) architecture.sharedMaterial = stone;
            if (sheet == null || catalog?.themes == null || chapter < 0 || chapter >= catalog.themes.Length)
            {
                var extras = DarklightCampaign.Instance?.extras;
                if (extras != null && extras.Length > 3 && extras[3] != null)
                {
                    architecture.sprite = extras[3];
                    float scale = 4.2f * DarklightWorldScale.Environment / extras[3].bounds.size.y;
                    architecture.transform.localScale = Vector3.one * scale;
                }
                Debug.LogWarning("Portal sem identidade de região disponível.", this);
                return;
            }

            theme = catalog.themes[chapter];
            int ppu = theme.pixelsPerUnit;
            Rect cell = theme.frame.ToUnity(sheet.height);
            var pivot = new Vector2(.5f, (sheet.height - theme.footY - cell.y) / cell.height);
            frame = Sprite.Create(sheet, cell, pivot, ppu, 0, SpriteMeshType.FullRect);
            frame.name = theme.id;
            architecture.sprite = frame;
            var textureBinding = new MaterialPropertyBlock();
            textureBinding.SetTexture("_MainTex", sheet);
            architecture.SetPropertyBlock(textureBinding);

            ColorUtility.TryParseHtmlString(theme.energy, out Color tint);
            ColorUtility.TryParseHtmlString(theme.highlight, out Color highlight);
            var shader = DarklightDeliveryAssets.Load<Shader>(Folder + "PortalEnergy");
            if (shader != null)
            {
                var layers = new[] {"Sombra de contato", "Vórtice dimensional", "Runas e emissivos", "Partículas do limiar"};
                for (int layer=0;layer<layers.Length;layer++)
                {
                    int order = layer == 0 ? -1 : layer;
                    var renderer = CreateLayer(layers[layer], order);
                    renderer.sprite = frame;
                    var material = new Material(shader) { name = layers[layer] + " · " + theme.id };
                    material.SetTexture("_MainTex", sheet);
                    material.SetVector("_FrameUV", theme.frame.ToUV(sheet));
                    material.SetVector("_DoorUV", theme.doorway.ToUV(sheet));
                    material.SetVector("_Glyphs", new Vector4(theme.runes, theme.arms, chapter + 1, pivot.y));
                    material.SetColor("_Energy", tint);
                    material.SetColor("_Highlight", highlight);
                    material.SetFloat("_Layer",layer);
                    effectMaterials[layer]=material;
                    renderer.sharedMaterial = material;
                    renderer.SetPropertyBlock(textureBinding);
                }
            }

            var lamp = new GameObject("Luz do limiar");
            lamp.transform.SetParent(transform, false);
            Rect door = theme.doorway.ToUnity(sheet.height);
            lamp.transform.localPosition = new Vector3((door.center.x - cell.center.x) / ppu,
                (door.y + door.height * .28f - (sheet.height - theme.footY)) / ppu, 0f);
            thresholdLight = lamp.AddComponent<Light2D>();
            thresholdLight.lightType = Light2D.LightType.Point;
            thresholdLight.targetSortingLayers = new[] { SortingLayer.NameToID("Default") };
            thresholdLight.blendStyleIndex = 1;
            thresholdLight.shadowsEnabled = true;
            thresholdLight.color = tint;
            thresholdLight.pointLightInnerRadius = .15f;
            thresholdLight.pointLightOuterRadius = door.width / ppu * 1.7f;
            thresholdLight.falloffIntensity = .67f;
            thresholdLight.shadowIntensity = .43f;
        }

        void BuildEntryPixels()
        {
            if (theme != null) ColorUtility.TryParseHtmlString(theme.energy, out entryTint);
            for (int i = 0; i < entryPixels.Length; i++)
            {
                var renderer = entryPixels[i] = CreateLayer("Limiar pixel " + i, 4 + i);
                // The portal sorting group stays behind the actor. Clear sprite
                // centres leave the original silhouette unobscured throughout entry.
                renderer.transform.localPosition = Vector3.up * (i == 2 ? 1.05f : -.1f);
                renderer.transform.localScale = Vector3.one * (i == 2 ? 2.5f : 2.3f);
                renderer.enabled = false;
            }
        }

        void PresentEntryPixels(float detail, bool reduced)
        {
            float envelope = entering ? Mathf.Sin(Mathf.PI * entry) : 0;
            int index = reduced ? 5 : Mathf.Min(11, Mathf.FloorToInt(entry * 12));
            for (int i = 0; i < entryPixels.Length; i++)
            {
                var renderer = entryPixels[i];
                if (renderer == null) continue;
                renderer.enabled = envelope * detail > .001f;
                if (!renderer.enabled) continue;
                renderer.sprite = DarklightPixelFXBank.Frame065(EntryPixelKeys[i], index);
                renderer.color = new Color(entryTint.r, entryTint.g, entryTint.b,
                    envelope * detail * (i == 2 ? .38f : .62f));
            }
        }

        SpriteRenderer CreateLayer(string label, int order)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = order;
            return renderer;
        }

        public void BeginEntry(bool reducedFlashes)
        {
            if (!IsReady) return;
            reducedOnCreate = reducedFlashes;
            entering = true;
            entry = 0f;
            Present();
        }

        void Update()
        {
            float delta = entering ? Time.unscaledDeltaTime :
                DarklightCombatLab.Instance?.Paused == true ? 0f : Time.deltaTime;
            if (entering) entry = Mathf.Clamp01(entry + delta / EntryDuration);
            else reveal = Mathf.Clamp01(reveal + delta / RevealDuration);
            if (theme != null) clock += delta * theme.flow;
            Present();
        }

        void Present()
        {
            bool reduced = DarklightCampaign.Instance != null
                ? DarklightCampaign.Instance.ReducedFlashes : reducedOnCreate;
            var atmosphere = DarklightAtmosphereController.Current;
            float ambient = (atmosphere == null || atmosphere.EffectsEnabled)
                && DarklightRemaster.QualityLevel > 0 ? (atmosphere == null ? 1f : atmosphere.Intensity) : 0f;
            float visible = Mathf.SmoothStep(0f, 1f, reveal);
            architecture.color = new Color(1f, 1f, 1f, visible);
            float detail = ambient * (reduced ? .32f : 1f);
            PresentEntryPixels(detail, reduced);
            float scale = Mathf.Lerp(.87f, 1f, visible);
            architecture.transform.localScale = new Vector3(architectureScale.x,architectureScale.y*scale,architectureScale.z);
            foreach(var material in effectMaterials)
                if(material!=null) material.SetVector(PhaseId,new Vector4(ambient>0f?clock:0f,visible,entry,detail));
            if (thresholdLight == null) return;
            thresholdLight.enabled = detail > .001f && visible > .01f;
            float breath = reduced ? 1f : 1f + .055f * Mathf.Sin(clock * 1.7f);
            thresholdLight.intensity = visible * detail * theme.lightIntensity * breath * (1f + entry * .22f);
        }

        void OnDestroy()
        {
            foreach (var material in effectMaterials) if (material!=null) Destroy(material);
            if (frame != null) Destroy(frame);
        }
    }
}
