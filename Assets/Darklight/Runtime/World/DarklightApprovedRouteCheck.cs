using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Rendering;

namespace Darklight
{
    // Explicit standalone QA. Uses the campaign's actual map, navigation and player capsule.
    public sealed class DarklightApprovedRouteCheck : MonoBehaviour
    {
        const string Switch = "--requiem-approved-route-check";
        static string output, originalSaves;
        static bool installed;
        readonly Report report = new Report();

        [Serializable] sealed class Route
        {
            public string anchor, direction, error;
            public bool pathFound, passed;
            public int waypoints, steps;
            public float maxWaypointErrorPixels, pathSearchMilliseconds;
            public Vector2 fromPixel, toPixel, stoppedPixel, blockedWaypointPixel;
        }
        [Serializable] sealed class Region
        {
            public int map, revision, anchors, anchorsValid, routesExpected, routesPassed, steps;
            public bool approved, capsulePresent;
            public string title;
            public Vector2 capsuleSize, capsuleOffset;
            public List<string> failures = new List<string>();
            public List<Route> routes = new List<Route>();
        }
        [Serializable] sealed class Report
        {
            public bool success, isolatedStorage, savesPreserved;
            public int mapsExpected = 10, mapsChecked, anchors, anchorsValid, routesExpected, routesPassed, steps;
            public string unity, exception;
            public string limitation = "Automated capsule traversal using SafeStep and the campaign's collision geometry.";
            public List<Region> regions = new List<Region>();
        }

