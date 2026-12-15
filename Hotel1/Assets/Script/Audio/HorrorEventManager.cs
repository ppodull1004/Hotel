using System;
using System.Collections;
using System.Collections.Generic;
using Hotel1.Elevator;
using Hotel1.Flow;
using Hotel1.Lighting;
using Hotel1.Notebook;
using Hotel1.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hotel1.Audio
{
    /// <summary>
    /// Manages all 10 official STORY_BIBLE.md psychological horror events (H01-H10).
    /// Non-blocking, 1-time per playthrough, location-verified, accessible with Korean subtitles,
    /// respects Reduced Horror Lighting setting, and resets cleanly on Restart / Main Menu.
    /// </summary>
    public sealed class HorrorEventManager : MonoBehaviour
    {
        public static HorrorEventManager Instance { get; private set; }

        [SerializeField] private TMP_FontAsset fontAsset;
        [SerializeField] private GameObject room404ShadowSilhouette;

        private readonly HashSet<string> _triggered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _executionLog = new List<string>();

        private FirstPersonController _player;
        private CaseNotebookController _notebook;
        private DocumentViewerController _docViewer;
        private CaseFinaleController _finale;
        private ElevatorManager _elevator;

        private Canvas _subtitleCanvas;
        private CanvasGroup _subtitleGroup;
        private TextMeshProUGUI _subtitleText;
        private Coroutine _subtitleCo;
        private Coroutine _activeEventCo;
        private bool _eventRunning;
        private float _checkTimer;

        public IReadOnlyCollection<string> TriggeredEvents => _triggered;
        public IReadOnlyList<string> ExecutionLog => _executionLog;
        public bool IsEventRunning => _eventRunning;
        public GameObject Room404ShadowSilhouette => room404ShadowSilhouette;

        public bool HasTriggered(string eventId) => _triggered.Contains(eventId);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureSubtitleUI();
            HideSilhouetteImmediate();
        }

        private void Start()
        {
            ResolveRefs();
            SubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (GameFlowController.IsGameplayBlocked || Time.timeScale <= 0f) return;
            if (_finale != null && (_finale.IsOpen || _finale.IsSubmitted)) return;
            if (_docViewer != null && _docViewer.IsOpen) return;
            if (_notebook != null && _notebook.IsOpen) return;

            _checkTimer += Time.deltaTime;
            if (_checkTimer < 0.25f) return;
            _checkTimer = 0f;

            EvaluateContextualTriggers();
        }

        private void ResolveRefs()
        {
            if (_player == null) _player = FindFirstObjectByType<FirstPersonController>();
            if (_notebook == null) _notebook = FindFirstObjectByType<CaseNotebookController>();
            if (_docViewer == null) _docViewer = FindFirstObjectByType<DocumentViewerController>();
            if (_finale == null) _finale = FindFirstObjectByType<CaseFinaleController>();
            if (_elevator == null) _elevator = FindFirstObjectByType<ElevatorManager>();
        }

        private void SubscribeEvents()
        {
            if (_elevator != null)
            {
                _elevator.TravelStarted -= HandleElevatorTravelStarted;
                _elevator.TravelStarted += HandleElevatorTravelStarted;
            }
            if (_finale != null)
            {
                _finale.EndingStarted -= HandleEndingStarted;
                _finale.EndingStarted += HandleEndingStarted;
            }
        }

        private void UnsubscribeEvents()
        {
            if (_elevator != null) _elevator.TravelStarted -= HandleElevatorTravelStarted;
            if (_finale != null) _finale.EndingStarted -= HandleEndingStarted;
        }

        private bool IsReducedLighting =>
            GameSettingsManager.Instance != null && GameSettingsManager.Instance.Current.reducedHorrorLighting;

        private void EvaluateContextualTriggers()
        {
            ResolveRefs();
            if (_player == null || _notebook == null || _eventRunning) return;
            if (_elevator != null && _elevator.IsTransitioning) return;

            Vector3 pos = _player.transform.position;

            // H01: 1F Lobby — after E01 acquired & player steps away from Front Desk (>= 3.6m)
            if (!HasTriggered("H01") && _notebook.IsRecordUnlocked("E01") && InLobby(pos))
            {
                Vector3 deskPos = new Vector3(-4.2f, 1.1f, 0.5f);
                if (Vector2.Distance(new Vector2(pos.x, pos.z), new Vector2(deskPos.x, deskPos.z)) >= 3.6f)
                {
                    StartHorrorEvent("H01", RunH01());
                    return;
                }
            }

            // H02: 1F Laundry — after E03 or E04 acquired while in Laundry
            if (!HasTriggered("H02") && (_notebook.IsRecordUnlocked("E03") || _notebook.IsRecordUnlocked("E04")) && InLaundry(pos))
            {
                StartHorrorEvent("H02", RunH02());
                return;
            }

            // H03: 201 area — when player enters 201 or inspects E08 near 201
            if (!HasTriggered("H03") && InRoom201OrEntry(pos) && (_notebook.IsRecordUnlocked("E08") || pos.x > 103.5f))
            {
                StartHorrorEvent("H03", RunH03());
                return;
            }

            // H04: 204 corridor — after E07 acquired & player exits Room 204 into 2F corridor
            if (!HasTriggered("H04") && _notebook.IsRecordUnlocked("E07") && InFloor2CorridorNear204(pos))
            {
                StartHorrorEvent("H04", RunH04());
                return;
            }

            // H05: 301 — after E09 acquired while inside 301
            if (!HasTriggered("H05") && _notebook.IsRecordUnlocked("E09") && InRoom301(pos))
            {
                StartHorrorEvent("H05", RunH05());
                return;
            }

            // H06: 304 — after E12 acquired while inside 304
            if (!HasTriggered("H06") && _notebook.IsRecordUnlocked("E12") && InRoom304(pos))
            {
                StartHorrorEvent("H06", RunH06());
                return;
            }

            // H08: 403 — after E15 acquired while inside 403
            if (!HasTriggered("H08") && _notebook.IsRecordUnlocked("E15") && InRoom403(pos))
            {
                StartHorrorEvent("H08", RunH08());
                return;
            }

            // H09: 404 — when player enters Room 404 (before or after Safe inspection)
            if (!HasTriggered("H09") && InRoom404(pos))
            {
                StartHorrorEvent("H09", RunH09());
                return;
            }
        }

        private void HandleElevatorTravelStarted(int originFloor, int destFloor)
        {
            ResolveRefs();
            if (_notebook == null || HasTriggered("H07")) return;
            bool investigatedFloor3 = _notebook.IsRecordUnlocked("E09") || _notebook.IsRecordUnlocked("E10") ||
                                      _notebook.IsRecordUnlocked("E11") || _notebook.IsRecordUnlocked("E12");
            if (destFloor == 4 && investigatedFloor3)
            {
                StartHorrorEvent("H07", RunH07(originFloor, destFloor), allowOverlap: true);
            }
        }

        internal void HandleEndingStarted(CaseEnding ending)
        {
            if (HasTriggered("H10")) return;
            _triggered.Add("H10");
            _executionLog.Add($"H10:{ending}");

            var router = GameAudioRouter.Instance;
            if (router == null) return;

            if (ending == CaseEnding.True)
            {
                // H10 TRUE: silence tension, quiet resolution music (existing CaseFinaleController rings checkout bell cleanly!)
                router.SetAmbienceZone(HotelAmbienceZone.None, 0.8f);
                router.SetBgmTrack(HotelBgmTrack.EndingTrue, 0.8f);
                ShowSubtitle("오랜 침묵 끝에, 마지막 호출 벨이 울렸다.", 3.6f, isDialogue: false);
            }
            else if (ending == CaseEnding.Normal)
            {
                // H10 NORMAL: unresolved tension + 404 phone ring via CaseFinaleController phoneCue
                router.SetAmbienceZone(HotelAmbienceZone.Room404, 0.8f);
                router.SetBgmTrack(HotelBgmTrack.EndingNormal, 0.8f);
                ShowSubtitle("[404호 어딘가에서 전화 벨 소리가 멈추지 않는다]", 3.6f, isDialogue: false);
            }
            else
            {
                // H10 BAD: repeating night dread + rolling cart & elevator via CaseFinaleController elevatorCue
                router.SetAmbienceZone(HotelAmbienceZone.Elevator, 0.6f);
                router.SetBgmTrack(HotelBgmTrack.EndingBad, 0.6f);
                ShowSubtitle("[닫히지 않은 복도 너머로 세탁 카트 바퀴 소리가 가까워진다]", 3.6f, isDialogue: false);
            }
        }

        // ==================== OFFICIAL H01-H09 COROUTINES ====================

        private IEnumerator RunH01()
        {
            var router = GameAudioRouter.Instance;
            Vector3 bellPos = new Vector3(-4.20f, 1.15f, -0.35f);
            router?.TriggerHorrorDuck(0.35f, 2.5f);
            GameAudioRouter.PlayServiceBellAt(bellPos, 0.92f);
            ShowSubtitle("[아무도 없는 프런트 데스크에서 호출 벨이 울렸다]", 3.2f, isDialogue: false);

            var lctrl = HotelLightingController.Instance;
            if (lctrl != null && !IsReducedLighting)
            {
                lctrl.SetGroupIntensity("Lobby_FrontDesk", 0.68f);
                yield return new WaitForSeconds(1.2f);
                lctrl.SetGroupIntensity("Lobby_FrontDesk", 1.0f);
            }
            else
            {
                yield return new WaitForSeconds(1.2f);
            }
        }

        private IEnumerator RunH02()
        {
            var router = GameAudioRouter.Instance;
            var lib = router != null ? router.Library : null;
            Vector3 cartPos = new Vector3(5.20f, 0.45f, 11.75f);
            router?.TriggerHorrorDuck(0.32f, 3.0f);
            if (lib != null) router.Play3D(lib.hrrLaundryCartRoll, cartPos, 0.86f, 1.5f, 16f, isHorror: true);
            ShowSubtitle("[세탁실 한쪽에서 세탁 카트 바퀴가 구르는 소리가 들렸다]", 3.4f, isDialogue: false);

            var lctrl = HotelLightingController.Instance;
            if (lctrl != null && !IsReducedLighting)
                lctrl.TriggerFlicker("Laundry_Main", 1.15f, 0.35f);
            yield return new WaitForSeconds(2.6f);
        }

        private IEnumerator RunH03()
        {
            var router = GameAudioRouter.Instance;
            var lib = router != null ? router.Library : null;
            Vector3 keyPos = new Vector3(100.0f, 1.35f, 12.8f);
            router?.TriggerHorrorDuck(0.40f, 2.2f);
            if (lib != null) router.Play3D(lib.hrrKeysJingle, keyPos, 0.82f, 1.5f, 16f, isHorror: true);
            ShowSubtitle("[복도 쪽에서 여러 개의 열쇠가 부딪히는 소리가 들렸다]", 3.2f, isDialogue: false);
            yield return new WaitForSeconds(2.0f);
        }

        private IEnumerator RunH04()
        {
            var router = GameAudioRouter.Instance;
            var lib = router != null ? router.Library : null;
            Vector3 doorPos = new Vector3(98.10f, 1.50f, 4.80f);
            router?.TriggerHorrorDuck(0.30f, 2.8f);
            if (lib != null) router.Play3D(lib.hrrTripleKnock, doorPos, 0.92f, 1.5f, 18f, isHorror: true);
            ShowSubtitle("[등 뒤 204호 문에서 세 번의 노크 소리가 울렸다]", 3.4f, isDialogue: false);

            var lctrl = HotelLightingController.Instance;
            if (lctrl != null && !IsReducedLighting)
                lctrl.TriggerFlicker("Corridor_2F", 1.25f, 0.30f);
            yield return new WaitForSeconds(2.4f);
        }

        private IEnumerator RunH05()
        {
            var router = GameAudioRouter.Instance;
            var lib = router != null ? router.Library : null;
            Vector3 deskPos = new Vector3(203.2f, 1.15f, 9.6f);
            router?.TriggerHorrorDuck(0.35f, 2.6f);
            if (lib != null) router.Play3D(lib.hrrPaperShuffleGhost, deskPos, 0.82f, 1.2f, 14f, isHorror: true);
            ShowSubtitle("[아무도 없는 방에서 서류를 넘기는 소리가 들렸다]", 3.2f, isDialogue: false);

            var lctrl = HotelLightingController.Instance;
            if (lctrl != null && !IsReducedLighting)
            {
                lctrl.SetGroupIntensity("Corridor_3F", 0.50f);
                yield return new WaitForSeconds(1.8f);
                lctrl.SetGroupIntensity("Corridor_3F", 1.0f);
            }
            else
            {
                yield return new WaitForSeconds(1.8f);
            }
        }

        private IEnumerator RunH06()
        {
            // STORY_BIBLE.md: 304호 E12 조사 후 — 전화 벨 → 여성 자막 "제가 죽은 곳은 여기가 아니에요." → 복도 끌리는 소리
            var router = GameAudioRouter.Instance;
            var lib = router != null ? router.Library : null;
            var lctrl = HotelLightingController.Instance;
            Vector3 phonePos = new Vector3(193.44f, 0.85f, 8.36f);

            router?.TriggerHorrorDuck(0.22f, 8.5f);
            if (lib != null) router.Play3D(lib.hrrPhoneRing304, phonePos, 0.88f, 1.5f, 16f, isHorror: true);
            ShowSubtitle("[협탁 위의 끊어진 내선 전화기가 울리기 시작한다]", 2.8f, isDialogue: false);

            if (lctrl != null && !IsReducedLighting) lctrl.SetGroupIntensity("Room_304", 0.58f);
            yield return new WaitForSeconds(2.9f);

            // Abort gracefully if player left 3F completely
            if (_player != null && !OnFloor(_player.transform.position, 3))
            {
                lctrl?.SetGroupIntensity("Room_304", 1.0f);
                yield break;
            }

            if (lib != null) router.Play3D(lib.hrrPhoneStaticVoice, phonePos, 0.85f, 1.5f, 16f, isHorror: true);
            ShowSubtitle("“제가 죽은 곳은 여기가 아니에요.”", 3.8f, isDialogue: true);
            yield return new WaitForSeconds(3.6f);

            if (lib != null)
            {
                router.PlayMoving3D(lib.hrrHeavyDragCorridor, new Vector3(200.0f, 0.35f, 4.8f), new Vector3(200.0f, 0.35f, 13.5f), 3.6f, 0.88f, 1.5f, 20f);
            }
            ShowSubtitle("[문 밖 복도에서 무거운 물체가 끌려가는 소리가 멀어진다]", 3.4f, isDialogue: false);
            yield return new WaitForSeconds(2.8f);

            lctrl?.SetGroupIntensity("Room_304", 1.0f);
        }

        private IEnumerator RunH07(int originFloor, int destFloor)
        {
            // Elevator travel to 4F after 3F investigation: footsteps/cart behind + brief cab dim
            var router = GameAudioRouter.Instance;
            var lib = router != null ? router.Library : null;
            var lctrl = HotelLightingController.Instance;

            router?.TriggerHorrorDuck(0.30f, 2.8f);
            if (lctrl != null && !IsReducedLighting)
            {
                lctrl.SetElevatorDim(originFloor, true);
                lctrl.SetElevatorDim(destFloor, true);
            }

            Vector3 behindPos = _player != null ? _player.transform.position - _player.transform.forward * 1.4f : new Vector3(300f, 1.0f, 21.5f);
            if (lib != null) router.Play3D(lib.hrrFootstepsBehind, behindPos, 0.86f, 1.0f, 10f, isHorror: true);
            ShowSubtitle("[엘리베이터 뒤쪽에서 발소리와 바퀴 소리가 들렸다]", 2.8f, isDialogue: false);

            yield return new WaitForSeconds(1.5f);
            if (lctrl != null)
            {
                lctrl.SetElevatorDim(originFloor, false);
                lctrl.SetElevatorDim(destFloor, false);
            }
        }

        private IEnumerator RunH08()
        {
            var router = GameAudioRouter.Instance;
            var lib = router != null ? router.Library : null;
            Vector3 impactPos = new Vector3(299.2f, 1.45f, 4.8f);
            router?.TriggerHorrorDuck(0.32f, 2.6f);
            if (lib != null) router.Play3D(lib.hrrWallThud403, impactPos, 0.92f, 1.5f, 18f, isHorror: true);
            ShowSubtitle("[벽 너머 맞은편 객실 방향에서 둔탁한 충격음이 울렸다]", 3.4f, isDialogue: false);

            var lctrl = HotelLightingController.Instance;
            if (lctrl != null && !IsReducedLighting)
                lctrl.TriggerFlicker("Corridor_4F", 1.15f, 0.30f);
            yield return new WaitForSeconds(2.2f);
        }

        private IEnumerator RunH09()
        {
            // 404호: Subtle human silhouette behind curtain + Room404_CurtainEventLight pulse -> vanishes on gaze/approach!
            var router = GameAudioRouter.Instance;
            var lib = router != null ? router.Library : null;
            var lctrl = HotelLightingController.Instance;

            router?.TriggerHorrorDuck(0.28f, 4.2f);
            if (lib != null) router.Play2D(lib.hrrShadowStinger404, 0.65f, "hrr_404", 1.0f);
            ShowSubtitle("[어두운 커튼 너머로 희미한 인영이 스쳤다]", 3.4f, isDialogue: false);

            ShowSilhouette(true);
            if (lctrl != null && !IsReducedLighting)
                lctrl.SetRoom404CurtainLight(2.4f, new Color(0.56f, 0.70f, 0.92f));

            float elapsed = 0f;
            bool sawCurtain = false;
            Vector3 curtainPos = new Vector3(290.55f, 1.65f, 4.80f);

            while (elapsed < 5.5f)
            {
                elapsed += Time.deltaTime;
                if (_player != null)
                {
                    Camera cam = Camera.main;
                    if (cam != null)
                    {
                        Vector3 toCurtain = (curtainPos - cam.transform.position).normalized;
                        float dot = Vector3.Dot(cam.transform.forward, toCurtain);
                        if (dot > 0.68f) sawCurtain = true;
                        // Disappear naturally when player turns away after seeing it OR approaches closely
                        if ((sawCurtain && dot < 0.40f && elapsed > 1.0f) ||
                            Vector3.Distance(_player.transform.position, curtainPos) < 3.5f)
                        {
                            break;
                        }
                    }
                }
                yield return null;
            }

            HideSilhouetteImmediate();
            if (lctrl != null) lctrl.SetRoom404CurtainLight(1.15f);
        }

        // ==================== DEBUG / VERIFICATION & RESET ====================

        public bool TriggerEventForVerification(string eventId)
        {
            if (string.IsNullOrEmpty(eventId) || HasTriggered(eventId)) return false;
            switch (eventId.ToUpperInvariant())
            {
                case "H01": StartHorrorEvent("H01", RunH01(), allowOverlap: true); return true;
                case "H02": StartHorrorEvent("H02", RunH02(), allowOverlap: true); return true;
                case "H03": StartHorrorEvent("H03", RunH03(), allowOverlap: true); return true;
                case "H04": StartHorrorEvent("H04", RunH04(), allowOverlap: true); return true;
                case "H05": StartHorrorEvent("H05", RunH05(), allowOverlap: true); return true;
                case "H06": StartHorrorEvent("H06", RunH06(), allowOverlap: true); return true;
                case "H07": StartHorrorEvent("H07", RunH07(3, 4), allowOverlap: true); return true;
                case "H08": StartHorrorEvent("H08", RunH08(), allowOverlap: true); return true;
                case "H09": StartHorrorEvent("H09", RunH09(), allowOverlap: true); return true;
                case "H10": HandleEndingStarted(CaseEnding.True); return true;
                default: return false;
            }
        }

        public void ResetAllEvents()
        {
            if (_activeEventCo != null) { StopCoroutine(_activeEventCo); _activeEventCo = null; }
            if (_subtitleCo != null) { StopCoroutine(_subtitleCo); _subtitleCo = null; }
            _eventRunning = false;
            _triggered.Clear();
            _executionLog.Clear();
            HideSilhouetteImmediate();
            if (_subtitleGroup != null) _subtitleGroup.alpha = 0f;
            HotelLightingController.Instance?.ResetAllLights();
        }

        private void StartHorrorEvent(string id, IEnumerator routine, bool allowOverlap = false)
        {
            if (HasTriggered(id)) return;
            if (_eventRunning && !allowOverlap) return;
            _triggered.Add(id);
            _executionLog.Add(id);
            _activeEventCo = StartCoroutine(RunWrapped(routine));
        }

        private IEnumerator RunWrapped(IEnumerator inner)
        {
            _eventRunning = true;
            yield return StartCoroutine(inner);
            _eventRunning = false;
        }

        // ==================== SILHOUETTE & SUBTITLE UI ====================

        private void ShowSilhouette(bool visible)
        {
            if (room404ShadowSilhouette != null) room404ShadowSilhouette.SetActive(visible);
        }

        private void HideSilhouetteImmediate()
        {
            if (room404ShadowSilhouette != null) room404ShadowSilhouette.SetActive(false);
        }

        public void ShowSubtitle(string message, float durationSeconds, bool isDialogue)
        {
            EnsureSubtitleUI();
            if (_subtitleText == null || _subtitleGroup == null) return;
            if (_subtitleCo != null) StopCoroutine(_subtitleCo);
            _subtitleCo = StartCoroutine(SubtitleRoutine(message, durationSeconds, isDialogue));
        }

        private IEnumerator SubtitleRoutine(string msg, float dur, bool isDialogue)
        {
            _subtitleText.text = msg;
            _subtitleText.color = isDialogue
                ? new Color(0.96f, 0.93f, 0.85f, 1f)
                : new Color(0.84f, 0.80f, 0.72f, 0.92f);
            _subtitleText.fontStyle = isDialogue ? FontStyles.Normal : FontStyles.Italic;

            float t = 0f;
            while (t < 0.25f) { t += Time.unscaledDeltaTime; _subtitleGroup.alpha = Mathf.Clamp01(t / 0.25f); yield return null; }
            _subtitleGroup.alpha = 1f;
            yield return new WaitForSecondsRealtime(Mathf.Max(0.5f, dur));
            t = 0f;
            while (t < 0.45f) { t += Time.unscaledDeltaTime; _subtitleGroup.alpha = 1f - Mathf.Clamp01(t / 0.45f); yield return null; }
            _subtitleGroup.alpha = 0f;
            _subtitleCo = null;
        }

        private void EnsureSubtitleUI()
        {
            if (_subtitleCanvas != null) return;
            var go = new GameObject("HorrorSubtitleCanvas");
            go.transform.SetParent(transform, false);
            _subtitleCanvas = go.AddComponent<Canvas>();
            _subtitleCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _subtitleCanvas.sortingOrder = 45;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = new GameObject("SubtitlePanel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            panel.transform.SetParent(go.transform, false);
            var rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 92f);
            rt.sizeDelta = new Vector2(960f, 68f);

            var img = panel.GetComponent<Image>();
            img.color = new Color32(16, 15, 14, 218);
            img.raycastTarget = false;

            var topTrim = new GameObject("SubtitleTopTrim", typeof(RectTransform), typeof(Image));
            topTrim.transform.SetParent(panel.transform, false);
            var trimRt = topTrim.GetComponent<RectTransform>();
            trimRt.anchorMin = new Vector2(0f, 1f);
            trimRt.anchorMax = new Vector2(1f, 1f);
            trimRt.pivot = new Vector2(0.5f, 1f);
            trimRt.sizeDelta = new Vector2(0f, 2f);
            var trimImg = topTrim.GetComponent<Image>();
            trimImg.color = new Color32(206, 174, 108, 175);
            trimImg.raycastTarget = false;

            _subtitleGroup = panel.GetComponent<CanvasGroup>();
            _subtitleGroup.alpha = 0f;
            _subtitleGroup.blocksRaycasts = false;
            _subtitleGroup.interactable = false;

            var txtGo = new GameObject("SubtitleText", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtGo.transform.SetParent(panel.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(24f, 8f);
            trt.offsetMax = new Vector2(-24f, -8f);

            _subtitleText = txtGo.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) _subtitleText.font = fontAsset;
            _subtitleText.fontSize = 26f;
            _subtitleText.alignment = TextAlignmentOptions.Center;
            _subtitleText.raycastTarget = false;
            _subtitleText.text = string.Empty;
        }

        // ==================== LOCATION HELPERS ====================

        private static bool OnFloor(Vector3 p, int floor) => Mathf.Abs(p.x - (floor - 1) * 100f) < 25f;
        private static bool InLobby(Vector3 p) => p.x >= -7.5f && p.x <= 7.5f && p.z >= -7.5f && p.z <= 7.5f;
        private static bool InLaundry(Vector3 p) => p.x >= 1.8f && p.x <= 12.2f && p.z >= 10.6f && p.z <= 21.4f;
        private static bool InRoom201OrEntry(Vector3 p) => p.x >= 99.0f && p.x <= 110.5f && p.z >= 9.0f && p.z <= 17.0f;
        private static bool InFloor2CorridorNear204(Vector3 p) => p.x >= 98.2f && p.x <= 101.8f && p.z >= 0.0f && p.z <= 8.8f;
        private static bool InRoom301(Vector3 p) => p.x >= 201.8f && p.x <= 210.5f && p.z >= 9.0f && p.z <= 17.0f;
        private static bool InRoom304(Vector3 p) => p.x >= 189.5f && p.x <= 198.2f && p.z >= 0.8f && p.z <= 8.8f;
        private static bool InRoom403(Vector3 p) => p.x >= 301.8f && p.x <= 310.5f && p.z >= 0.8f && p.z <= 8.8f;
        private static bool InRoom404(Vector3 p) => p.x >= 289.5f && p.x <= 298.2f && p.z >= 0.8f && p.z <= 8.8f;

#if UNITY_EDITOR
        public void EditorConfigure(TMP_FontAsset font, GameObject shadowSilhouette)
        {
            fontAsset = font;
            room404ShadowSilhouette = shadowSilhouette;
        }
#endif
    }
}
