using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Darklight.Tests.EndToEnd
{
    // Standalone adapter only: the shared core owns every gameplay input and assertion.
    public sealed class DarklightCampaignEndToEndWindows : MonoBehaviour
    {
        const string Switch = "--requiem-campaign-e2e";
        const string TimeoutSwitch = "--requiem-e2e-timeout-seconds";
        [Serializable] public sealed class Receipt
        {
            public bool success, completed, isolatedStorage, savesPreserved;
            public string status, exception, unity, startedUtc, completedUtc, driverContract;
            public double elapsedSeconds;
            public int events, lastChapter, lastCheckpoint, runtimeErrors;
            public string lastStep, interruption;
        }
        static bool installed;
        readonly Receipt receipt = new Receipt();
        readonly Stack<IEnumerator> iterators = new Stack<IEnumerator>();
        string output, eventsPath, initialSaves;
        DateTime started;
        float timeoutSeconds;
        bool finished;
        bool completedEvent;

#if !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            installed = false;
            string[] args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, Switch);
            if (flag < 0) return;
            DarklightAutomation.Silent = true;
            AudioListener.volume = 0;
            AudioListener.pause = true;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            try
            {
                if (flag + 1 >= args.Length || args[flag + 1].StartsWith("-", StringComparison.Ordinal))
                    throw new ArgumentException(Switch + " requires an output directory.");
                string target = Path.GetFullPath(args[flag + 1]);
                RequireOutsideRealSaves(target);
                // SubsystemRegistration configures the existing production storage adapter first.
                if (!DarklightProgress.HasIsolatedTestStorage)
                    throw new InvalidOperationException("Campaign E2E requires --darklight-isolated-session DIRECTORY.");
                int isolation = Array.IndexOf(args, "--darklight-isolated-session");
                if (isolation < 0 || isolation + 1 >= args.Length)
                    throw new InvalidOperationException("Campaign E2E refuses implicit/manual storage; pass --darklight-isolated-session.");
                RequireOutsideRealSaves(Path.GetFullPath(args[isolation + 1]));
                float timeout = 7200f;
                int timeoutFlag = Array.IndexOf(args, TimeoutSwitch);
                if (timeoutFlag >= 0 && (timeoutFlag + 1 >= args.Length ||
                    !float.TryParse(args[timeoutFlag + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out timeout) ||
                    float.IsNaN(timeout) || float.IsInfinity(timeout) || timeout < 60 || timeout > 43200))
                    throw new ArgumentException("E2E timeout must be between 60 and 43200 seconds.");
                if (File.Exists(Path.Combine(target, "receipt.json")) || File.Exists(Path.Combine(target, "events.jsonl")))
                    throw new IOException("Select a new E2E output directory; previous evidence must be preserved.");
                Directory.CreateDirectory(target);
                if (installed) return;
                installed = true;
                var host = new GameObject("StandaloneCampaignEndToEnd");
                DontDestroyOnLoad(host);
                var adapter = host.AddComponent<DarklightCampaignEndToEndWindows>();
                adapter.Configure(target, timeout);
            }
            catch (Exception error)
            {
                // Invalid isolation never writes into an unverified output/save directory.
                Debug.LogError("Campaign E2E refused: " + error.Message);
                Application.Quit(2);
            }
        }
#endif
        static void RequireOutsideRealSaves(string candidate)
        {
            string path = candidate.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string real = Path.GetFullPath(Application.persistentDataPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (path.Equals(real, StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith(real + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("E2E output and profile must be outside the real save directory.");
        }
        void Configure(string directory, float timeout)
        {
            output = directory;
            eventsPath = Path.Combine(output, "events.jsonl");
            timeoutSeconds = timeout;
            started = DateTime.UtcNow;
            initialSaves = RealSaves();
            receipt.status = "running";
            receipt.startedUtc = started.ToString("O");
            receipt.unity = Application.unityVersion;
            receipt.isolatedStorage = DarklightProgress.HasIsolatedTestStorage;
            receipt.driverContract = "Shared core: virtual input only; no teleport, direct damage, state injection or skips.";
            Application.logMessageReceived += OnLog;
            WriteReceipt();
        }
        IEnumerator Start()
        {
            if (output == null) yield break;
            // Let normal scene startup initialize Campaign and the actual input actions.
            yield return null;
            yield return null;
            var options = new DarklightEndToEndOptions
            {
                StopAfterChapter = 10,
                TotalTimeoutSeconds = timeoutSeconds,
                EvidenceDirectory = output,
                CaptureScreenshots = true
            };
            try { iterators.Push(DarklightCampaignEndToEnd.Run(options, OnEvent)); }
            catch (Exception error) { Finish(error); yield break; }
            // Flatten nested enumerators so their exceptions cannot escape as a silent Unity coroutine failure.
            while (!finished && iterators.Count > 0)
            {
                object current = null;
                Exception failure = null;
                bool next = false;
                try
                {
                    next = iterators.Peek().MoveNext();
                    if (next) current = iterators.Peek().Current;
                }
                catch (Exception error) { failure = error; }
                if (failure != null) { Finish(failure); yield break; }
                if (!next)
                {
                    Exception disposal = null;
                    try { DisposeTop(); }
                    catch (Exception error) { disposal = error; }
                    if (disposal != null) { Finish(disposal); yield break; }
                    continue;
                }
                if (current is IEnumerator nested) { iterators.Push(nested); continue; }
                yield return current;
            }
            if (!finished)
                Finish(completedEvent ? null : new InvalidOperationException("E2E core ended without its completed event."));
        }
        void Update()
        {
            if (!finished && output != null && (DateTime.UtcNow - started).TotalSeconds > timeoutSeconds)
                Finish(new TimeoutException("Campaign E2E wall-clock timeout at " + receipt.lastStep));
        }
        void OnEvent(DarklightEndToEndEvent step)
        {
            if (finished) return;
            if (step == null) throw new InvalidOperationException("E2E emitted a null event.");
            File.AppendAllText(eventsPath, JsonUtility.ToJson(step) + Environment.NewLine);
            receipt.events++;
            receipt.lastChapter = step.chapter;
            receipt.lastCheckpoint = step.checkpoint;
            receipt.lastStep = step.step;
            if (step.kind == "completed") completedEvent = true;
            WriteReceipt();
        }
        void OnLog(string message, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                receipt.runtimeErrors++;
        }
        static string RealSaves()
        {
            string root = Application.persistentDataPath;
            if (!Directory.Exists(root)) return "";
            using (var hash = SHA256.Create())
                return string.Join("|", Directory.GetFiles(root, "*.json*", SearchOption.AllDirectories)
                    .OrderBy(path => path, StringComparer.Ordinal)
                    .Select(path => path + ":" + Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path)))));
        }
        void DisposeTop()
        {
            var item = iterators.Pop();
            (item as IDisposable)?.Dispose();
        }
        void Finish(Exception error)
        {
            if (finished) return;
            finished = true;
            try
            {
                while (iterators.Count > 0)
                {
                    try { DisposeTop(); }
                    catch (Exception cleanup) { if (error == null) error = cleanup; }
                }
                receipt.savesPreserved = initialSaves == RealSaves();
                receipt.completed = completedEvent && error == null;
                receipt.success = receipt.completed && receipt.isolatedStorage && receipt.savesPreserved && receipt.runtimeErrors == 0;
                receipt.status = receipt.success ? "passed" : "failed";
                receipt.exception = error?.ToString();
                if (error == null && !receipt.success)
                    receipt.exception = "Receipt refused: isolation, real saves or runtime console errors failed.";
                receipt.completedUtc = DateTime.UtcNow.ToString("O");
                WriteReceipt();
            }
            catch (Exception writeError)
            {
                receipt.success = false;
                Debug.LogError("E2E receipt/cleanup failure: " + writeError);
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
                if(receipt.interruption!="application-quit")Application.Quit(receipt.success ? 0 : 2);
            }
        }
        void WriteReceipt()
        {
            receipt.elapsedSeconds = (DateTime.UtcNow - started).TotalSeconds;
            string final = Path.Combine(output, "receipt.json");
            string temporary = final + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(receipt, true));
            if (File.Exists(final)) File.Delete(final);
            File.Move(temporary, final);
        }
        void OnApplicationQuit()
        {
            if(finished || output==null)return;
            // Record shutdown before scene teardown. Never mark an interrupted run as passed.
            receipt.interruption="application-quit";
            Finish(new OperationCanceledException($"Player quit before campaign completion at chapter {receipt.lastChapter+1}, checkpoint {receipt.lastCheckpoint}, step {receipt.lastStep}."));
        }
        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            if (!finished && output != null)
            {
                receipt.interruption="adapter-destroyed";
                Finish(new InvalidOperationException("E2E adapter destroyed before completion."));
            }
        }
    }
}
