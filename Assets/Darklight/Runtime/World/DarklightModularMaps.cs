using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Darklight
{
    internal static class DarklightModularMaps
    {
        const string ResourcesFolder = "Darklight/MapRemaster3/";
        const string PremiumFolder = "Darklight/MapRemasterPremium/";
        const string RootName = "MapaModular3";
        static readonly bool useLegacy = Array.IndexOf(Environment.GetCommandLineArgs(), "-darklightOriginalMaps") >= 0;
        static readonly bool useModularV3 = Array.IndexOf(Environment.GetCommandLineArgs(), "-darklightModularMapsV3") >= 0;

        internal static bool UseApproved => !useLegacy && !useModularV3;
        internal static bool TryBuild(Transform root, int chapter, DarklightMapDefinition map)
        {
            if (useLegacy || root == null || map.Art == null || chapter < 0 || chapter >= 10)
                return false;

            string resource = $"Region{chapter + 1:00}";
            var prefab = useModularV3 ? null : DarklightDeliveryAssets.Load<GameObject>(PremiumFolder + resource);
            if (prefab == null) prefab = Resources.Load<GameObject>(ResourcesFolder + resource);
            if (prefab == null) return false;

            var instance = UnityEngine.Object.Instantiate(prefab, root, false);
            instance.name = RootName;
            var collision = instance.transform.Find("Colisao original");
            if (collision == null)
            {
                instance.SetActive(false);
                UnityEngine.Object.Destroy(instance);
                return false;
            }

            foreach (var collider in collision.GetComponentsInChildren<Collider2D>())
                collider.sharedMaterial = DarklightNavigation.Frictionless;
            var navigation = root.GetComponent<DarklightNavigation>() ?? root.gameObject.AddComponent<DarklightNavigation>();
            navigation.Initialize(map);
            Physics2D.SyncTransforms();
            return true;
        }

        internal static bool IsActive(Transform root) =>
            root != null && (root.Find(RootName) != null || root.Find(DarklightApprovedMaps.Scenery) != null);

        internal static Light2D[] ReadLamps(Transform root)
        {
            var lights = root != null ? (root.Find(DarklightApprovedMaps.Scenery + "/LuzesModulares") ?? root.Find(RootName + "/LuzesModulares")) : null;
            return lights != null ? lights.GetComponentsInChildren<Light2D>(true) : Array.Empty<Light2D>();
        }
    }
}
