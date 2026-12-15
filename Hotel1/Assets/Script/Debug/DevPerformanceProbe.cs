#if DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using Hotel1.Audio;
using Hotel1.Flow;
using Hotel1.Notebook;
using Hotel1.Player;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;

namespace Hotel1.Diagnostics
{
    /// <summary>
    /// Development-build-only FPS/Memory/Render telemetry & multi-resolution UI capture probe.
    /// Completely compiled out of Release builds (#if DEVELOPMENT_BUILD).
    /// - Press F3 in a Development Build to toggle a minimal FPS/RAM overlay.
    /// - Launch with "-tlr-bench -tlr-out <reportPath>" for multi-zone Standalone performance profiling.
    /// - Launch with "-tlr-rescheck -tlr-out <dirPath>" for exact-resolution UI screenshot & bounds verification.
    /// </summary>
    public sealed class DevPerformanceProbe : MonoBehaviour
    {
        private static bool _spawned;
        private static float _bootSceneReadySeconds;

        private bool _showOverlay;
        private float _fpsSmoothed = 60f;

        private ProfilerRecorder _drawCalls;
        private ProfilerRecorder _batches;
        private ProfilerRecorder _setPass;
        private ProfilerRecorder _shadowCasters;
        private ProfilerRecorder _gcAlloc;
        private ProfilerRecorder _gfxMemory;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_spawned) return;
            _spawned = true;
            _bootSceneReadySeconds = Time.realtimeSinceStartup;

