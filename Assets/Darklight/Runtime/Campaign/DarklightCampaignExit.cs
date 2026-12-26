using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Darklight
{
    public sealed partial class DarklightCampaign
    {
        const string CampaignPortalId = "exit";
        DarklightCampaignPortal campaignPortal;
        Vector2 campaignPortalPoint, campaignPortalFoot;
        public bool CampaignPortalVisible => campaignPortal != null && !Training && !ExploringNewRegion;
        public Vector2 CampaignPortalPoint => campaignPortalPoint;
        internal UnityEngine.Rendering.Universal.Light2D CampaignPortalLight => CampaignPortalVisible ? campaignPortal.Light : null;
        bool AwaitingLucius => chapterCleared && Progress.chapter == DarklightCampaignRoute.FinalChapter &&
            Progress.luciusFate == 0 && finalDuelOpponent == null;

        void ResetCampaignExit()
        {
            campaignPortal = null;
            finalDuelOpponent = null;
            var camera = lab.WorldCamera.GetComponent<DarklightLabCamera>();
            if (camera != null) camera.duelOpponent = null;
        }

        void MaterializeCampaignExit(bool restore = false)
        {
            if (Training || ExploringNewRegion || !chapterCleared || campaignPortal != null ||
                Progress.chapter == DarklightCampaignRoute.FinalChapter && Progress.luciusFate == 0)
                return;

            if (!TryLocateCampaignExit(out campaignPortalPoint, out campaignPortalFoot))
            {
                Debug.LogError($"DARKLIGHT: sem acesso transitável para a saída da fase {Progress.chapter + 1}.");
                Notice("O portal não encontrou espaço para se abrir.");
                return;
            }

            campaignPortal = DarklightCampaignPortal.Create(levelRoot, Progress.chapter, campaignPortalFoot, ReducedFlashes, restore);
            if (!restore)
                PlayCampaignExitCue(false);
            atlas?.RefreshCampaignExit();
        }

        bool TryLocateCampaignExit(out Vector2 access, out Vector2 foot)
        {
            var art = Map.Art;
            bool authored = art != null && art.portalArchFoot != Vector2.zero;
            var candidates = new List<Vector2>();
            var path = new List<Vector2>();
            var navigation = levelRoot.GetComponent<DarklightNavigation>();
            Vector2 center = authored ? Map.Portal : Map.Bounds.center;
            if (authored) candidates.Add(Map.Portal);
            var grid = Map.GridBounds;
            for (int y = grid.yMin; y < grid.yMax; y++)
            for (int x = grid.xMin; x < grid.xMax; x++)
            {
                var cell = new Vector2Int(x, y);
                if (Map.Walkable(cell)) candidates.Add((new Vector2(x, y) + Vector2.one*.5f)*Map.CellSize);
            }
            candidates.Sort((a,b) =>
            {
                int distance = (a-center).sqrMagnitude.CompareTo((b-center).sqrMagnitude);
                if (distance != 0) return distance;
                int vertical = a.y.CompareTo(b.y);
                return vertical != 0 ? vertical : a.x.CompareTo(b.x);
            });
            Physics2D.SyncTransforms();

            foreach (var point in candidates)
            {
                Vector2 arch = authored && point == Map.Portal ? art.World(art.portalArchFoot) : point + Vector2.up*.55f;
                if (Vector2.Distance(point, Map.Relic) < 1.3f || Vector2.Distance(point, Map.Ally) < 1.3f) continue;
                if (!IsFloorClear(point,1.05f) || !IsFloorClear(arch,1.18f) ||
                    !DarklightNavigation.Clear(point,arch) ||
                    navigation == null || !navigation.FindPath(Map.Spawn,point,path)) continue;
                access = point;
                foot = arch;
                return true;
            }

            // Legacy arenas can contain narrow routes. Use the safe original exit pad in that case.
            foreach (var point in new[] {Map.Portal, Map.Arenas[3], Map.Spawn})
            {
                if (!IsFloorClear(point,.48f) || navigation == null || !navigation.FindPath(Map.Spawn,point,path)) continue;
                access = foot = point;
                return true;
            }
            access = foot = default;
            return false;

            bool IsFloorClear(Vector2 point,float radius)
            {
                if (art != null && !art.Contains(point)) return false;
                foreach (var hit in Physics2D.OverlapCircleAll(point,radius))
                    if (!hit.isTrigger && hit.GetComponentInParent<DarklightCombatant>() == null) return false;
                return true;
            }
        }

        void PlayCampaignExitCue(bool entering)
        {
            if (AudioDirector == null) return;
            var pitch = Progress.chapter switch
            {
                1 or 3 => 1.12f,
                4 or 6 or 8 => .84f,
                9 => .76f,
                _ => .96f
            };
            AudioDirector.Play("dl-ambient-portal", DarklightAudioCategory.Ambient, entering ? .24f : .35f,
                campaignPortalFoot, pitch, .10f, true);
        }

        IEnumerator EnterCampaignExit()
        {
            screenTransitionBusy = true;
            var portal = campaignPortal;
            var actor = lab.Player.transform;
            var body = actor.GetComponent<Rigidbody2D>();
            var origin = body.position;
            var target = DarklightNavigation.Clear(origin,campaignPortalFoot) ? campaignPortalFoot : campaignPortalPoint;
            lab.SetPaused(true);
            lab.Player.Model.SuspendInput();
            portal.BeginEntry(ReducedFlashes);
            PlayCampaignExitCue(true);
            var began = Time.unscaledTime;
            float duration = DarklightCampaignPortal.EntryDuration;
            var direction = (target-origin).normalized;
            var previous = began;
            var previousStep = origin;
            try
            {
                while (true)
                {
                    if (portal == null) yield break;
                    var t = Mathf.Clamp01((Time.unscaledTime-began)/duration);
                    Vector2 step = Vector2.Lerp(origin,target,t);
                    body.position = step;
                    actor.position = new Vector3(step.x,step.y,actor.position.z);
                    float elapsed = Time.unscaledTime-previous;
                    if (direction != Vector2.zero && elapsed > 0)
                        lab.Player.PresentPortalStep(direction, (step-previousStep)/elapsed, elapsed);
                    previousStep = step;
                    previous = Time.unscaledTime;
                    if (t >= 1f) break;
                    yield return null;
                }
            }
            finally
            {
                if (lab != null && lab.Player != null) lab.Player.FinishPortalStep();
                screenTransitionBusy = false;
                menuDismissFrame = Time.frameCount;
                lab.SetPaused(panel!="");
            }
            if (Progress.chapter == DarklightCampaignRoute.FinalChapter) Open("Ending");
            else TravelToChapter(Progress.chapter + 1);
        }

        void GuideToFinalPortal()
        {
            MaterializeCampaignExit();
            Objective = Goal();
            if (CampaignPortalVisible) Notice("O PORTAL DO ECLIPSE SE ABRIU");
        }
    }
}