        internal static void Install()
        {
            installed = false;
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, Switch);
            if (index < 0) return;
            // Mute before Campaign.Start, including launches refused for missing isolation.
            DarklightAutomation.Silent = true;
            AudioListener.volume = 0;
            Application.runInBackground = true;
            try
            {
                if (index + 1 >= args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
                    throw new ArgumentException(Switch + " requires an output directory.");
                output = Path.GetFullPath(args[index + 1]);
                string real = Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (output.Equals(real, StringComparison.OrdinalIgnoreCase) || output.StartsWith(real + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("QA output must be outside the user's save directory.");
                Directory.CreateDirectory(output);
                if (!DarklightProgress.HasIsolatedTestStorage)
                    throw new InvalidOperationException("Approved route QA requires HasIsolatedTestStorage; pass --darklight-isolated-session DIRECTORY.");
                originalSaves = Saves();
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            }
            catch (Exception error)
            {
                var refused = new Report { isolatedStorage = DarklightProgress.HasIsolatedTestStorage, exception = error.ToString() };
                try
                {
                    // Never put a refusal report into the real save directory.
                    if (output != null && Directory.Exists(output))
                    {
                        string real = Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                        if (!output.Equals(real, StringComparison.OrdinalIgnoreCase) && !output.StartsWith(real + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                            Write(refused);
                    }
                }
                catch (Exception writeError) { Debug.LogError(writeError.Message); }
                finally { Debug.LogError(error.Message); Application.Quit(2); }
            }
        }

        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (installed) return;
            installed = true;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            var runner = new GameObject("ApprovedRouteCheck");
            DontDestroyOnLoad(runner);
            runner.AddComponent<DarklightApprovedRouteCheck>();
        }

        // Hashes real JSON saves without copying them into the report or QA directory.
        static string Saves()
        {
            if (!Directory.Exists(Application.persistentDataPath)) return "";
            using (var hash = SHA256.Create())
                return string.Join("|", Directory.GetFiles(Application.persistentDataPath, "*.json*", SearchOption.AllDirectories)
                    .OrderBy(p => p, StringComparer.Ordinal).Select(p => p + ":" + Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(p)))));
        }

        IEnumerator Start()
        {
            report.unity = Application.unityVersion;
            report.isolatedStorage = DarklightProgress.HasIsolatedTestStorage;
            // Drive the iterator explicitly so unexpected exceptions also produce a receipt and exit 2.
            var run = Run();
            while (true)
            {
                bool next;
                try { next = run.MoveNext(); }
                catch (Exception error) { report.exception = error.ToString(); break; }
                if (!next) break;
                yield return run.Current;
            }
            try
            {
                DarklightCombatLab.Instance?.SetPaused(true);
                report.savesPreserved = originalSaves == Saves();
                report.success = report.isolatedStorage && report.savesPreserved && report.exception == null &&
                    report.mapsChecked == report.mapsExpected && report.regions.All(r => r.approved && r.capsulePresent &&
                        r.failures.Count == 0 && r.anchorsValid == r.anchors && r.routesPassed == r.routesExpected && r.steps > 0);
                Write(report);
            }
            catch (Exception error) { report.success = false; Debug.LogError(error.ToString()); }
            Application.Quit(report.success ? 0 : 2);
        }

        IEnumerator Run()
        {
            if (!report.isolatedStorage) throw new InvalidOperationException("Isolated test storage was lost.");
            float deadline = Time.realtimeSinceStartup + 60;
            yield return null;
            while (!SplashScreen.isFinished || DarklightCampaign.Instance == null || DarklightCombatLab.Instance == null)
            {
                if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Campaign startup exceeded 60 seconds.");
                yield return null;
            }
            var game = DarklightCampaign.Instance;
            var lab = DarklightCombatLab.Instance;
            for (int chapter = 0; chapter < report.mapsExpected; chapter++)
            {
                game.PreviewChapter(chapter);
                lab.SetPaused(true);
                yield return null;
                yield return null;
                Physics2D.SyncTransforms();
                var map = game.Map;
                var region = new Region { map = chapter + 1, approved = map.Approved, revision = map.LayoutRevision, title = map.Art?.title };
                report.regions.Add(region);
                report.mapsChecked++;
                if (chapter == 9 && Array.IndexOf(Environment.GetCommandLineArgs(), "--requiem-route-grid") >= 0)
                {
                    WriteNavigationGrid(map, 1);
                    WriteNavigationGrid(map, 2);
                }
                if (!region.approved) region.failures.Add("Campaign did not load the approved map.");
                var body = lab.Player.GetComponent<Rigidbody2D>();
                var capsule = lab.Player.GetComponent<CapsuleCollider2D>();
                region.capsulePresent = body != null && body.simulated && capsule != null && capsule.enabled &&
                    !capsule.isTrigger && body.GetComponent<Collider2D>() == capsule;
                if (!region.capsulePresent) { region.failures.Add("SafeStep requires the enabled real player capsule and simulated body."); continue; }
                region.capsuleSize = capsule.size;
                region.capsuleOffset = capsule.offset;
                var anchors = new List<KeyValuePair<string, Vector2>>();
                for (int i = 0; i < map.Arenas.Length; i++) anchors.Add(new KeyValuePair<string, Vector2>("arena-" + i, map.Arenas[i]));
                anchors.Add(new KeyValuePair<string, Vector2>("ally", map.Ally));
                anchors.Add(new KeyValuePair<string, Vector2>("relic", map.Relic));
                anchors.Add(new KeyValuePair<string, Vector2>("portal", map.Portal));
                for (int i = 0; i < map.Checkpoints.Length; i++) anchors.Add(new KeyValuePair<string, Vector2>("checkpoint-" + i, map.Checkpoints[i]));
                if (chapter == 0 && map.Approved)
                    anchors.Add(new KeyValuePair<string, Vector2>("escadaria-sul", map.Art.World(new Vector2(768, 975))));
                region.anchors = anchors.Count;
                region.routesExpected = anchors.Count * 2;
                if (map.Arenas.Length == 0 || map.Checkpoints.Length == 0) region.failures.Add("Missing arenas or checkpoints.");
                Vector2 spawn = map.SafeSpawn(map.Spawn);
                if (Vector2.Distance(map.Spawn, spawn) >= .8f) region.failures.Add("Spawn displaced by at least 0.8 world units.");
                foreach (var anchor in anchors)
                {
                    try
                    {
                        Vector2 end = map.SafeSpawn(anchor.Value);
                        if (Vector2.Distance(anchor.Value, end) < .8f && map.Art.Contains(end)) region.anchorsValid++;
                        else region.failures.Add(anchor.Key + " is outside walkmesh or displaced by at least 0.8 world units.");
                        for (int direction = 0; direction < 2; direction++)
                        {
                            var route = Traverse(lab, map, body, anchor.Key, direction, direction == 0 ? spawn : end, direction == 0 ? end : spawn);
                            region.routes.Add(route);
                            region.steps += route.steps;
                            if (route.passed) region.routesPassed++;
                        }
                    }
                    catch (Exception error) { region.failures.Add(anchor.Key + ": " + error.Message); }
                    // Keep long route checks responsive while actors remain paused.
                    yield return null;
                }
                report.anchors += region.anchors;
                report.anchorsValid += region.anchorsValid;
                report.routesExpected += region.routesExpected;
                report.routesPassed += region.routesPassed;
                report.steps += region.steps;
                Write(report);
            }
        }

        static Route Traverse(DarklightCombatLab lab, DarklightMapDefinition map, Rigidbody2D body, string anchor, int direction, Vector2 from, Vector2 to)
        {
            var route = new Route { anchor = anchor, direction = direction == 0 ? "outbound" : "return", fromPixel = map.Art.Pixel(from), toPixel = map.Art.Pixel(to) };
            var path = new List<Vector2>();
            var timer = System.Diagnostics.Stopwatch.StartNew();
            route.pathFound = DarklightNavigation.Instance != null && DarklightNavigation.Instance.FindPath(from, to, path);
            route.pathSearchMilliseconds = (float)timer.Elapsed.TotalMilliseconds;
            if (!route.pathFound) { route.error = "No navigation path."; return route; }
            route.waypoints = path.Count;
            // The capsule preserves skin clearance at a wall. Measure arrival within one source pixel.
            float arrival = 1f / map.Art.pixelsPerUnit;
            lab.Player.ResetModel();
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0;
            body.position = from;
            lab.Player.transform.position = from;
            Physics2D.SyncTransforms();
            foreach (Vector2 waypoint in path)
            {
                for (int step = 0; step < 250 && Vector2.Distance(body.position, waypoint) > .01f; step++)
                {
                    Vector2 previous = body.position;
                    DarklightNavigation.SafeStep(body, Vector2.ClampMagnitude(waypoint - body.position, .12f), .3f);
                    Physics2D.SyncTransforms();
                    route.steps++;
                    if ((body.position - previous).sqrMagnitude < .00000001f) break;
                }
                float error = Vector2.Distance(body.position, waypoint);
                route.maxWaypointErrorPixels = Mathf.Max(route.maxWaypointErrorPixels, error * map.Art.pixelsPerUnit);
                if (error >= arrival)
                {
                    route.error = "Capsule blocked before waypoint after at most 250 SafeStep calls.";
                    route.stoppedPixel = map.Art.Pixel(body.position);
                    route.blockedWaypointPixel = map.Art.Pixel(waypoint);
                    return route;
                }
            }
            route.stoppedPixel = map.Art.Pixel(body.position);
            route.passed = Vector2.Distance(body.position, to) < arrival;
            if (!route.passed) route.error = "Capsule did not reach the destination.";
            return route;
        }

        static void WriteNavigationGrid(DarklightMapDefinition map, int division)
        {
            using var file = new StreamWriter(Path.Combine(output, $"mapa-10-grade-fisica-{division}.csv"));
            file.WriteLine("gridX,gridY,clearCenter,up,right,down,left");
            var grid = map.GridBounds;
            var directions = new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            Vector2 Center(Vector2Int c) => (new Vector2(c.x, c.y) + Vector2.one * .5f) * (map.CellSize / division);
            for (int y = grid.yMin * division; y < grid.yMax * division; y++)
            for (int x = grid.xMin * division; x < grid.xMax * division; x++)
            {
                var cell = new Vector2Int(x, y);
                Vector2 center = Center(cell);
                if (!map.Art.Contains(center)) continue;
                var clear = directions.Select(dir => map.Art.Contains(Center(cell + dir)) &&
                    DarklightNavigation.Clear(center, Center(cell + dir)) ? 1 : 0);
                file.WriteLine($"{x},{y},{(DarklightNavigation.Clear(center, center) ? 1 : 0)},{string.Join(",", clear)}");
            }
        }

        static void Write(Report result) => File.WriteAllText(Path.Combine(output, "resultado-rotas-approved-windows.json"), JsonUtility.ToJson(result, true));
    }
}
