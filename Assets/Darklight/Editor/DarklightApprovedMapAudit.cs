using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Darklight.Editor
{
    public static class DarklightApprovedMapAudit
    {
        const string Root = "Assets/Darklight/Resources/Darklight/ApprovedMaps";

        [Serializable]
        sealed class Region
        {
            public int width;
            public int height;
            public float pixelsPerUnit;
            public string title;
            public Foreground[] foreground;
            public FloorDetail[] floorDetails;
            public Light[] lights;
        }

        [Serializable] sealed class Foreground { public string asset; }
        [Serializable] sealed class Light { public string name; }

        [Serializable]
        sealed class FloorDetail
        {
            public string asset;
            public float x;
            public float y;
            public float width;
            public float height;
            public bool baseLayer;
        }

        [MenuItem("Darklight/QA/Auditar texturas dos dez mapas")]
        public static void Run()
        {
            var errors = new List<string>();
            for (int number = 1; number <= 10; number++)
                AuditRegion(number, errors);

            if (errors.Count > 0)
                throw new InvalidOperationException("Auditoria dos mapas aprovados:\n" + string.Join("\n", errors));

            Debug.Log("DARKLIGHT MAP AUDIT: 10 mapas sem redução de textura ou filtro incorreto.");
        }

        static void AuditRegion(int number, List<string> errors)
        {
            string folder = $"{Root}/{number:00}";
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>($"{folder}/MapData.json");
            var region = data == null ? null : JsonUtility.FromJson<Region>(data.text);
            if (region == null || region.width <= 0 || region.height <= 0 || region.pixelsPerUnit <= 0)
            {
                errors.Add($"{folder}: planta ausente ou inválida.");
                return;
            }

            var map = AuditSprite($"{folder}/Map.png", errors);
            if (map != null && (map.rect.width != region.width || map.rect.height != region.height ||
                !Mathf.Approximately(map.pixelsPerUnit, region.pixelsPerUnit)))
                errors.Add($"{folder}: dimensões ou PPU divergentes da planta.");

            var foreground = region.foreground ?? Array.Empty<Foreground>();
            foreach (var item in foreground)
                AuditSprite($"{folder}/Foregrounds/{item.asset}.png", errors);

            var details = region.floorDetails ?? Array.Empty<FloorDetail>();
            var ground = new List<Rect>();
            float coveredArea = 0;
            foreach (var item in details)
            {
                if (item.width <= 0 || item.height <= 0 || item.x < 0 || item.y < 0 ||
                    item.x + item.width > region.width || item.y + item.height > region.height)
                    errors.Add($"{folder}: detalhe de piso fora da planta: {item.asset}.");

                var sprite = AuditSprite($"{folder}/GroundDetail/{item.asset}.png", errors);
                if (sprite != null && !Mathf.Approximately(sprite.rect.width * item.height, sprite.rect.height * item.width))
                    errors.Add($"{folder}: resolução do detalhe distorce sua proporção: {item.asset}.");
                if (!item.baseLayer) continue;
                var area = new Rect(item.x, item.y, item.width, item.height);
                if (ground.Exists(piece => piece.Overlaps(area)))
                    errors.Add($"{folder}: peças da planta HD se sobrepõem em {item.asset}.");
                ground.Add(area);
                coveredArea += item.width * item.height;
            }
            if (ground.Count > 0 && !Mathf.Approximately(coveredArea, region.width * region.height))
                errors.Add($"{folder}: mosaico HD tem {coveredArea} pixels de cobertura de {region.width * region.height}.");

            Debug.Log($"DARKLIGHT MAP {number:00}: {region.title} | {region.width}x{region.height} " +
                $"@ {region.pixelsPerUnit} PPU | {foreground.Length} elevados | " +
                $"{details.Length} detalhes de piso | {region.lights?.Length ?? 0} luzes.");
        }

        static Sprite AuditSprite(string path, List<string> errors)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (importer == null || sprite == null)
            {
                errors.Add($"Sprite ausente: {path}");
                return null;
            }

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            var platform = importer.GetPlatformTextureSettings("Standalone");
            var settings = platform.overridden ? platform : importer.GetDefaultPlatformTextureSettings();
            if (sprite.texture.width != width || sprite.texture.height != height ||
                settings.maxTextureSize < Math.Max(width, height))
                errors.Add($"{path}: fonte {width}x{height}; importada {sprite.texture.width}x{sprite.texture.height}; " +
                    $"limite Windows {settings.maxTextureSize}.");

            if (importer.filterMode != FilterMode.Point || importer.mipmapEnabled ||
                settings.textureCompression != TextureImporterCompression.Uncompressed)
                errors.Add($"{path}: esperado Point, sem mipmaps, sem compressão.");

            return sprite;
        }
    }
}
