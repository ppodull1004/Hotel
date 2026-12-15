using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Hotel1.Elevator;
using Hotel1.Flow;
using Hotel1.Player;

namespace Hotel1.Notebook
{
    public enum NotebookPart
    {
        Evidence = 0,
        Suspects = 1,
        Witnesses = 2,
        Timeline = 3,
        Deductions = 4
    }

    /// <summary>
    /// Controls the Detective Casebook UI, input blocking, tab navigation, clue unlocking, and interactive evidence comparison.
    /// PHASE F: Leather-bound twin-page detective casebook with structured Evidence, Suspect/Witness profiles,
    /// color-coded Timeline, and dedicated Evidence Comparison panel (D01-D12 official vs auxiliary cleanly separated).
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public class CaseNotebookController : MonoBehaviour
    {
        [Header("Data & References")]
        [SerializeField] private CaseDatabase database;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private ElevatorManager elevatorManager;
        [SerializeField] private DocumentViewerController documentViewer;
        [SerializeField] private CaseFinaleController finale;
        [SerializeField] private Button finalReportButton;
        [SerializeField] private TMP_FontAsset fontAsset;

        [Header("UI Elements")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private TextMeshProUGUI partTitleText;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private RectTransform listContent;
        [SerializeField] private GameObject portraitFrame;
        [SerializeField] private Image portraitImage;
        [SerializeField] private TextMeshProUGUI detailTitleText;
        [SerializeField] private TextMeshProUGUI detailMetaText;
        [SerializeField] private TextMeshProUGUI detailBodyText;
        [SerializeField] private TextMeshProUGUI goalsSummaryText;
        [SerializeField] private Button compareButton;
        [SerializeField] private TextMeshProUGUI compareButtonText;

        private sealed class RuntimeRecordOverride
        {
            public bool hasEventTime;
            public int eventTimeMinutes;
            public string eventTimeLabel;
            public string sourceOrLocation;
        }

        private readonly HashSet<string> _unlockedRecordIds = new HashSet<string>();
        private readonly HashSet<string> _unlockedGoalIds = new HashSet<string>();
        private readonly Dictionary<string, CaseRecordData> _recordsById = new Dictionary<string, CaseRecordData>();
        private readonly Dictionary<string, PersonProfileData> _peopleById = new Dictionary<string, PersonProfileData>();
        private readonly Dictionary<string, CaseGoalData> _goalsById = new Dictionary<string, CaseGoalData>();
        private readonly Dictionary<string, RuntimeRecordOverride> _runtimeOverrides = new Dictionary<string, RuntimeRecordOverride>();
        private readonly Dictionary<NotebookPart, int> _selectedIndexByPart = new Dictionary<NotebookPart, int>
        {
            { NotebookPart.Evidence, 0 },
            { NotebookPart.Suspects, 0 },
            { NotebookPart.Witnesses, 0 },
            { NotebookPart.Timeline, 0 },
            { NotebookPart.Deductions, 0 }
        };

        private bool _isOpen;
        private int _closedFrame = -1;
        private NotebookPart _currentPart = NotebookPart.Evidence;
        private CursorLockMode _previousCursorLockMode = CursorLockMode.Locked;
        private bool _previousCursorVisible;

        // Interactive manual comparison selection state (inside Deductions tab)
        private string _manualPickA;
        private string _manualPickB;
        private string _manualFeedback;
        private bool _manualFeedbackPositive;

        // PHASE F dynamic book UI refs
        private bool _bookSkinBuilt;
        private Button[] _bookTabButtons;
        private TextMeshProUGUI _pageNumberText;
        private TextMeshProUGUI _leftHeaderText;
        private RectTransform _rightActionBar;
        private Button _executeDeductionBtn;
        private TextMeshProUGUI _executeDeductionBtnText;
        private ScrollRect _detailScrollRect;
        private ScrollRect _listScrollRect;

        public bool IsOpen => _isOpen;
        public bool ClosedThisFrame => _closedFrame == Time.frameCount;
        public NotebookPart CurrentPart => _currentPart;
        public IReadOnlyCollection<string> UnlockedRecordIds => _unlockedRecordIds;
        public IReadOnlyCollection<string> UnlockedGoalIds => _unlockedGoalIds;

        public void ConfigureUI(
            CaseDatabase db,
            FirstPersonController fpc,
            ElevatorManager elev,
            TMP_FontAsset font,
            GameObject root,
            TextMeshProUGUI titleText,
            Button[] tabs,
            RectTransform listParent,
            GameObject photoFrame,
            Image photoImage,
            TextMeshProUGUI detTitle,
            TextMeshProUGUI detMeta,
            TextMeshProUGUI detBody)
        {
            database = db;
            playerController = fpc;
            elevatorManager = elev;
            fontAsset = font;
            panelRoot = root;
            partTitleText = titleText;
            tabButtons = tabs;
            listContent = listParent;
            portraitFrame = photoFrame;
            portraitImage = photoImage;
            detailTitleText = detTitle;
            detailMetaText = detMeta;
            detailBodyText = detBody;
        }

        public void ConfigurePhase3UI(
            DocumentViewerController viewer,
            TextMeshProUGUI goalsText,
            Button cmpButton,
            TextMeshProUGUI cmpButtonText)
        {
            documentViewer = viewer;
            goalsSummaryText = goalsText;
            compareButton = cmpButton;
            compareButtonText = cmpButtonText;
        }

        private void Awake()
        {
            if (finalReportButton != null)
            {
                finalReportButton.onClick.AddListener(() => finale.OpenReport());
            }
            if (playerController == null) playerController = FindFirstObjectByType<FirstPersonController>();
            if (elevatorManager == null) elevatorManager = FindFirstObjectByType<ElevatorManager>();
            if (documentViewer == null) documentViewer = FindFirstObjectByType<DocumentViewerController>();
            if (finale == null) finale = FindFirstObjectByType<CaseFinaleController>();

            InitializeDatabase();
            BuildDetectiveBookSkin();

            if (compareButton != null)
            {
                compareButton.onClick.RemoveAllListeners();
                compareButton.onClick.AddListener(OnCompareButtonClicked);
                compareButton.gameObject.SetActive(false);
            }

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void InitializeDatabase()
        {
            _unlockedRecordIds.Clear();
            _unlockedGoalIds.Clear();
            _recordsById.Clear();
            _peopleById.Clear();
            _goalsById.Clear();
            _runtimeOverrides.Clear();

            if (database == null) return;

            foreach (CaseRecordData rec in database.records)
            {
                if (rec == null || string.IsNullOrEmpty(rec.recordId)) continue;
                _recordsById[rec.recordId] = rec;
                if (rec.unlockedByDefault && !rec.requiresSafeOpening &&
                    string.IsNullOrEmpty(rec.timelineSourceRecordId))
                {
                    _unlockedRecordIds.Add(rec.recordId);
                }
            }

            foreach (PersonProfileData p in database.people)
            {
                if (p == null || string.IsNullOrEmpty(p.personId)) continue;
                _peopleById[p.personId] = p;
            }

            foreach (CaseGoalData goal in database.goals)
            {
                if (goal == null || string.IsNullOrEmpty(goal.goalId)) continue;
                _goalsById[goal.goalId] = goal;
                if (goal.availableByDefault)
                {
                    _unlockedGoalIds.Add(goal.goalId);
                }
            }
        }

        private void Update()
        {
            if (GameFlowController.IsGameplayBlocked) return;
            if (finale != null && finale.BlocksInput) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (!_isOpen)
            {
                if (kb.nKey.wasPressedThisFrame && !kb.escapeKey.wasPressedThisFrame)
                {
                    if ((elevatorManager != null && elevatorManager.IsTransitioning) ||
                        (documentViewer != null && documentViewer.IsOpen))
                    {
                        return;
                    }
                    OpenNotebook();
                }
                return;
            }

            if (kb.nKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
            {
                CloseNotebook();
                return;
            }
            if (kb.rKey.wasPressedThisFrame && finale != null && finale.CanFileReport)
            {
                finale.OpenReport();
                return;
            }

            if (kb.leftArrowKey.wasPressedThisFrame)
            {
                StepPart(-1);
            }
            else if (kb.rightArrowKey.wasPressedThisFrame)
            {
                StepPart(1);
            }
        }

        public bool OpenNotebook()
        {
            if (GameFlowController.IsGameplayBlocked) return false;
            if (_isOpen || (finale != null && finale.BlocksInput)) return false;
            if ((elevatorManager != null && elevatorManager.IsTransitioning) ||
                (documentViewer != null && documentViewer.IsOpen))
            {
                return false;
            }

            _previousCursorLockMode = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            _isOpen = true;
            if (playerController != null) playerController.SetNotebookOpen(true);
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                panelRoot.transform.SetAsLastSibling();
            }

            GameAudioRouter.PlayNotebookOpen();
            RefreshUI();
            return true;
        }

        public void CloseNotebook()
        {
            if (!_isOpen) return;

            _isOpen = false;
            _closedFrame = Time.frameCount;
            GameAudioRouter.PlayNotebookClose();
            if (panelRoot != null) panelRoot.SetActive(false);
            if (playerController != null) playerController.SetNotebookOpen(false);

            Cursor.lockState = _previousCursorLockMode;
            Cursor.visible = _previousCursorVisible;
        }

        public void StepPart(int delta)
        {
            int next = Mathf.Clamp((int)_currentPart + delta, 0, 4);
            SelectPart((NotebookPart)next);
        }

        public void SelectPart(NotebookPart part)
        {
            bool changed = _isOpen && _currentPart != part;
            _currentPart = part;
            if (_isOpen)
            {
                if (changed) GameAudioRouter.PlayPageFlip();
                RefreshUI();
            }
        }

        public bool IsRecordUnlocked(string recordId)
        {
            return !string.IsNullOrEmpty(recordId) && _unlockedRecordIds.Contains(recordId);
        }

        public CaseRecordData GetRecordById(string recordId)
        {
            if (string.IsNullOrEmpty(recordId)) return null;
            return _recordsById.TryGetValue(recordId, out CaseRecordData rec) ? rec : null;
        }

        public bool TryUnlockRecord(string recordId)
        {
            CaseRecordData record = GetRecordById(recordId);
            if (record == null || record.requiresSafeOpening || !string.IsNullOrEmpty(record.timelineSourceRecordId))
            {
                return false;
            }
            return Acquire(recordId);
        }

        internal bool TryAcquireSafeRecord(CaseSafe safe, CaseRecordData record)
        {
            return safe != null && record != null && record.requiresSafeOpening &&
                GetRecordById(record.recordId) == record && safe.ContainsRevealedRecord(record) && Acquire(record.recordId);
        }

        private bool Acquire(string recordId)
        {
            if (!_unlockedRecordIds.Add(recordId)) return false;

            ApplyEnrichmentsForTrigger(recordId);

            if (_isOpen) RefreshUI();
            return true;
        }

        public bool IsGoalUnlocked(string goalId)
        {
            return !string.IsNullOrEmpty(goalId) && _unlockedGoalIds.Contains(goalId);
        }

        public bool IsGoalCompleted(string goalId)
        {
            if (!IsGoalUnlocked(goalId) || !_goalsById.TryGetValue(goalId, out CaseGoalData goal) || goal == null)
                return false;
            if (goal.completionRecordIds == null || goal.completionRecordIds.Count == 0) return false;
            foreach (string reqId in goal.completionRecordIds)
            {
                if (!IsRecordUnlocked(reqId)) return false;
            }
            return true;
        }

        public bool TryUnlockGoal(string goalId)
        {
            if (string.IsNullOrEmpty(goalId) || !_goalsById.ContainsKey(goalId)) return false;
            if (!_unlockedGoalIds.Add(goalId)) return false;
            if (_isOpen) RefreshUI();
            return true;
        }

        public static bool IsOfficialDeductionRule(CaseComparisonRule rule)
        {
            return rule != null && !string.IsNullOrEmpty(rule.comparisonId) &&
                   rule.comparisonId.StartsWith("D", StringComparison.Ordinal) &&
                   rule.comparisonId.Length == 3 &&
                   char.IsDigit(rule.comparisonId[1]) && char.IsDigit(rule.comparisonId[2]);
        }

        public (int CompletedOfficial, int TotalOfficial, int CompletedAuxiliary, int TotalAuxiliary) GetDeductionStats()
        {
            int cOff = 0, tOff = 0, cAux = 0, tAux = 0;
            if (database == null || database.comparisons == null) return (0, 0, 0, 0);
            foreach (CaseComparisonRule rule in database.comparisons)
            {
                if (rule == null || string.IsNullOrEmpty(rule.comparisonId)) continue;
                bool done = IsRecordUnlocked(rule.resultRecordId);
                if (IsOfficialDeductionRule(rule))
                {
                    tOff++;
                    if (done) cOff++;
                }
                else
                {
                    tAux++;
                    if (done) cAux++;
                }
            }
            return (cOff, tOff, cAux, tAux);
        }

        private bool AreComparisonRequirementsMet(CaseComparisonRule rule)
        {
            if (rule == null) return false;
            if (rule.requiredRecordIds != null && rule.requiredRecordIds.Count > 0)
            {
                foreach (string reqId in rule.requiredRecordIds)
                {
                    if (!IsRecordUnlocked(reqId)) return false;
                }
                return true;
            }
            return IsRecordUnlocked(rule.recordIdA) && IsRecordUnlocked(rule.recordIdB);
        }

        public List<CaseComparisonRule> GetAvailableComparisons()
        {
            var available = new List<CaseComparisonRule>();
            if (database == null || database.comparisons == null) return available;

            foreach (CaseComparisonRule rule in database.comparisons)
            {
                if (rule == null || string.IsNullOrEmpty(rule.comparisonId)) continue;
                if (AreComparisonRequirementsMet(rule) && !IsRecordUnlocked(rule.resultRecordId))
                {
                    available.Add(rule);
                }
            }
            return available;
        }

        public bool TryRunComparison(string comparisonId)
        {
            if (database == null || database.comparisons == null || string.IsNullOrEmpty(comparisonId))
                return false;

            foreach (CaseComparisonRule rule in database.comparisons)
            {
                if (rule == null || rule.comparisonId != comparisonId) continue;
                if (AreComparisonRequirementsMet(rule))
                {
                    bool unlocked = TryUnlockRecord(rule.resultRecordId);
                    if (unlocked)
                    {
                        GameAudioRouter.PlayDeductionMatch();
                        string tag = IsOfficialDeductionRule(rule) ? $"공식 추리 완료 · {rule.comparisonId}" : "증거 대조 완료 · 보조";
                        GameHudOverlay.Instance?.ShowToast(tag, rule.label, isDeduction: true);
                        if (!string.IsNullOrEmpty(rule.unlockGoalId))
                        {
                            TryUnlockGoal(rule.unlockGoalId);
                        }
                    }
                    return unlocked;
                }
                return false;
            }
            return false;
        }

        public int TryRunAvailableComparisons()
        {
            int unlocked = 0;
            List<CaseComparisonRule> available = GetAvailableComparisons();
            foreach (CaseComparisonRule rule in available)
            {
                if (TryRunComparison(rule.comparisonId)) unlocked++;
            }
            return unlocked;
        }

        private void OnCompareButtonClicked()
        {
            // Open the Deductions tab so the player can review & execute comparisons with full context
            if (_currentPart != NotebookPart.Deductions)
            {
                SelectPart(NotebookPart.Deductions);
                return;
            }
            List<CaseComparisonRule> available = GetAvailableComparisons();
            if (available.Count > 0 && TryRunComparison(available[0].comparisonId))
            {
                RefreshUI();
            }
        }

        private void ApplyEnrichmentsForTrigger(string triggerRecordId)
        {
            if (database == null || database.enrichments == null) return;

            foreach (RecordEnrichmentRule rule in database.enrichments)
            {
                if (rule == null || rule.triggerRecordId != triggerRecordId || string.IsNullOrEmpty(rule.targetRecordId))
                    continue;
                if (!_recordsById.TryGetValue(rule.targetRecordId, out CaseRecordData target)) continue;

                if (!_runtimeOverrides.TryGetValue(rule.targetRecordId, out RuntimeRecordOverride ov))
                {
                    ov = new RuntimeRecordOverride
                    {
                        hasEventTime = target.hasEventTime,
                        eventTimeMinutes = target.eventTimeMinutes,
                        eventTimeLabel = target.eventTimeLabel,
                        sourceOrLocation = target.sourceOrLocation
                    };
                    _runtimeOverrides[rule.targetRecordId] = ov;
                }

                if (rule.setEventTime)
                {
                    ov.hasEventTime = true;
                    ov.eventTimeMinutes = rule.newEventTimeMinutes;
                    ov.eventTimeLabel = rule.newEventTimeLabel;
                }

                if (!string.IsNullOrEmpty(rule.appendSourceText))
                {
                    if (string.IsNullOrEmpty(ov.sourceOrLocation))
                        ov.sourceOrLocation = rule.appendSourceText;
                    else if (!ov.sourceOrLocation.Contains(rule.appendSourceText))
                        ov.sourceOrLocation = $"{ov.sourceOrLocation} / {rule.appendSourceText}";
                }
            }
        }

        public bool GetEffectiveHasEventTime(CaseRecordData rec)
        {
            if (rec == null) return false;
            return _runtimeOverrides.TryGetValue(rec.recordId, out RuntimeRecordOverride ov) ? ov.hasEventTime : rec.hasEventTime;
        }

        public int GetEffectiveEventTimeMinutes(CaseRecordData rec)
        {
            if (rec == null) return 0;
            return _runtimeOverrides.TryGetValue(rec.recordId, out RuntimeRecordOverride ov) ? ov.eventTimeMinutes : rec.eventTimeMinutes;
        }

        public string GetEffectiveTimeDisplay(CaseRecordData rec)
        {
            if (rec == null) return "시각 미상";
            if (_runtimeOverrides.TryGetValue(rec.recordId, out RuntimeRecordOverride ov))
            {
                if (ov.hasEventTime && !string.IsNullOrEmpty(ov.eventTimeLabel)) return ov.eventTimeLabel;
                return string.IsNullOrEmpty(ov.eventTimeLabel) ? "시각 미상" : ov.eventTimeLabel;
            }
            return rec.GetTimeDisplay();
        }

        public string GetEffectiveSource(CaseRecordData rec)
        {
            if (rec == null) return string.Empty;
            return _runtimeOverrides.TryGetValue(rec.recordId, out RuntimeRecordOverride ov) ? ov.sourceOrLocation : rec.sourceOrLocation;
        }

        public List<CaseRecordData> GetUnlockedRecordsForPart(NotebookPart part)
        {
            var result = new List<CaseRecordData>();
            if (database == null) return result;

            foreach (CaseRecordData rec in database.records)
            {
                if (rec == null) continue;
                bool acquired = IsRecordUnlocked(rec.recordId);
                if (part == NotebookPart.Evidence && acquired && rec.showInEvidenceTab)
                {
                    result.Add(rec);
                }
                else if (part == NotebookPart.Timeline && rec.showInTimelineTab &&
                         (acquired || IsRecordUnlocked(rec.timelineSourceRecordId)))
                {
                    result.Add(rec);
                }
            }

            if (part == NotebookPart.Timeline)
            {
                result.Sort((a, b) =>
                {
                    bool aHas = GetEffectiveHasEventTime(a);
                    bool bHas = GetEffectiveHasEventTime(b);
                    if (aHas != bHas) return aHas ? -1 : 1;
                    if (aHas && bHas) return GetEffectiveEventTimeMinutes(a).CompareTo(GetEffectiveEventTimeMinutes(b));
                    return string.CompareOrdinal(a.recordId, b.recordId);
                });
            }

            return result;
        }

        public List<PersonProfileData> GetPeopleForRole(PersonRoleType role)
        {
            var result = new List<PersonProfileData>();
            if (database == null) return result;
            foreach (PersonProfileData person in database.people)
            {
                if (person != null && person.roleType == role) result.Add(person);
            }
            return result;
        }

        public List<CaseRecordData> GetUnlockedRecordsForPerson(string personId)
        {
            var result = new List<CaseRecordData>();
            if (database == null || string.IsNullOrEmpty(personId)) return result;

            foreach (CaseRecordData rec in database.records)
            {
                if (rec != null && _unlockedRecordIds.Contains(rec.recordId) &&
                    rec.relatedPersonIds != null && rec.relatedPersonIds.Contains(personId))
                {
                    result.Add(rec);
                }
            }

            result.Sort((a, b) =>
            {
                bool aHas = GetEffectiveHasEventTime(a);
                bool bHas = GetEffectiveHasEventTime(b);
                if (aHas != bHas) return aHas ? -1 : 1;
                return GetEffectiveEventTimeMinutes(a).CompareTo(GetEffectiveEventTimeMinutes(b));
            });

            return result;
        }

        // ==================== UI REFRESH ====================

        public void RefreshUI()
        {
            if (partTitleText != null)
            {
                partTitleText.text = $"CASE NOTEBOOK   ·   {GetPartDisplayName(_currentPart)}";
            }
            if (_pageNumberText != null)
            {
                _pageNumberText.text = $"p. {(int)_currentPart + 1:00} / 05   ·   ← → 페이지 이동   ·   N / Esc 닫기";
            }

            RefreshGoalsAndCompareUI();
            RefreshTabButtonsVisual();
            ClearListItems();
            if (_rightActionBar != null) _rightActionBar.gameObject.SetActive(false);

            if (_currentPart == NotebookPart.Evidence)
            {
                RefreshEvidenceTab();
            }
            else if (_currentPart == NotebookPart.Suspects || _currentPart == NotebookPart.Witnesses)
            {
                RefreshPeopleTab();
            }
            else if (_currentPart == NotebookPart.Timeline)
            {
                RefreshTimelineTab();
            }
            else
            {
                RefreshDeductionsTab();
            }

            if (_detailScrollRect != null && detailBodyText != null)
            {
                bool actionVisible = _rightActionBar != null && _rightActionBar.gameObject.activeSelf;
                _detailScrollRect.viewport.offsetMin = new Vector2(42f, actionVisible ? 88f : 32f);
                detailBodyText.ForceMeshUpdate();
                foreach (var sub in detailBodyText.GetComponentsInChildren<TMP_SubMeshUI>(true))
                {
                    sub.maskable = true;
                    sub.RecalculateClipping();
                }
                detailBodyText.RecalculateClipping();
                LayoutRebuilder.ForceRebuildLayoutImmediate(detailBodyText.rectTransform);
                _detailScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void RefreshEvidenceTab()
        {
            if (portraitFrame != null) portraitFrame.SetActive(false);
            if (_leftHeaderText != null) _leftHeaderText.text = "확보된 증거 · 기록 목록";

            List<CaseRecordData> acquired = GetUnlockedRecordsForPart(NotebookPart.Evidence);
            int sel = Mathf.Clamp(_selectedIndexByPart[NotebookPart.Evidence], 0, Mathf.Max(0, acquired.Count - 1));
            _selectedIndexByPart[NotebookPart.Evidence] = sel;

            for (int i = 0; i < acquired.Count; i++)
            {
                CaseRecordData rec = acquired[i];
                string badge = GetEvidenceKindBadge(rec);
                string timeHint = GetEffectiveHasEventTime(rec) ? $"  ·  {GetEffectiveTimeDisplay(rec)}" : string.Empty;
                int idx = i;
                CreateListItem(
                    $"{badge}  {rec.title}",
                    $"{GetEffectiveSource(rec)}{timeHint}",
                    i == sel,
                    GetEvidenceAccentColor(rec),
                    () =>
                    {
                        GameAudioRouter.PlayUiClick();
                        _selectedIndexByPart[NotebookPart.Evidence] = idx;
                        RefreshUI();
                    });
            }

            // Show spoiler-free undiscovered official evidence slots (count & kind only — zero title/location/content leak!)
            int missingReq = 0, missingOpt = 0;
            if (database != null)
            {
                foreach (CaseRecordData rec in database.records)
                {
                    if (rec == null || !rec.showInEvidenceTab || IsRecordUnlocked(rec.recordId)) continue;
                    if (rec.evidenceKind == EvidenceKind.Required) missingReq++;
                    else if (rec.evidenceKind == EvidenceKind.Optional) missingOpt++;
                }
            }
            if (missingReq > 0 || missingOpt > 0)
            {
                CreateSectionDivider($"미발견 공식 단서   (필수 {missingReq}건 · 선택 {missingOpt}건)");
                int slotNum = 1;
                for (int i = 0; i < missingReq; i++)
                {
                    CreateLockedPlaceholderItem($"[미발견 · 필수 #{slotNum++:00}]  현장 조사 필요");
                }
                for (int i = 0; i < missingOpt; i++)
                {
                    CreateLockedPlaceholderItem($"[미발견 · 선택]  추가 조사 단서");
                }
            }

            if (acquired.Count > 0) ShowRecordDetail(acquired[sel]);
            else ShowEmptyDetail();
        }

        private void RefreshPeopleTab()
        {
            bool isSuspect = _currentPart == NotebookPart.Suspects;
            if (_leftHeaderText != null) _leftHeaderText.text = isSuspect ? "공식 용의자 (4명)" : "사건 증인 (3명)";

            PersonRoleType role = isSuspect ? PersonRoleType.Suspect : PersonRoleType.Witness;
            List<PersonProfileData> people = GetPeopleForRole(role);
            int sel = Mathf.Clamp(_selectedIndexByPart[_currentPart], 0, Mathf.Max(0, people.Count - 1));
            _selectedIndexByPart[_currentPart] = sel;

            for (int i = 0; i < people.Count; i++)
            {
                PersonProfileData person = people[i];
                int linkedCount = GetUnlockedRecordsForPerson(person.personId).Count;
                int idx = i;
                CreateListItem(
                    person.personName,
                    $"{person.occupationOrIdentity}   ·   확보 기록 {linkedCount}건",
                    i == sel,
                    isSuspect ? NotebookVisualSkin.InkCrimson : NotebookVisualSkin.InkSlate,
                    () =>
                    {
                        GameAudioRouter.PlayUiClick();
                        _selectedIndexByPart[_currentPart] = idx;
                        RefreshUI();
                    });
            }

            if (people.Count > 0) ShowPersonDetail(people[sel], isSuspect);
            else
            {
                if (portraitFrame != null) portraitFrame.SetActive(false);
                ShowEmptyDetail();
            }
        }

        private void RefreshTimelineTab()
        {
            if (portraitFrame != null) portraitFrame.SetActive(false);
            if (_leftHeaderText != null) _leftHeaderText.text = "2016년 11월 7일 · 사건 재구성 타임라인";

            List<CaseRecordData> records = GetUnlockedRecordsForPart(NotebookPart.Timeline);
            int sel = Mathf.Clamp(_selectedIndexByPart[NotebookPart.Timeline], 0, Mathf.Max(0, records.Count - 1));
            _selectedIndexByPart[NotebookPart.Timeline] = sel;

            for (int i = 0; i < records.Count; i++)
            {
                CaseRecordData rec = records[i];
                string timeDisp = GetEffectiveTimeDisplay(rec);
                (string tag, Color col) = ClassifyTimelineBadge(rec, timeDisp);
                int idx = i;
                CreateListItem(
                    $"[{timeDisp}]  {rec.title}",
                    $"{tag}   ·   {GetEffectiveSource(rec)}",
                    i == sel,
                    col,
                    () =>
                    {
                        GameAudioRouter.PlayUiClick();
                        _selectedIndexByPart[NotebookPart.Timeline] = idx;
                        RefreshUI();
                    });
            }

            if (records.Count > 0) ShowRecordDetail(records[sel]);
            else ShowEmptyDetail();
        }

        private void RefreshDeductionsTab()
        {
            if (portraitFrame != null) portraitFrame.SetActive(false);
            var stats = GetDeductionStats();
            if (_leftHeaderText != null)
            {
                _leftHeaderText.text = $"증거 대조 · 공식 추리 {stats.CompletedOfficial}/{stats.TotalOfficial}  (보조 {stats.CompletedAuxiliary}/{stats.TotalAuxiliary})";
            }

            var displayRules = new List<CaseComparisonRule>();
            if (database != null && database.comparisons != null)
            {
                // Order: Ready-to-compare first, then Completed official D01-D12, then Completed auxiliary
                foreach (var r in database.comparisons)
                    if (r != null && AreComparisonRequirementsMet(r) && !IsRecordUnlocked(r.resultRecordId))
                        displayRules.Add(r);
                foreach (var r in database.comparisons)
                    if (r != null && IsRecordUnlocked(r.resultRecordId) && IsOfficialDeductionRule(r))
                        displayRules.Add(r);
                foreach (var r in database.comparisons)
                    if (r != null && IsRecordUnlocked(r.resultRecordId) && !IsOfficialDeductionRule(r))
                        displayRules.Add(r);
            }

            // Build list: Ready & Completed deductions + interactive manual pair selector
            int sel = Mathf.Clamp(_selectedIndexByPart[NotebookPart.Deductions], 0, Mathf.Max(0, displayRules.Count - 1));
            _selectedIndexByPart[NotebookPart.Deductions] = sel;

            int readyCount = 0;
            for (int i = 0; i < displayRules.Count; i++)
            {
                CaseComparisonRule rule = displayRules[i];
                bool completed = IsRecordUnlocked(rule.resultRecordId);
                bool official = IsOfficialDeductionRule(rule);
                if (!completed) readyCount++;

                string idTag = official ? rule.comparisonId : "보조";
                string status = completed ? "[완료]" : "[대조 가능 · NEW]";
                Color accent = completed
                    ? (official ? NotebookVisualSkin.InkForest : NotebookVisualSkin.InkSlate)
                    : NotebookVisualSkin.InkCrimson;
                int idx = i;
                CreateListItem(
                    $"{status}  {idTag} · {rule.label}",
                    $"근거 {rule.requiredRecordIds.Count}건 확보됨",
                    i == sel,
                    accent,
                    () =>
                    {
                        GameAudioRouter.PlayUiClick();
                        _selectedIndexByPart[NotebookPart.Deductions] = idx;
                        RefreshUI();
                    });
            }

            int lockedOfficial = stats.TotalOfficial - stats.CompletedOfficial - CountReadyOfficial(displayRules);
            if (lockedOfficial > 0)
            {
                CreateSectionDivider($"미확보 공식 추리 ({lockedOfficial}건) — 추가 증거 필요");
            }

            // Interactive 2-evidence comparison selector (pick any 2 unlocked clues)
            CreateSectionDivider("직접 증거 조합 대조 (2건 선택)");
            List<CaseRecordData> evList = GetUnlockedRecordsForPart(NotebookPart.Evidence);
            foreach (CaseRecordData rec in evList)
            {
                if (rec == null || rec.recordId.StartsWith("D", StringComparison.Ordinal) || rec.recordId.StartsWith("A", StringComparison.Ordinal))
                    continue;
                bool pickedA = rec.recordId == _manualPickA;
                bool pickedB = rec.recordId == _manualPickB;
                string pickMark = pickedA ? "[선택 1] " : pickedB ? "[선택 2] " : string.Empty;
                string rid = rec.recordId;
                CreateListItem(
                    $"{pickMark}{rec.recordId} · {rec.title}",
                    GetEffectiveSource(rec),
                    pickedA || pickedB,
                    (pickedA || pickedB) ? NotebookVisualSkin.InkAmber : NotebookVisualSkin.InkMuted,
                    () =>
                    {
                        GameAudioRouter.PlayUiClick();
                        ToggleManualPick(rid);
                        RefreshUI();
                    });
            }

            // Right page: Show selected ready/completed rule OR manual comparison preview
            if (!string.IsNullOrEmpty(_manualPickA) || !string.IsNullOrEmpty(_manualPickB))
            {
                ShowManualComparisonDetail();
            }
            else if (displayRules.Count > 0)
            {
                ShowDeductionRuleDetail(displayRules[sel]);
            }
            else
            {
                if (detailTitleText != null) detailTitleText.text = "증거 대조 대기 중";
                if (detailMetaText != null) detailMetaText.text = $"공식 추리 진행: {stats.CompletedOfficial} / {stats.TotalOfficial}";
                if (detailBodyText != null)
                {
                    detailBodyText.text =
                        "연관된 단서와 진술을 확보하면 이 화면에 대조 가능한 항목이 표시됩니다.\n\n" +
                        "왼쪽 목록 하단의 '직접 증거 조합 대조'에서 확보한 기록 두 건을 선택해 대조해 볼 수도 있습니다.\n\n" +
                        "※ 공식 추리는 D01~D12 총 12종이며, 중간 보조 대조 기록은 별도로 구분됩니다.";
                }
            }
        }

        private int CountReadyOfficial(List<CaseComparisonRule> rules)
        {
            int c = 0;
            foreach (var r in rules)
                if (IsOfficialDeductionRule(r) && !IsRecordUnlocked(r.resultRecordId)) c++;
            return c;
        }

        private void ToggleManualPick(string recordId)
        {
            _manualFeedback = null;
            if (_manualPickA == recordId) { _manualPickA = _manualPickB; _manualPickB = null; return; }
            if (_manualPickB == recordId) { _manualPickB = null; return; }
            if (string.IsNullOrEmpty(_manualPickA)) _manualPickA = recordId;
            else if (string.IsNullOrEmpty(_manualPickB)) _manualPickB = recordId;
            else { _manualPickA = _manualPickB; _manualPickB = recordId; }
        }

        private void ExecuteManualPickComparison()
        {
            if (string.IsNullOrEmpty(_manualPickA) || string.IsNullOrEmpty(_manualPickB) || database == null) return;

            foreach (CaseComparisonRule rule in database.comparisons)
            {
                if (rule == null || IsRecordUnlocked(rule.resultRecordId)) continue;
                bool hasA = rule.requiredRecordIds.Contains(_manualPickA) || rule.recordIdA == _manualPickA || rule.recordIdB == _manualPickA;
                bool hasB = rule.requiredRecordIds.Contains(_manualPickB) || rule.recordIdA == _manualPickB || rule.recordIdB == _manualPickB;
                if (hasA && hasB && AreComparisonRequirementsMet(rule))
                {
                    if (TryRunComparison(rule.comparisonId))
                    {
                        _manualFeedback = $"대조 성립 — {rule.comparisonId} · {rule.label} 기록이 수첩에 추가되었습니다.";
                        _manualFeedbackPositive = true;
                        _manualPickA = null;
                        _manualPickB = null;
                        RefreshUI();
                        return;
                    }
                }
            }

            // Neutral non-spoiler feedback
            GameAudioRouter.PlayUiCancel();
            _manualFeedback = "선택한 두 기록만으로는 아직 새로운 모순이나 결론을 확정할 수 없습니다.\n관련 기록이 더 필요하거나 이미 확인된 조합일 수 있습니다.";
            _manualFeedbackPositive = false;
            RefreshUI();
        }

        private void ShowManualComparisonDetail()
        {
            CaseRecordData recA = GetRecordById(_manualPickA);
            CaseRecordData recB = GetRecordById(_manualPickB);

            if (detailTitleText != null) detailTitleText.text = "직접 증거 조합 대조";
            if (detailMetaText != null) detailMetaText.text = "확보한 두 기록의 내용과 시각을 비교하여 모순이나 연결점을 검토합니다.";

            var sb = new StringBuilder();
            sb.AppendLine("■ 선택 기록 1");
            if (recA != null)
            {
                sb.AppendLine($"  [{recA.recordId}] {recA.title}  ({GetEffectiveTimeDisplay(recA)})");
                sb.AppendLine($"  출처: {GetEffectiveSource(recA)}");
                sb.AppendLine($"  요약: {ShortSummary(recA.body, 140)}");
            }
            else sb.AppendLine("  (왼쪽 목록에서 첫 번째 기록을 선택하세요.)");

            sb.AppendLine();
            sb.AppendLine("■ 선택 기록 2");
            if (recB != null)
            {
                sb.AppendLine($"  [{recB.recordId}] {recB.title}  ({GetEffectiveTimeDisplay(recB)})");
                sb.AppendLine($"  출처: {GetEffectiveSource(recB)}");
                sb.AppendLine($"  요약: {ShortSummary(recB.body, 140)}");
            }
            else sb.AppendLine("  (왼쪽 목록에서 두 번째 기록을 선택하세요.)");

            if (!string.IsNullOrEmpty(_manualFeedback))
            {
                sb.AppendLine();
                sb.AppendLine(_manualFeedbackPositive ? "── 대조 결과 ──" : "── 검토 메모 ──");
                sb.AppendLine(_manualFeedback);
            }

            if (detailBodyText != null) detailBodyText.text = sb.ToString().TrimEnd();

            if (_rightActionBar != null && _executeDeductionBtn != null)
            {
                _rightActionBar.gameObject.SetActive(true);
                bool canRun = recA != null && recB != null;
                _executeDeductionBtn.interactable = canRun;
                _executeDeductionBtn.onClick.RemoveAllListeners();
                _executeDeductionBtn.onClick.AddListener(ExecuteManualPickComparison);
                if (_executeDeductionBtnText != null)
                {
                    _executeDeductionBtnText.text = canRun ? "선택한 두 기록 대조 실행" : "기록 2건을 선택하세요";
                }
            }
        }

        private void ShowDeductionRuleDetail(CaseComparisonRule rule)
        {
            bool completed = IsRecordUnlocked(rule.resultRecordId);
            bool official = IsOfficialDeductionRule(rule);
            CaseRecordData resultRec = GetRecordById(rule.resultRecordId);

            if (detailTitleText != null)
            {
                string tag = official ? rule.comparisonId : "보조 대조";
                detailTitleText.text = $"{tag}   ·   {rule.label}";
            }
            if (detailMetaText != null)
            {
                string status = completed ? "대조 완료" : "대조 가능 — 근거 확보됨";
                string kind = official ? "공식 추리 (D01~D12)" : "중간 보조 대조";
                detailMetaText.text = $"{kind}   |   상태: {status}";
            }

            var sb = new StringBuilder();
            sb.AppendLine("■ 대조 근거 기록");
            foreach (string id in rule.requiredRecordIds)
            {
                CaseRecordData r = GetRecordById(id);
                if (r != null && IsRecordUnlocked(id))
                {
                    sb.AppendLine($"  • [{r.recordId}] {r.title} ({GetEffectiveTimeDisplay(r)})");
                    sb.AppendLine($"    {ShortSummary(r.body, 96)}");
                }
            }
            if (rule.optionalRecordIds != null)
            {
                foreach (string id in rule.optionalRecordIds)
                {
                    CaseRecordData r = GetRecordById(id);
                    if (r != null && IsRecordUnlocked(id))
                    {
                        sb.AppendLine($"  • [선택 근거 {r.recordId}] {r.title}");
                    }
                }
            }

            sb.AppendLine();
            if (completed && resultRec != null)
            {
                sb.AppendLine("■ 도출된 추리 결론");
                sb.AppendLine(resultRec.body);
                if (resultRec.relatedPersonIds != null && resultRec.relatedPersonIds.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine($"■ 관련 인물: {FormatPersonNames(resultRec.relatedPersonIds)}");
                }
            }
            else
            {
                sb.AppendLine("■ 대조 대기");
                sb.AppendLine("위 근거 기록이 모두 확보되었습니다. 아래 버튼을 눌러 증거를 대조하고 결론을 수첩에 기록할 수 있습니다.");
            }

            if (detailBodyText != null) detailBodyText.text = sb.ToString().TrimEnd();

            if (_rightActionBar != null && _executeDeductionBtn != null)
            {
                _rightActionBar.gameObject.SetActive(!completed);
                if (!completed)
                {
                    _executeDeductionBtn.interactable = true;
                    _executeDeductionBtn.onClick.RemoveAllListeners();
                    string cid = rule.comparisonId;
                    _executeDeductionBtn.onClick.AddListener(() =>
                    {
                        if (TryRunComparison(cid)) RefreshUI();
                    });
                    if (_executeDeductionBtnText != null)
                    {
                        _executeDeductionBtnText.text = $"증거 대조 실행  ·  {rule.label}";
                    }
                }
            }
        }

        private void RefreshGoalsAndCompareUI()
        {
            if (finalReportButton != null)
                finalReportButton.gameObject.SetActive(finale != null && finale.CanFileReport);

            if (goalsSummaryText != null && database != null)
            {
                int reqFound = 0, reqTotal = 0, optFound = 0, optTotal = 0;
                foreach (CaseRecordData record in database.records)
                {
                    if (record == null) continue;
                    if (record.evidenceKind == EvidenceKind.Required)
                    {
                        reqTotal++;
                        if (IsRecordUnlocked(record.recordId)) reqFound++;
                    }
                    else if (record.evidenceKind == EvidenceKind.Optional)
                    {
                        optTotal++;
                        if (IsRecordUnlocked(record.recordId)) optFound++;
                    }
                }

                var dStats = GetDeductionStats();
                CaseGoalData next = database.goals.Find(g => g != null && g.availableByDefault && !IsGoalCompleted(g.goalId));
                CaseGoalData lead = database.goals.Find(g => g != null && !g.availableByDefault && IsGoalUnlocked(g.goalId));
                string leadStatus = lead == null ? string.Empty : $"  |  {(IsGoalCompleted(lead.goalId) ? "[완료] " : "[추적] ")}{lead.title}";
                string guidance = next?.title ?? (finale != null && finale.CanFileReport
                    ? "최종 보고서 작성 가능 · R 또는 1층 프런트"
                    : "현장 조사 완료");
                goalsSummaryText.text =
                    $"필수 단서 {reqFound}/{reqTotal}  ·  선택 단서 {optFound}/{optTotal}  ·  공식 추리 {dStats.CompletedOfficial}/{dStats.TotalOfficial}\n" +
                    $"현재 목표: {guidance}{leadStatus}";
            }

            if (compareButton != null)
            {
                List<CaseComparisonRule> available = GetAvailableComparisons();
                compareButton.gameObject.SetActive(available.Count > 0);
                if (available.Count > 0 && compareButtonText != null)
                {
                    compareButtonText.text = available.Count > 1
                        ? $"증거 대조 가능 ({available.Count}건)"
                        : $"증거 대조: {available[0].label}";
                }
            }
        }

        private void ShowRecordDetail(CaseRecordData rec)
        {
            if (detailTitleText != null)
            {
                string idPrefix = !string.IsNullOrEmpty(rec.recordId) && (rec.recordId.StartsWith("E") || rec.recordId.StartsWith("D"))
                    ? $"[{rec.recordId}]  "
                    : string.Empty;
                detailTitleText.text = $"{idPrefix}{rec.title}";
            }

            string timeDisplay = GetEffectiveTimeDisplay(rec);
            string sourceDisplay = GetEffectiveSource(rec);
            string peopleDisplay = FormatPersonNames(rec.relatedPersonIds);

            if (detailMetaText != null)
            {
                var meta = new StringBuilder();
                meta.Append($"분류: {GetEvidenceKindDisplay(rec)}   |   근거: {rec.GetBasisLabel()}");
                if (GetEffectiveHasEventTime(rec) || _currentPart == NotebookPart.Timeline)
                {
                    meta.Append($"   |   시각: {timeDisplay}");
                }
                if (!string.IsNullOrEmpty(sourceDisplay))
                {
                    meta.Append($"\n발견 장소·출처: {sourceDisplay}");
                }
                if (!string.IsNullOrEmpty(peopleDisplay))
                {
                    meta.Append($"   |   관련 인물: {peopleDisplay}");
                }
                detailMetaText.text = meta.ToString();
            }

            if (detailBodyText != null)
            {
                var body = new StringBuilder(rec.body ?? string.Empty);
                CaseComparisonRule comparison = database != null
                    ? database.comparisons.Find(rule => rule?.resultRecordId == rec.recordId)
                    : null;
                if (comparison != null)
                {
                    body.AppendLine();
                    body.AppendLine();
                    body.AppendLine("── 대조에 사용된 근거 ──");
                    foreach (string id in comparison.requiredRecordIds)
                    {
                        CaseRecordData r = GetRecordById(id);
                        if (r != null && IsRecordUnlocked(id)) body.AppendLine($"• [{id}] {r.title}");
                    }
                    foreach (string id in comparison.optionalRecordIds)
                    {
                        CaseRecordData r = GetRecordById(id);
                        if (r != null && IsRecordUnlocked(id)) body.AppendLine($"• [선택 {id}] {r.title}");
                    }
                }
                detailBodyText.text = body.ToString().TrimEnd();
            }
        }

        private void ShowPersonDetail(PersonProfileData person, bool isSuspect)
        {
            if (portraitFrame != null) portraitFrame.SetActive(true);
            if (portraitImage != null)
            {
                portraitImage.sprite = person.portraitSprite != null
                    ? person.portraitSprite
                    : NotebookVisualSkin.GetPortraitSilhouette(isSuspect);
                portraitImage.enabled = true;
                portraitImage.color = Color.white;
            }

            if (detailTitleText != null)
            {
                string roleLabel = isSuspect ? "용의자" : "증인";
                detailTitleText.text = $"{person.personName}   ({roleLabel})";
            }
            if (detailMetaText != null)
            {
                detailMetaText.text = string.IsNullOrEmpty(person.initialRelation)
                    ? $"직책·신분: {person.occupationOrIdentity}"
                    : $"직책·신분: {person.occupationOrIdentity}\n초기 사건 관계: {person.initialRelation}";
            }

            var sb = new StringBuilder();
            List<CaseRecordData> linked = GetUnlockedRecordsForPerson(person.personId);

            var testimonies = new List<CaseRecordData>();
            var records = new List<CaseRecordData>();
            var deductions = new List<CaseRecordData>();

            foreach (CaseRecordData rec in linked)
            {
                if (rec.recordId.StartsWith("D", StringComparison.Ordinal)) deductions.Add(rec);
                else if (rec.basisType == EvidenceBasisType.Testimony) testimonies.Add(rec);
                else records.Add(rec);
            }

            if (testimonies.Count > 0)
            {
                sb.AppendLine("■ 확보된 진술");
                foreach (CaseRecordData rec in testimonies)
                {
                    sb.AppendLine($"• [{rec.recordId}] {rec.title} ({GetEffectiveTimeDisplay(rec)})");
                    sb.AppendLine($"  {rec.body}");
                    sb.AppendLine($"  출처: {GetEffectiveSource(rec)}");
                    sb.AppendLine();
                }
            }

            if (records.Count > 0)
            {
                sb.AppendLine("■ 관련 증거 및 확인된 행적");
                foreach (CaseRecordData rec in records)
                {
                    sb.AppendLine($"• [{rec.recordId}] {rec.title} ({GetEffectiveTimeDisplay(rec)} · {rec.GetBasisLabel()})");
                    sb.AppendLine($"  {rec.body}");
                    sb.AppendLine($"  출처: {GetEffectiveSource(rec)}");
                    sb.AppendLine();
                }
            }

            if (deductions.Count > 0)
            {
                sb.AppendLine("■ 증거 대조로 밝혀진 알리바이 · 모순");
                foreach (CaseRecordData rec in deductions)
                {
                    sb.AppendLine($"• [{rec.recordId}] {rec.title}");
                    sb.AppendLine($"  {rec.body}");
                    sb.AppendLine();
                }
            }

            if (linked.Count == 0)
            {
                sb.AppendLine("아직 이 인물과 직접 연결된 현장 기록이나 진술을 확보하지 못했습니다.");
            }

            if (detailBodyText != null) detailBodyText.text = sb.ToString().TrimEnd();
        }

        private void ShowEmptyDetail()
        {
            if (detailTitleText != null) detailTitleText.text = "기록 없음";
            if (detailMetaText != null) detailMetaText.text = string.Empty;
            if (detailBodyText != null) detailBodyText.text = string.Empty;
        }

        // ==================== DETECTIVE BOOK SKIN BUILDER ====================

        private void BuildDetectiveBookSkin()
        {
            if (_bookSkinBuilt || panelRoot == null) return;
            _bookSkinBuilt = true;

            TMP_FontAsset font = fontAsset != null ? fontAsset : (detailBodyText != null ? detailBodyText.font : null);

            // Full-screen dark scrim on panelRoot
            var rootRt = panelRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            var rootImg = panelRoot.GetComponent<Image>();
            if (rootImg == null) rootImg = panelRoot.AddComponent<Image>();
            rootImg.sprite = NotebookVisualSkin.SolidSprite;
            rootImg.color = new Color32(8, 9, 12, 212);

            // Hide legacy child panels so we re-mount serialized controls cleanly inside the leather book
            for (int i = 0; i < rootRt.childCount; i++)
            {
                rootRt.GetChild(i).gameObject.SetActive(false);
            }

            // Leather book cover (1460 x 880 centered)
            var bookGo = new GameObject("LeatherCasebook", typeof(RectTransform), typeof(Image));
            var bookRt = (RectTransform)bookGo.transform;
            bookRt.SetParent(rootRt, false);
            bookRt.anchorMin = bookRt.anchorMax = bookRt.pivot = new Vector2(0.5f, 0.5f);
            bookRt.anchoredPosition = Vector2.zero;
            bookRt.sizeDelta = new Vector2(1460f, 880f);
            var bookImg = bookGo.GetComponent<Image>();
            bookImg.sprite = NotebookVisualSkin.SolidSprite;
            bookImg.color = NotebookVisualSkin.LeatherDark;

            // Brass outer frame + stitched inner leather rim
            AddRectPanel(bookRt, "BrassRimTop", 0, 0, 1460, 4, NotebookVisualSkin.Brass);
            AddRectPanel(bookRt, "BrassRimBot", 0, 876, 1460, 4, NotebookVisualSkin.Brass);
            AddRectPanel(bookRt, "InnerLeather", 14, 14, 1432, 852, NotebookVisualSkin.LeatherEdge);

            // Top leather header strip (tabs + progress + action buttons)
            AddRectPanel(bookRt, "HeaderBand", 20, 20, 1420, 122, new Color32(27, 21, 17, 255));
            AddRectPanel(bookRt, "HeaderRule", 20, 141, 1420, 2, NotebookVisualSkin.BrassMuted);

            // Title & goals inside leather header
            if (partTitleText != null)
            {
                var rt = partTitleText.rectTransform;
                rt.SetParent(bookRt, false);
                SetTopLeft(rt, 42, 28, 520, 32);
                partTitleText.fontSize = 18f;
                partTitleText.fontStyle = FontStyles.Bold;
                partTitleText.color = NotebookVisualSkin.Brass;
                partTitleText.alignment = TextAlignmentOptions.MidlineLeft;
                partTitleText.gameObject.SetActive(true);
            }

            if (goalsSummaryText != null)
            {
                var rt = goalsSummaryText.rectTransform;
                rt.SetParent(bookRt, false);
                SetTopLeft(rt, 580, 24, 590, 52);
                goalsSummaryText.fontSize = 15.5f;
                goalsSummaryText.color = NotebookVisualSkin.Ivory;
                goalsSummaryText.alignment = TextAlignmentOptions.MidlineRight;
                goalsSummaryText.gameObject.SetActive(true);
            }

            // Re-mount Compare & Report buttons in header top-right
            if (compareButton != null)
            {
                var rt = (RectTransform)compareButton.transform;
                rt.SetParent(bookRt, false);
                SetTopLeft(rt, 1188, 28, 232, 42);
                var img = compareButton.GetComponent<Image>();
                if (img != null) { img.sprite = NotebookVisualSkin.SolidSprite; img.color = NotebookVisualSkin.InkCrimson; }
                if (compareButtonText != null)
                {
                    compareButtonText.fontSize = 15.5f;
                    compareButtonText.fontStyle = FontStyles.Bold;
                    compareButtonText.color = NotebookVisualSkin.Ivory;
                }
            }

            if (finalReportButton != null)
            {
                var rt = (RectTransform)finalReportButton.transform;
                rt.SetParent(bookRt, false);
                SetTopLeft(rt, 1188, 82, 232, 46);
                var img = finalReportButton.GetComponent<Image>();
                if (img != null) { img.sprite = NotebookVisualSkin.SolidSprite; img.color = NotebookVisualSkin.Brass; }
                var lbl = finalReportButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (lbl != null)
                {
                    lbl.text = "최종 보고서 작성 (R)";
                    lbl.fontSize = 16f;
                    lbl.fontStyle = FontStyles.Bold;
                    lbl.color = NotebookVisualSkin.InkDark;
                }
            }

            // 5 Bookmark Tabs across bottom of header band
            string[] tabLabels = { "01 증거·단서", "02 용의자", "03 증인", "04 사건 타임라인", "05 증거 대조" };
            _bookTabButtons = new Button[5];
            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                var tabGo = new GameObject($"BookTab_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
                var trt = (RectTransform)tabGo.transform;
                trt.SetParent(bookRt, false);
                SetTopLeft(trt, 42 + i * 218, 86, 208, 48);

                var img = tabGo.GetComponent<Image>();
                img.sprite = NotebookVisualSkin.SolidSprite;
                var btn = tabGo.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => SelectPart((NotebookPart)idx));

                var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
                var lrt = (RectTransform)txtGo.transform;
                lrt.SetParent(trt, false);
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = lrt.offsetMax = Vector2.zero;
                var tmp = txtGo.GetComponent<TextMeshProUGUI>();
                if (font != null) tmp.font = font;
                tmp.text = tabLabels[i];
                tmp.fontSize = 17f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;

                _bookTabButtons[i] = btn;
            }

            // Twin aged parchment pages (Left Index Page + Right Dossier Page)
            var leftPage = AddPaperPanel(bookRt, "LeftPage", 24, 150, 566, 672, NotebookVisualSkin.PaperLeft);
            var rightPage = AddPaperPanel(bookRt, "RightPage", 590, 150, 846, 672, NotebookVisualSkin.PaperRight);

            // Center book-spine gutter shadow
            var spineGo = new GameObject("SpineShadow", typeof(RectTransform), typeof(Image));
            var spineRt = (RectTransform)spineGo.transform;
            spineRt.SetParent(bookRt, false);
            SetTopLeft(spineRt, 566, 150, 48, 672);
            var spineImg = spineGo.GetComponent<Image>();
            spineImg.sprite = NotebookVisualSkin.SpineShadowSprite;
            spineImg.color = Color.white;
            spineImg.raycastTarget = false;

            // Left page header
            _leftHeaderText = AddText(leftPage.rectTransform, "LeftHeader", "목록", 26, 18, 514, 30, 17f, NotebookVisualSkin.InkMuted, font, FontStyles.Bold);
            AddRectPanel(leftPage.rectTransform, "LeftRule", 26, 52, 514, 1.5f, NotebookVisualSkin.PaperRule);

            // Mount listScroll inside LeftPage
            _listScrollRect = listContent != null ? listContent.GetComponentInParent<ScrollRect>(true) : null;
            if (_listScrollRect != null)
            {
                var lrt = (RectTransform)_listScrollRect.transform;
                lrt.SetParent(leftPage.rectTransform, false);
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(20f, 18f);
                lrt.offsetMax = new Vector2(-24f, -64f);
                var bg = _listScrollRect.GetComponent<Image>();
                if (bg != null) bg.color = Color.clear;
                _listScrollRect.gameObject.SetActive(true);

                var vlg = listContent.GetComponent<VerticalLayoutGroup>();
                if (vlg != null)
                {
                    vlg.spacing = 6f;
                    vlg.padding = new RectOffset(2, 2, 2, 8);
                }
            }

            // Right page: Portrait Frame + Title + Meta + Divider + Scrollable Body + Action Bar
            if (portraitFrame != null)
            {
                var prt = (RectTransform)portraitFrame.transform;
                prt.SetParent(rightPage.rectTransform, false);
                SetTopLeft(prt, 674, 24, 134, 158);
                var pbg = portraitFrame.GetComponent<Image>();
                if (pbg != null) { pbg.sprite = NotebookVisualSkin.SolidSprite; pbg.color = NotebookVisualSkin.LeatherEdge; }
                if (portraitImage != null)
                {
                    var irt = portraitImage.rectTransform;
                    irt.anchorMin = Vector2.zero;
                    irt.anchorMax = Vector2.one;
                    irt.offsetMin = new Vector2(5f, 5f);
                    irt.offsetMax = new Vector2(-5f, -5f);
                }
            }

            if (detailTitleText != null)
            {
                var rt = detailTitleText.rectTransform;
                rt.SetParent(rightPage.rectTransform, false);
                SetTopLeft(rt, 42, 24, 616, 46);
                detailTitleText.fontSize = 27f;
                detailTitleText.fontStyle = FontStyles.Bold;
                detailTitleText.color = NotebookVisualSkin.InkDark;
                detailTitleText.alignment = TextAlignmentOptions.MidlineLeft;
                detailTitleText.enableAutoSizing = true;
                detailTitleText.fontSizeMin = 20f;
                detailTitleText.fontSizeMax = 27f;
                detailTitleText.gameObject.SetActive(true);
            }

            if (detailMetaText != null)
            {
                var rt = detailMetaText.rectTransform;
                rt.SetParent(rightPage.rectTransform, false);
                SetTopLeft(rt, 42, 74, 616, 56);
                detailMetaText.fontSize = 15.5f;
                detailMetaText.color = NotebookVisualSkin.InkMuted;
                detailMetaText.alignment = TextAlignmentOptions.TopLeft;
                detailMetaText.gameObject.SetActive(true);
            }

            AddRectPanel(rightPage.rectTransform, "RightRule", 42, 138, 616, 1.5f, NotebookVisualSkin.PaperRule);

            // Clean scrollable body container on RightPage
            var bodyViewportGo = new GameObject("DossierBodyScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            var bvRt = (RectTransform)bodyViewportGo.transform;
            bvRt.SetParent(rightPage.rectTransform, false);
            bvRt.anchorMin = Vector2.zero;
            bvRt.anchorMax = Vector2.one;
            bvRt.offsetMin = new Vector2(42f, 84f);
            bvRt.offsetMax = new Vector2(-42f, -154f);
            bodyViewportGo.GetComponent<Image>().color = Color.clear;

            if (detailBodyText != null)
            {
                var rt = detailBodyText.rectTransform;
                rt.SetParent(bvRt, false);
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = Vector2.zero;
                detailBodyText.fontSize = 18.5f;
                detailBodyText.lineSpacing = 11f;
                detailBodyText.color = NotebookVisualSkin.InkDark;
                detailBodyText.alignment = TextAlignmentOptions.TopLeft;
                detailBodyText.enableAutoSizing = false;
                detailBodyText.overflowMode = TextOverflowModes.Overflow;
                detailBodyText.textWrappingMode = TextWrappingModes.Normal;
                detailBodyText.gameObject.SetActive(true);

                var fitter = detailBodyText.GetComponent<ContentSizeFitter>();
                if (fitter == null) fitter = detailBodyText.gameObject.AddComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                _detailScrollRect = bodyViewportGo.GetComponent<ScrollRect>();
                _detailScrollRect.viewport = bvRt;
                _detailScrollRect.content = rt;
                _detailScrollRect.horizontal = false;
                _detailScrollRect.movementType = ScrollRect.MovementType.Clamped;
                _detailScrollRect.scrollSensitivity = 36f;
            }

            // Right page bottom action bar (used by Deductions tab)
            var actGo = new GameObject("RightActionBar", typeof(RectTransform));
            _rightActionBar = (RectTransform)actGo.transform;
            _rightActionBar.SetParent(rightPage.rectTransform, false);
            SetTopLeft(_rightActionBar, 42, 600, 762, 54);

            var btnGo = new GameObject("BtnExecuteDeduction", typeof(RectTransform), typeof(Image), typeof(Button));
            var brt = (RectTransform)btnGo.transform;
            brt.SetParent(_rightActionBar, false);
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            var bimg = btnGo.GetComponent<Image>();
            bimg.sprite = NotebookVisualSkin.SolidSprite;
            bimg.color = NotebookVisualSkin.InkCrimson;
            _executeDeductionBtn = btnGo.GetComponent<Button>();
            _executeDeductionBtn.targetGraphic = bimg;

            _executeDeductionBtnText = AddText(brt, "Label", "증거 대조 실행", 0, 0, 762, 54, 18.5f, NotebookVisualSkin.Ivory, font, FontStyles.Bold);
            _executeDeductionBtnText.alignment = TextAlignmentOptions.Center;
            _rightActionBar.gameObject.SetActive(false);

            // Bottom leather footer with page number & controls
            _pageNumberText = AddText(bookRt, "PageFooter", "p. 01 / 05", 42, 830, 1376, 30, 15.5f, NotebookVisualSkin.BrassMuted, font, FontStyles.Normal);
            _pageNumberText.alignment = TextAlignmentOptions.MidlineRight;
        }

        private void RefreshTabButtonsVisual()
        {
            if (_bookTabButtons == null) return;
            for (int i = 0; i < _bookTabButtons.Length; i++)
            {
                if (_bookTabButtons[i] == null) continue;
                bool active = i == (int)_currentPart;
                var img = _bookTabButtons[i].GetComponent<Image>();
                var lbl = _bookTabButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                if (img != null)
                {
                    img.color = active ? NotebookVisualSkin.PaperLeft : new Color32(46, 37, 30, 255);
                }
                if (lbl != null)
                {
                    lbl.color = active ? NotebookVisualSkin.InkDark : NotebookVisualSkin.Ivory;
                }
            }
        }

        private void ClearListItems()
        {
            if (listContent == null) return;
            for (int i = listContent.childCount - 1; i >= 0; i--)
            {
                GameObject item = listContent.GetChild(i).gameObject;
                item.SetActive(false);
                Destroy(item);
            }
        }

        private void CreateListItem(string title, string subtitle, bool selected, Color accentColor, UnityEngine.Events.UnityAction onClick)
        {
            if (listContent == null) return;

            var itemGo = new GameObject("ListItem", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            itemGo.transform.SetParent(listContent, false);

            var le = itemGo.GetComponent<LayoutElement>();
            le.minHeight = 62f;
            le.preferredHeight = 64f;

            var bg = itemGo.GetComponent<Image>();
            bg.sprite = NotebookVisualSkin.SolidSprite;
            bg.color = selected ? NotebookVisualSkin.PaperSelected : NotebookVisualSkin.PaperCard;

            // Left color-coded category bar
            var barGo = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
            var brt = (RectTransform)barGo.transform;
            brt.SetParent(itemGo.transform, false);
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(0f, 1f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.sizeDelta = new Vector2(selected ? 6f : 4f, 0f);
            var barImg = barGo.GetComponent<Image>();
            barImg.sprite = NotebookVisualSkin.SolidSprite;
            barImg.color = accentColor;
            barImg.raycastTarget = false;

            var btn = itemGo.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(onClick);

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            var trt = (RectTransform)titleGo.transform;
            trt.SetParent(itemGo.transform, false);
            trt.anchorMin = new Vector2(0f, 0.45f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(16f, 0f);
            trt.offsetMax = new Vector2(-12f, -4f);
            var tTmp = titleGo.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) tTmp.font = fontAsset;
            tTmp.text = title;
            tTmp.fontSize = 16.5f;
            tTmp.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
            tTmp.color = NotebookVisualSkin.InkDark;
            tTmp.alignment = TextAlignmentOptions.MidlineLeft;
            tTmp.enableAutoSizing = true;
            tTmp.fontSizeMin = 13.5f;
            tTmp.fontSizeMax = 16.5f;
            tTmp.raycastTarget = false;

            var subGo = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            var srt = (RectTransform)subGo.transform;
            srt.SetParent(itemGo.transform, false);
            srt.anchorMin = new Vector2(0f, 0f);
            srt.anchorMax = new Vector2(1f, 0.48f);
            srt.offsetMin = new Vector2(16f, 4f);
            srt.offsetMax = new Vector2(-12f, 0f);
            var sTmp = subGo.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) sTmp.font = fontAsset;
            sTmp.text = subtitle ?? string.Empty;
            sTmp.fontSize = 13.5f;
            sTmp.color = NotebookVisualSkin.InkMuted;
            sTmp.alignment = TextAlignmentOptions.MidlineLeft;
            sTmp.raycastTarget = false;
        }

        private void CreateSectionDivider(string label)
        {
            if (listContent == null) return;
            var go = new GameObject("SectionDivider", typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(listContent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = 32f;
            le.preferredHeight = 34f;

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var trt = (RectTransform)txtGo.transform;
            trt.SetParent(go.transform, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8f, 4f);
            trt.offsetMax = new Vector2(-8f, 0f);
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) tmp.font = fontAsset;
            tmp.text = $"── {label} ──";
            tmp.fontSize = 14f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = NotebookVisualSkin.InkMuted;
            tmp.alignment = TextAlignmentOptions.BottomLeft;
            tmp.raycastTarget = false;
        }

        private void CreateLockedPlaceholderItem(string label)
        {
            if (listContent == null) return;
            var go = new GameObject("LockedSlot", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            go.transform.SetParent(listContent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = 38f;
            le.preferredHeight = 40f;
            var img = go.GetComponent<Image>();
            img.sprite = NotebookVisualSkin.SolidSprite;
            img.color = new Color32(218, 210, 194, 175);
            img.raycastTarget = false;

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var trt = (RectTransform)txtGo.transform;
            trt.SetParent(go.transform, false);
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(14f, 0f);
            trt.offsetMax = new Vector2(-12f, 0f);
            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (fontAsset != null) tmp.font = fontAsset;
            tmp.text = label;
            tmp.fontSize = 14.5f;
            tmp.fontStyle = FontStyles.Italic;
            tmp.color = NotebookVisualSkin.InkMuted;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;
        }

        // ==================== FORMATTING HELPERS ====================

        private static string GetEvidenceKindBadge(CaseRecordData record)
        {
            if (record.recordId != null && record.recordId.StartsWith("D", StringComparison.Ordinal)) return $"[{record.recordId} 추리]";
            return record.evidenceKind switch
            {
                EvidenceKind.Required => $"[{record.recordId} 필수]",
                EvidenceKind.Optional => $"[{record.recordId} 선택]",
                _ => "[보조]"
            };
        }

        private static string GetEvidenceKindDisplay(CaseRecordData record)
        {
            if (record.recordId != null && record.recordId.StartsWith("D", StringComparison.Ordinal)) return "공식 추리 결론";
            return record.evidenceKind switch
            {
                EvidenceKind.Required => "필수 증거",
                EvidenceKind.Optional => "선택 증거",
                _ => "보조 기록"
            };
        }

        private static Color GetEvidenceAccentColor(CaseRecordData record)
        {
            if (record.recordId != null && record.recordId.StartsWith("D", StringComparison.Ordinal)) return NotebookVisualSkin.InkCrimson;
            return record.evidenceKind switch
            {
                EvidenceKind.Required => NotebookVisualSkin.InkForest,
                EvidenceKind.Optional => NotebookVisualSkin.InkAmber,
                _ => NotebookVisualSkin.InkSlate
            };
        }

        private static (string tag, Color color) ClassifyTimelineBadge(CaseRecordData rec, string timeDisp)
        {
            if (rec.recordId != null && rec.recordId.StartsWith("D", StringComparison.Ordinal))
                return ("대조·모순 규명", NotebookVisualSkin.InkCrimson);
            if (!rec.hasEventTime || timeDisp == "시각 미상")
                return ("미확인 시각", NotebookVisualSkin.InkMuted);
            if (rec.basisType == EvidenceBasisType.Estimate || timeDisp.Contains("경") || timeDisp.Contains("~"))
                return (rec.basisType == EvidenceBasisType.Testimony ? "증언 (시간 범위)" : "추정·범위", NotebookVisualSkin.InkAmber);
            if (rec.basisType == EvidenceBasisType.Testimony)
                return ("증인 진술", NotebookVisualSkin.InkSlate);
            return ("확정 기록", NotebookVisualSkin.InkForest);
        }

        private string FormatPersonNames(List<string> personIds)
        {
            if (personIds == null || personIds.Count == 0) return string.Empty;
            var names = new List<string>();
            foreach (string pid in personIds)
            {
                if (_peopleById.TryGetValue(pid, out PersonProfileData p) && p != null)
                    names.Add(p.personName);
            }
            return string.Join(", ", names);
        }

        private static string ShortSummary(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            string flat = text.Replace("\r", " ").Replace("\n", " ").Trim();
            return flat.Length <= maxChars ? flat : flat.Substring(0, maxChars) + "…";
        }

        private static void SetTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static Image AddRectPanel(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            SetTopLeft(rt, x, y, w, h);
            var img = go.GetComponent<Image>();
            img.sprite = NotebookVisualSkin.SolidSprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image AddPaperPanel(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            SetTopLeft(rt, x, y, w, h);
            var img = go.GetComponent<Image>();
            img.sprite = NotebookVisualSkin.PaperGrainSprite;
            img.type = Image.Type.Tiled;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static TextMeshProUGUI AddText(RectTransform parent, string name, string value, float x, float y, float w, float h,
            float size, Color color, TMP_FontAsset font, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            SetTopLeft(rt, x, y, w, h);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = value;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static string GetPartDisplayName(NotebookPart part)
        {
            return part switch
            {
                NotebookPart.Evidence => "증거·단서",
                NotebookPart.Suspects => "용의자",
                NotebookPart.Witnesses => "증인",
                NotebookPart.Timeline => "사건 재구성 타임라인",
                NotebookPart.Deductions => "증거 대조",
                _ => "사건 수첩"
            };
        }
    }
}