            var go = new GameObject("_DevPerformanceProbe");
            DontDestroyOnLoad(go);
            go.AddComponent<DevPerformanceProbe>();
        }

        private void OnEnable()
        {
            _drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _shadowCasters = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Shadow Casters Count");
            _gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _gfxMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");
        }

        private void OnDisable()
        {
            _drawCalls.Dispose();
            _batches.Dispose();
            _setPass.Dispose();
            _shadowCasters.Dispose();
            _gcAlloc.Dispose();
            _gfxMemory.Dispose();
        }

        private void Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            bool bench = HasArg(args, "-tlr-bench");
            bool resCheck = HasArg(args, "-tlr-rescheck");
            bool inputCheck = HasArg(args, "-tlr-inputcheck");
            string outPath = GetArgValue(args, "-tlr-out");

            if (bench)
            {
                StartCoroutine(RunStandaloneBenchmark(outPath));
            }
            else if (resCheck)
            {
                StartCoroutine(RunResolutionUiCheck(outPath));
            }
            else if (inputCheck)
            {
                StartCoroutine(RunPassiveOsInputObserver(outPath));
            }
        }

        private void Update()
        {
            float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
            _fpsSmoothed = Mathf.Lerp(_fpsSmoothed, 1f / dt, 0.1f);

            var kb = Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame)
            {
                _showOverlay = !_showOverlay;
            }
        }

        private void OnGUI()
        {
            if (!_showOverlay) return;
            var rect = new Rect(14f, Screen.height - 86f, 430f, 72f);
            GUI.Box(rect, string.Empty);
            long ramMb = Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
            long gfxMb = _gfxMemory.Valid ? _gfxMemory.LastValue / (1024 * 1024) : 0;
            string txt =
                $"DEV PERF [F3]  |  {Screen.width}x{Screen.height}  |  FPS: {_fpsSmoothed:F1} ({1000f / Mathf.Max(1f, _fpsSmoothed):F1} ms)\n" +
                $"Batches: {_batches.LastValue}  DrawCalls: {_drawCalls.LastValue}  Shadows: {_shadowCasters.LastValue}\n" +
                $"UnityRAM: {ramMb} MB  |  GfxMem: {gfxMb} MB  |  VSync: {QualitySettings.vSyncCount}";
            GUI.Label(new Rect(22f, Screen.height - 82f, 416f, 64f), txt);
        }

        private IEnumerator RunStandaloneBenchmark(string reportPath)
        {
            if (string.IsNullOrEmpty(reportPath))
                reportPath = Path.Combine(Application.persistentDataPath, "tlr-bench-report.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));

            yield return new WaitForSecondsRealtime(1.5f);

            var flow = GameFlowController.Instance;
            var player = FindFirstObjectByType<FirstPersonController>();
            var horror = HorrorEventManager.Instance;
            var settings = GameSettingsManager.Instance;

            var sb = new StringBuilder();
            sb.AppendLine("=== THE LAST ROOM — STANDALONE WINDOWS BENCHMARK ===");
            sb.AppendLine($"Resolution: {Screen.width}x{Screen.height} | Fullscreen: {Screen.fullScreenMode}");
            sb.AppendLine($"GPU: {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB VRAM) | API: {SystemInfo.graphicsDeviceType}");
            sb.AppendLine($"CPU: {SystemInfo.processorType} ({SystemInfo.processorCount} cores) | SystemRAM: {SystemInfo.systemMemorySize} MB");
            sb.AppendLine($"QualityLevel: {QualitySettings.names[QualitySettings.GetQualityLevel()]} | InitialBootLoadSec: {_bootSceneReadySeconds:F2}");

            // Measure VSync=1 lock first (1.5s in Main Menu)
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(0.4f);
            var vsyncStats = new ZoneStats();
            yield return SampleZone("MainMenu_VSyncON", 1.8f, vsyncStats);
            sb.AppendLine(vsyncStats.Format());

            // Now measure uncapped VSync=0 across all 7 zones so we see true GPU/CPU headroom!
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(0.3f);

            long startResMb = Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
            long startMonoMb = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);

            var allZones = new List<ZoneStats>();

            // 1. Main Menu (3D Lobby)
            var zMenu = new ZoneStats();
            yield return SampleZone("01_MainMenu_3D", 2.5f, zMenu);
            allZones.Add(zMenu);

            // Enter Gameplay
            if (flow != null) flow.DebugEnterPlayingImmediate();
            yield return new WaitForSecondsRealtime(0.5f);

            // 2. 1F Lobby
            if (player != null) { player.TeleportTo(new Vector3(0.0f, 0.08f, -4.2f)); Aim(player, new Vector3(-3.8f, 1.2f, -0.5f)); }
            yield return new WaitForSecondsRealtime(0.35f);
            var zLobby = new ZoneStats();
            yield return SampleZone("02_1F_Lobby", 2.5f, zLobby);
            allZones.Add(zLobby);

            // 3. 1F Laundry
            if (player != null) { player.TeleportTo(new Vector3(4.2f, 0.08f, 14.5f)); Aim(player, new Vector3(8.5f, 1.1f, 16.5f)); }
            yield return new WaitForSecondsRealtime(0.35f);
            var zLaundry = new ZoneStats();
            yield return SampleZone("03_1F_Laundry", 2.5f, zLaundry);
            allZones.Add(zLaundry);

            // 4. 2F Room 201
            if (player != null) { player.TeleportTo(new Vector3(103.5f, 0.08f, 12.8f)); Aim(player, new Vector3(109.5f, 1.3f, 12.8f)); }
            yield return new WaitForSecondsRealtime(0.35f);
            var z201 = new ZoneStats();
            yield return SampleZone("04_2F_Room201", 2.5f, z201);
            allZones.Add(z201);

            // 5. 3F Room 304
            if (player != null) { player.TeleportTo(new Vector3(196.4f, 0.08f, 4.9f)); Aim(player, new Vector3(193.0f, 1.0f, 7.2f)); }
            yield return new WaitForSecondsRealtime(0.35f);
            var z304 = new ZoneStats();
            yield return SampleZone("05_3F_Room304", 2.5f, z304);
            allZones.Add(z304);

            // 6. 4F Room 404 + H09 Horror Event Active
            if (player != null) { player.TeleportTo(new Vector3(296.3f, 0.08f, 4.8f)); Aim(player, new Vector3(290.3f, 1.2f, 4.8f)); }
            if (horror != null) horror.TriggerEventForVerification("H09");
            yield return new WaitForSecondsRealtime(0.35f);
            var z404 = new ZoneStats();
            yield return SampleZone("06_4F_Room404_H09", 2.5f, z404);
            allZones.Add(z404);

            // 7. Elevator Interior (4F)
            if (player != null) { player.TeleportTo(new Vector3(300.0f, 0.08f, 18.6f)); Aim(player, new Vector3(300.0f, 1.4f, 14.0f)); }
            yield return new WaitForSecondsRealtime(0.35f);
            var zElev = new ZoneStats();
            yield return SampleZone("07_4F_Elevator", 2.5f, zElev);
            allZones.Add(zElev);

            // Restore VSync default
            if (settings != null) QualitySettings.vSyncCount = settings.Current.vsync ? 1 : 0;

            long endResMb = Profiler.GetTotalReservedMemoryLong() / (1024 * 1024);
            long endMonoMb = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);

            sb.AppendLine("--- UNCAPPED (VSync=0) MULTI-ZONE RESULTS ---");
            double sumAvgFps = 0, min1Low = double.MaxValue;
            foreach (var z in allZones)
            {
                sb.AppendLine(z.Format());
                sumAvgFps += z.AvgFps;
                if (z.OnePercentLowFps < min1Low) min1Low = z.OnePercentLowFps;
            }
            sb.AppendLine($"OVERALL_UNCAPPED: MeanAvgFPS={sumAvgFps / allZones.Count:F1} | Worst1%LowFPS={min1Low:F1}");
            sb.AppendLine($"MEMORY_DELTA: UnityReserved {startResMb}MB -> {endResMb}MB (delta={endResMb - startResMb:+0;-0;0}MB) | UnityAlloc {startMonoMb}MB -> {endMonoMb}MB (delta={endMonoMb - startMonoMb:+0;-0;0}MB)");

            File.WriteAllText(reportPath, sb.ToString(), Encoding.UTF8);
            yield return new WaitForSecondsRealtime(0.25f);
            Application.Quit();
        }

        private IEnumerator SampleZone(string label, float durationSeconds, ZoneStats stats)
        {
            stats.Label = label;
            var dts = new List<float>(512);
            long sumBatches = 0, sumDraws = 0, sumSetPass = 0, sumShadows = 0, sumGc = 0;
            long peakGfx = 0;

            float elapsed = 0f;
            while (elapsed < durationSeconds)
            {
                yield return null;
                float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0002f, 0.5f);
                elapsed += dt;
                dts.Add(dt);

                if (_batches.Valid) sumBatches += _batches.LastValue;
                if (_drawCalls.Valid) sumDraws += _drawCalls.LastValue;
                if (_setPass.Valid) sumSetPass += _setPass.LastValue;
                if (_shadowCasters.Valid) sumShadows += _shadowCasters.LastValue;
                if (_gcAlloc.Valid) sumGc += _gcAlloc.LastValue;
                if (_gfxMemory.Valid && _gfxMemory.LastValue > peakGfx) peakGfx = _gfxMemory.LastValue;
            }

            int n = Mathf.Max(1, dts.Count);
            float totalTime = 0f;
            foreach (float d in dts) totalTime += d;
            stats.Frames = n;
            stats.AvgMs = (totalTime / n) * 1000f;
            stats.AvgFps = n / Mathf.Max(0.001f, totalTime);

            dts.Sort(); // ascending frame times; slowest 1% at end
            int p99Index = Mathf.Clamp(Mathf.FloorToInt(n * 0.99f), 0, n - 1);
            float slow1Sum = 0f;
            int slowCount = Mathf.Max(1, n - p99Index);
            for (int i = p99Index; i < n; i++) slow1Sum += dts[i];
            float avgSlow1Dt = slow1Sum / slowCount;
            stats.OnePercentLowMs = avgSlow1Dt * 1000f;
            stats.OnePercentLowFps = 1f / Mathf.Max(0.0002f, avgSlow1Dt);

            stats.AvgBatches = sumBatches / (double)n;
            stats.AvgDrawCalls = sumDraws / (double)n;
            stats.AvgSetPass = sumSetPass / (double)n;
            stats.AvgShadows = sumShadows / (double)n;
            stats.AvgGcKb = (sumGc / (double)n) / 1024.0;
            stats.GfxMemMb = peakGfx / (1024.0 * 1024.0);
            stats.ProcessRamMb = Profiler.GetTotalReservedMemoryLong() / (1024.0 * 1024.0);
        }

        private IEnumerator RunResolutionUiCheck(string outDir)
        {
            if (string.IsNullOrEmpty(outDir))
                outDir = Path.Combine(Application.persistentDataPath, "tlr-rescheck");
            Directory.CreateDirectory(outDir);

            yield return new WaitForSecondsRealtime(1.0f);

            var flow = GameFlowController.Instance;
            var notebook = FindFirstObjectByType<CaseNotebookController>();
            var docViewer = FindFirstObjectByType<DocumentViewerController>();
            var finale = FindFirstObjectByType<CaseFinaleController>();
            var safe = FindFirstObjectByType<CaseSafe>();
            var player = FindFirstObjectByType<FirstPersonController>();

            // Prepare full clue state once for rich Notebook & Report captures across all 4 resolutions
            var tryOpenMi = typeof(CaseSafe).GetMethod("TryOpen", BindingFlags.Instance | BindingFlags.NonPublic);
            var cluePi = typeof(CaseSafe).GetProperty("Clue", BindingFlags.Instance | BindingFlags.NonPublic);
            var acqSafeMi = typeof(CaseNotebookController).GetMethod("TryAcquireSafeRecord", BindingFlags.Instance | BindingFlags.NonPublic);
            var safeClue = cluePi.GetValue(safe) as ClueInspectable;

            Vector2Int[] targets =
            {
                new Vector2Int(1280, 720),
                new Vector2Int(1600, 900),
                new Vector2Int(1920, 1080),
                new Vector2Int(2560, 1440)
            };

            var sb = new StringBuilder();
            bool preparedGameplay = false;
            bool safeUnlocked = false;

            foreach (var res in targets)
            {
                Screen.SetResolution(res.x, res.y, FullScreenMode.Windowed);
                yield return new WaitForSecondsRealtime(0.45f);
                string tag = $"{res.x}x{res.y}";
                sb.AppendLine($"Target={tag} | ActualWindow={Screen.width}x{Screen.height}");

                if (!preparedGameplay)
                {
                    // Capture Main Menu, Settings, Credits on first pass, then repeat key modals per resolution
                    yield return new WaitForEndOfFrame();
                    SaveShot(outDir, $"{tag}_01_MainMenu.png");

                    flow.OpenSettings();
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveShot(outDir, $"{tag}_02_Settings.png");
                    flow.CloseSubPanel();

                    flow.OpenCredits();
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveShot(outDir, $"{tag}_03_Credits.png");
                    flow.CloseSubPanel();

                    flow.DebugEnterPlayingImmediate();
                    yield return new WaitForSecondsRealtime(0.25f);
                    preparedGameplay = true;

                    // Pause
                    flow.PauseGame();
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveShot(outDir, $"{tag}_04_Pause.png");
                    flow.ResumeGame();
                    yield return null;

                    // Safe Keypad
                    if (player != null && safe != null) { player.TeleportTo(new Vector3(294.2f, 0.08f, 4.8f)); Aim(player, safe.transform.position); }
                    finale.OpenSafe(safeClue);
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveShot(outDir, $"{tag}_05_SafeKeypad.png");
                    finale.DebugClosePreview();
                    yield return null;

                    // Unlock all clues & open safe
                    for (int i = 0; i < 20; i++) notebook.TryUnlockRecord($"E{i:00}");
                    tryOpenMi.Invoke(safe, new object[] { "1107" });
                    yield return new WaitForSecondsRealtime(0.95f);
                    if (safe.IsOpen && safeClue != null && safeClue.SafeContents != null)
                    {
                        foreach (var rec in safeClue.SafeContents) acqSafeMi.Invoke(notebook, new object[] { safe, rec });
                    }
                    notebook.TryRunComparison("D01");
                    notebook.TryRunComparison("D02");
                    safeUnlocked = true;
                }

                // Capture key UIs at EVERY resolution (Notebook Evidence & Deductions, Document, Final Report, Ending Results, Pause, Settings, Credits)
                var e01 = notebook.GetRecordById("E01");
                docViewer.OpenDocument(e01.title, e01.body, e01.sourceOrLocation, false);
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveShot(outDir, $"{tag}_Document.png");
                docViewer.CloseDocument();
                yield return null;

                notebook.OpenNotebook();
                notebook.SelectPart(NotebookPart.Evidence);
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveShot(outDir, $"{tag}_Notebook_Evidence.png");

                notebook.SelectPart(NotebookPart.Deductions);
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveShot(outDir, $"{tag}_Notebook_Deductions.png");
                notebook.CloseNotebook();
                yield return null;

                if (safeUnlocked)
                {
                    finale.OpenReport();
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveShot(outDir, $"{tag}_FinalReport.png");
                    finale.DebugClosePreview();
                    yield return null;

                    finale.DebugShowResultsPreview(0);
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    SaveShot(outDir, $"{tag}_EndingTrue.png");
                    finale.DebugClosePreview();
                    yield return null;
                }

                flow.PauseGame();
                yield return null;
                flow.OpenSettings();
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveShot(outDir, $"{tag}_Settings.png");
                flow.CloseSubPanel();
                flow.ResumeGame();
                yield return null;
            }

            // Restore 1920x1080 fullscreen cleanly before exiting
            Screen.SetResolution(1920, 1080, FullScreenMode.FullScreenWindow);
            sb.AppendLine("STATUS=OK");
            File.WriteAllText(Path.Combine(outDir, "rescheck_summary.txt"), sb.ToString(), Encoding.UTF8);
            yield return new WaitForSecondsRealtime(0.2f);
            Application.Quit();
        }

        private IEnumerator RunPassiveOsInputObserver(string outPath)
        {
            if (string.IsNullOrEmpty(outPath))
                outPath = Path.Combine(Application.persistentDataPath, "tlr-inputcheck.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));

            yield return new WaitForSecondsRealtime(1.2f);
            var flow = GameFlowController.Instance;
            var fpc = FindFirstObjectByType<FirstPersonController>();
            var nb = FindFirstObjectByType<CaseNotebookController>();
            var cam = fpc != null ? fpc.GetComponentInChildren<Camera>(true) : null;

            // Execute the exact MainMenu -> StartNewGame -> SkipIntro -> Playing transition (no teleporting!)
            flow.StartNewGame();
            yield return new WaitForSecondsRealtime(1.1f);
            flow.SkipIntro();
            yield return new WaitForSecondsRealtime(1.4f);

            var sb = new StringBuilder();
            Vector3 startPos = fpc.transform.position;
            float startYaw = fpc.transform.eulerAngles.y;
            float startPitch = cam != null ? cam.transform.localEulerAngles.x : 0f;

            sb.AppendLine($"ENTERED_PLAYING: state={flow.State} blocked={GameFlowController.IsGameplayBlocked} fpcEnabled={fpc.enabled} locked={Cursor.lockState} focused={Application.isFocused}");
            sb.AppendLine($"START: pos={startPos:F3} yaw={startYaw:F2} pitch={startPitch:F2}");

            // Write ready signal so PowerShell starts sending real Win32 OS SendInput events!
            File.WriteAllText(outPath + ".ready", "READY", Encoding.UTF8);

            float maxDeltaX = 0f, maxDeltaY = 0f;
            bool sawW = false, sawS = false, sawA = false, sawD = false, sawN = false, sawPause = false;
            Vector3 maxDisp = Vector3.zero;
            float maxYawDiff = 0f, maxPitchDiff = 0f;

            float elapsed = 0f;
            while (elapsed < 7.0f)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;

                var kb = Keyboard.current;
                var mouse = Mouse.current;
                if (kb != null)
                {
                    if (kb.wKey.isPressed) sawW = true;
                    if (kb.sKey.isPressed) sawS = true;
                    if (kb.aKey.isPressed) sawA = true;
                    if (kb.dKey.isPressed) sawD = true;
                }
                if (mouse != null)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    if (Mathf.Abs(d.x) > maxDeltaX) maxDeltaX = Mathf.Abs(d.x);
                    if (Mathf.Abs(d.y) > maxDeltaY) maxDeltaY = Mathf.Abs(d.y);
                }
                if (nb != null && nb.IsOpen) sawN = true;
                if (flow.State == GameFlowState.Paused) sawPause = true;

                Vector3 disp = fpc.transform.position - startPos;
                if (disp.magnitude > maxDisp.magnitude) maxDisp = disp;
                float yd = Mathf.Abs(Mathf.DeltaAngle(startYaw, fpc.transform.eulerAngles.y));
                if (yd > maxYawDiff) maxYawDiff = yd;
                if (cam != null)
                {
                    float pd = Mathf.Abs(Mathf.DeltaAngle(startPitch, cam.transform.localEulerAngles.x));
                    if (pd > maxPitchDiff) maxPitchDiff = pd;
                }
            }

            Vector3 endPos = fpc.transform.position;
            float endYaw = fpc.transform.eulerAngles.y;
            float endPitch = cam != null ? cam.transform.localEulerAngles.x : 0f;

            sb.AppendLine($"END: pos={endPos:F3} yaw={endYaw:F2} pitch={endPitch:F2}");
            sb.AppendLine($"KEYS_SEEN: W={sawW} S={sawS} A={sawA} D={sawD} NotebookOpened={sawN} PauseOpened={sawPause}");
            sb.AppendLine($"MOUSE_DELTA_MAX: dx={maxDeltaX:F2} dy={maxDeltaY:F2}");
            sb.AppendLine($"MOTION_OBSERVED: maxDisp={maxDisp.magnitude:F3}m maxYawDiff={maxYawDiff:F2}deg maxPitchDiff={maxPitchDiff:F2}deg");
            File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
            yield return new WaitForSecondsRealtime(0.2f);
            Application.Quit();
        }

        private static void Aim(FirstPersonController player, Vector3 target)
        {
            var cam = player.GetComponentInChildren<Camera>();
            if (cam == null) return;
            Vector3 dir = (target - cam.transform.position).normalized;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.sqrMagnitude > 0.001f) player.transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
            cam.transform.LookAt(target);
        }

        private static void SaveShot(string dir, string name)
        {
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex != null)
            {
                File.WriteAllBytes(Path.Combine(dir, name), tex.EncodeToPNG());
                Destroy(tex);
            }
        }

        private static bool HasArg(string[] args, string flag)
        {
            foreach (string a in args)
                if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string GetArgValue(string[] args, string flag)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        private sealed class ZoneStats
        {
            public string Label;
            public int Frames;
            public double AvgFps;
            public double OnePercentLowFps;
            public double AvgMs;
            public double OnePercentLowMs;
            public double AvgBatches;
            public double AvgDrawCalls;
            public double AvgSetPass;
            public double AvgShadows;
            public double AvgGcKb;
            public double GfxMemMb;
            public double ProcessRamMb;

            public string Format()
            {
                return $"{Label,-20} | Frames={Frames,4} | AvgFPS={AvgFps,6:F1} ({AvgMs,5:F2}ms) | 1%Low={OnePercentLowFps,6:F1} ({OnePercentLowMs,5:F2}ms) | Batches={AvgBatches,5:F0} Draws={AvgDrawCalls,5:F0} SetPass={AvgSetPass,4:F0} Shadows={AvgShadows,4:F0} | GC/f={AvgGcKb,5:F1}KB | Gfx={GfxMemMb,5:F0}MB RAM={ProcessRamMb,5:F0}MB";
            }
        }
    }
}
#endif
