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
        Timeline = 3
    }

    /// <summary>
    /// Controls the Case Notebook UI, input blocking, tab navigation, and clue unlocking.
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
        private readonly Dictionary<string, CaseGoalData> _goalsById = new Dictionary<string, CaseGoalData>();
        private readonly Dictionary<string, RuntimeRecordOverride> _runtimeOverrides = new Dictionary<string, RuntimeRecordOverride>();
        private readonly Dictionary<NotebookPart, int> _selectedIndexByPart = new Dictionary<NotebookPart, int>
        {
            { NotebookPart.Evidence, 0 },
            { NotebookPart.Suspects, 0 },
            { NotebookPart.Witnesses, 0 },
            { NotebookPart.Timeline, 0 }
        };

        private bool _isOpen;
        private int _closedFrame = -1;
        private NotebookPart _currentPart = NotebookPart.Evidence;
        private CursorLockMode _previousCursorLockMode = CursorLockMode.Locked;
        private bool _previousCursorVisible;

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
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<FirstPersonController>();
            }
            if (elevatorManager == null)
            {
                elevatorManager = FindFirstObjectByType<ElevatorManager>();
            }
            if (documentViewer == null)
            {
                documentViewer = FindFirstObjectByType<DocumentViewerController>();
            }

            InitializeDatabase();

            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    if (tabButtons[i] == null) continue;
                    int index = i;
                    tabButtons[i].onClick.AddListener(() => SelectPart((NotebookPart)index));
                }
            }

            if (compareButton != null)
            {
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
            _goalsById.Clear();
            _runtimeOverrides.Clear();

            if (database == null)
            {
                return;
            }

            foreach (CaseRecordData rec in database.records)
            {
                if (rec == null || string.IsNullOrEmpty(rec.recordId))
                {
                    continue;
                }
                _recordsById[rec.recordId] = rec;
                if (rec.unlockedByDefault && !rec.requiresSafeOpening &&
                    string.IsNullOrEmpty(rec.timelineSourceRecordId))
                {
                    _unlockedRecordIds.Add(rec.recordId);
                }
            }

            foreach (CaseGoalData goal in database.goals)
            {
                if (goal == null || string.IsNullOrEmpty(goal.goalId))
                {
                    continue;
                }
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
            if (kb == null)
            {
                return;
            }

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
            if (_isOpen || (finale != null && finale.BlocksInput))
            {
                return false;
            }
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
            if (playerController != null)
            {
                playerController.SetNotebookOpen(true);
            }
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            RefreshUI();
            return true;
        }

        public void CloseNotebook()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            _closedFrame = Time.frameCount;
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
            if (playerController != null)
            {
                playerController.SetNotebookOpen(false);
            }

            Cursor.lockState = _previousCursorLockMode;
            Cursor.visible = _previousCursorVisible;
        }

        public void StepPart(int delta)
        {
            int next = Mathf.Clamp((int)_currentPart + delta, 0, 3);
            SelectPart((NotebookPart)next);
        }

        public void SelectPart(NotebookPart part)
        {
            _currentPart = part;
            if (_isOpen)
            {
                RefreshUI();
            }
        }

        public bool IsRecordUnlocked(string recordId)
        {
            return !string.IsNullOrEmpty(recordId) && _unlockedRecordIds.Contains(recordId);
        }

        public CaseRecordData GetRecordById(string recordId)
        {
            if (string.IsNullOrEmpty(recordId))
            {
                return null;
            }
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
            if (!_unlockedRecordIds.Add(recordId))
            {
                return false;
            }

            ApplyEnrichmentsForTrigger(recordId);

            if (_isOpen)
            {
                RefreshUI();
            }
            return true;
        }

        public bool IsGoalUnlocked(string goalId)
        {
            return !string.IsNullOrEmpty(goalId) && _unlockedGoalIds.Contains(goalId);
        }

        public bool IsGoalCompleted(string goalId)
        {
            if (!IsGoalUnlocked(goalId) || !_goalsById.TryGetValue(goalId, out CaseGoalData goal) || goal == null)
            {
                return false;
            }
            if (goal.completionRecordIds == null || goal.completionRecordIds.Count == 0)
            {
                return false;
            }
            foreach (string reqId in goal.completionRecordIds)
            {
                if (!IsRecordUnlocked(reqId))
                {
                    return false;
                }
            }
            return true;
        }

        public bool TryUnlockGoal(string goalId)
        {
            if (string.IsNullOrEmpty(goalId) || !_goalsById.ContainsKey(goalId))
            {
                return false;
            }

            if (!_unlockedGoalIds.Add(goalId))
            {
                return false;
            }

            if (_isOpen)
            {
                RefreshUI();
            }
            return true;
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
            if (database == null || database.comparisons == null)
            {
                return available;
            }

            foreach (CaseComparisonRule rule in database.comparisons)
            {
                if (rule == null || string.IsNullOrEmpty(rule.comparisonId))
                {
                    continue;
                }
                if (AreComparisonRequirementsMet(rule) &&
                    !IsRecordUnlocked(rule.resultRecordId))
                {
                    available.Add(rule);
                }
            }
            return available;
        }

        public bool TryRunComparison(string comparisonId)
        {
            if (database == null || database.comparisons == null || string.IsNullOrEmpty(comparisonId))
            {
                return false;
            }

            foreach (CaseComparisonRule rule in database.comparisons)
            {
                if (rule == null || rule.comparisonId != comparisonId)
                {
                    continue;
                }
                if (AreComparisonRequirementsMet(rule))
                {
                    bool unlocked = TryUnlockRecord(rule.resultRecordId);
                    if (unlocked && !string.IsNullOrEmpty(rule.unlockGoalId))
                    {
                        TryUnlockGoal(rule.unlockGoalId);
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
                if (TryRunComparison(rule.comparisonId))
                {
                    unlocked++;
                }
            }
            return unlocked;
        }

        private void OnCompareButtonClicked()
        {
            List<CaseComparisonRule> available = GetAvailableComparisons();
            if (available.Count == 0)
            {
                return;
            }
            if (TryRunComparison(available[0].comparisonId))
            {
                RefreshUI();
            }
        }

        private void ApplyEnrichmentsForTrigger(string triggerRecordId)
        {
            if (database == null || database.enrichments == null)
            {
                return;
            }

            foreach (RecordEnrichmentRule rule in database.enrichments)
            {
                if (rule == null || rule.triggerRecordId != triggerRecordId || string.IsNullOrEmpty(rule.targetRecordId))
                {
                    continue;
                }
                if (!_recordsById.TryGetValue(rule.targetRecordId, out CaseRecordData target))
                {
                    continue;
                }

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
                    {
                        ov.sourceOrLocation = rule.appendSourceText;
                    }
                    else if (!ov.sourceOrLocation.Contains(rule.appendSourceText))
                    {
                        ov.sourceOrLocation = $"{ov.sourceOrLocation} / {rule.appendSourceText}";
                    }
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
                if (ov.hasEventTime && !string.IsNullOrEmpty(ov.eventTimeLabel))
                {
                    return ov.eventTimeLabel;
                }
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
            if (database == null)
            {
                return result;
            }

            foreach (CaseRecordData rec in database.records)
            {
                if (rec == null)
                {
                    continue;
                }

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
                    if (aHas != bHas)
                    {
                        return aHas ? -1 : 1;
                    }
                    if (aHas && bHas)
                    {
                        return GetEffectiveEventTimeMinutes(a).CompareTo(GetEffectiveEventTimeMinutes(b));
                    }
                    return string.CompareOrdinal(a.recordId, b.recordId);
                });
            }

            return result;
        }

        public List<PersonProfileData> GetPeopleForRole(PersonRoleType role)
        {
            var result = new List<PersonProfileData>();
            if (database == null)
            {
                return result;
            }

            foreach (PersonProfileData person in database.people)
            {
                if (person != null && person.roleType == role)
                {
                    result.Add(person);
                }
            }
            return result;
        }

        public List<CaseRecordData> GetUnlockedRecordsForPerson(string personId)
        {
            var result = new List<CaseRecordData>();
            if (database == null || string.IsNullOrEmpty(personId))
            {
                return result;
            }

            foreach (CaseRecordData rec in database.records)
            {
                if (rec != null &&
                    _unlockedRecordIds.Contains(rec.recordId) &&
                    rec.relatedPersonIds != null &&
                    rec.relatedPersonIds.Contains(personId))
                {
                    result.Add(rec);
                }
            }

            result.Sort((a, b) =>
            {
                bool aHas = GetEffectiveHasEventTime(a);
                bool bHas = GetEffectiveHasEventTime(b);
                if (aHas != bHas)
                {
                    return aHas ? -1 : 1;
                }
                return GetEffectiveEventTimeMinutes(a).CompareTo(GetEffectiveEventTimeMinutes(b));
            });

            return result;
        }

        public void RefreshUI()
        {
            if (partTitleText != null)
            {
                partTitleText.text = GetPartDisplayName(_currentPart);
            }

            RefreshGoalsAndCompareUI();

            if (tabButtons != null)
            {
                for (int i = 0; i < tabButtons.Length; i++)
                {
                    if (tabButtons[i] == null) continue;
                    Image bg = tabButtons[i].GetComponent<Image>();
                    if (bg != null)
                    {
                        bg.color = (i == (int)_currentPart)
                            ? new Color(0.26f, 0.36f, 0.50f, 1f)
                            : new Color(0.14f, 0.16f, 0.20f, 1f);
                    }
                }
            }

            ClearListItems();

            if (_currentPart == NotebookPart.Evidence || _currentPart == NotebookPart.Timeline)
            {
                if (portraitFrame != null) portraitFrame.SetActive(false);
                List<CaseRecordData> records = GetUnlockedRecordsForPart(_currentPart);
                int sel = Mathf.Clamp(_selectedIndexByPart[_currentPart], 0, Mathf.Max(0, records.Count - 1));
                _selectedIndexByPart[_currentPart] = sel;

                for (int i = 0; i < records.Count; i++)
                {
                    CaseRecordData rec = records[i];
                    string label = _currentPart == NotebookPart.Timeline
                        ? $"[{GetEffectiveTimeDisplay(rec)}] {rec.title}"
                        : GetEvidenceListLabel(rec);
                    int idx = i;
                    CreateListItem(label, i == sel, () =>
                    {
                        _selectedIndexByPart[_currentPart] = idx;
                        RefreshUI();
                    });
                }

                if (records.Count > 0)
                {
                    ShowRecordDetail(records[sel]);
                }
                else
                {
                    ShowEmptyDetail();
                }
            }
            else
            {
                PersonRoleType role = _currentPart == NotebookPart.Suspects
                    ? PersonRoleType.Suspect
                    : PersonRoleType.Witness;
                List<PersonProfileData> people = GetPeopleForRole(role);
                int sel = Mathf.Clamp(_selectedIndexByPart[_currentPart], 0, Mathf.Max(0, people.Count - 1));
                _selectedIndexByPart[_currentPart] = sel;

                for (int i = 0; i < people.Count; i++)
                {
                    PersonProfileData person = people[i];
                    int idx = i;
                    CreateListItem($"{person.personName} ({person.occupationOrIdentity})", i == sel, () =>
                    {
                        _selectedIndexByPart[_currentPart] = idx;
                        RefreshUI();
                    });
                }

                if (people.Count > 0)
                {
                    ShowPersonDetail(people[sel]);
                }
                else
                {
                    if (portraitFrame != null) portraitFrame.SetActive(false);
                    ShowEmptyDetail();
                }
            }
        }

        private void RefreshGoalsAndCompareUI()
        {
            if (finalReportButton != null)
                finalReportButton.gameObject.SetActive(finale != null && finale.CanFileReport);
            if (goalsSummaryText != null && database != null)
            {
                int required = 0;
                int acquired = 0;
                foreach (CaseRecordData record in database.records)
                {
                    if (record == null || record.evidenceKind != EvidenceKind.Required) continue;
                    required++;
                    if (IsRecordUnlocked(record.recordId)) acquired++;
                }

                CaseGoalData next = database.goals.Find(goal => goal != null && goal.availableByDefault &&
                    !IsGoalCompleted(goal.goalId));
                CaseGoalData lead = database.goals.Find(goal => goal != null && !goal.availableByDefault &&
                    IsGoalUnlocked(goal.goalId));
                string leadStatus = lead == null ? string.Empty :
                    $"\n{(IsGoalCompleted(lead.goalId) ? "[완료] " : "[추적] ")}{lead.title}";
                string guidance = next?.title ?? (finale != null && finale.CanFileReport
                    ? "최종 보고서 작성 · R 또는 1층 프런트"
                    : "현장 조사 완료");
                goalsSummaryText.text = $"필수 증거 {acquired}/{required}  ·  {guidance}{leadStatus}";
            }

            if (compareButton != null)
            {
                List<CaseComparisonRule> available = GetAvailableComparisons();
                compareButton.gameObject.SetActive(available.Count > 0);
                if (available.Count > 0 && compareButtonText != null)
                {
                    compareButtonText.text = available.Count > 1
                        ? $"증거 대조 ({available.Count}건): {available[0].label}"
                        : $"증거 대조: {available[0].label}";
                }
            }
        }

        private static string GetEvidenceListLabel(CaseRecordData record)
        {
            return record.evidenceKind switch
            {
                EvidenceKind.Optional => $"[선택] {record.title}",
                EvidenceKind.Auxiliary when !record.recordId.StartsWith("D", System.StringComparison.Ordinal)
                    => $"[보조] {record.title}",
                _ => record.title
            };
        }

        private void ShowRecordDetail(CaseRecordData rec)
        {
            if (detailTitleText != null) detailTitleText.text = rec.title;
            string timeDisplay = GetEffectiveTimeDisplay(rec);
            string sourceDisplay = GetEffectiveSource(rec);
            if (detailMetaText != null)
            {
                detailMetaText.text = _currentPart == NotebookPart.Timeline
                    ? $"시각: {timeDisplay}  |  근거: {rec.GetBasisLabel()}  |  출처: {sourceDisplay}"
                    : $"근거: {rec.GetBasisLabel()}  |  출처: {sourceDisplay}";
            }
            if (detailBodyText != null)
            {
                detailBodyText.text = rec.body;
                CaseComparisonRule comparison = database.comparisons.Find(rule => rule?.resultRecordId == rec.recordId);
                if (comparison != null)
                {
                    var body = new StringBuilder(rec.body);
                    foreach (string id in comparison.requiredRecordIds)
                    {
                        if (IsRecordUnlocked(id)) body.Append($"\n• 근거 {id} · {GetRecordById(id).title}");
                    }
                    foreach (string id in comparison.optionalRecordIds)
                    {
                        if (IsRecordUnlocked(id)) body.Append($"\n• 선택 근거 {id} · {GetRecordById(id).title}");
                    }
                    detailBodyText.text = body.ToString();
                }
            }
        }

        private void ShowPersonDetail(PersonProfileData person)
        {
            if (portraitFrame != null) portraitFrame.SetActive(true);
            if (portraitImage != null)
            {
                portraitImage.sprite = person.portraitSprite;
                portraitImage.enabled = person.portraitSprite != null;
            }

            if (detailTitleText != null) detailTitleText.text = person.personName;
            if (detailMetaText != null) detailMetaText.text = person.occupationOrIdentity;

            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(person.initialRelation))
            {
                sb.AppendLine($"초기 관계: {person.initialRelation}");
                sb.AppendLine();
            }

            List<CaseRecordData> linked = GetUnlockedRecordsForPerson(person.personId);
            if (linked.Count > 0)
            {
                sb.AppendLine("── 관련 확보 기록 ──");
                foreach (CaseRecordData rec in linked)
                {
                    sb.AppendLine($"• [{rec.GetBasisLabel()}] {rec.title} ({GetEffectiveTimeDisplay(rec)})");
                    sb.AppendLine($"  {rec.body}");
                    sb.AppendLine($"  출처: {GetEffectiveSource(rec)}");
                    sb.AppendLine();
                }
            }

            if (detailBodyText != null) detailBodyText.text = sb.ToString().TrimEnd();
        }

        private void ShowEmptyDetail()
        {
            if (detailTitleText != null) detailTitleText.text = "기록 없음";
            if (detailMetaText != null) detailMetaText.text = string.Empty;
            if (detailBodyText != null) detailBodyText.text = string.Empty;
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

        private void CreateListItem(string text, bool selected, UnityEngine.Events.UnityAction onClick)
        {
            if (listContent == null) return;

            var itemGo = new GameObject("ListItem", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            itemGo.transform.SetParent(listContent, false);

            var le = itemGo.GetComponent<LayoutElement>();
            le.minHeight = 48f;
            le.preferredHeight = 52f;

            var bg = itemGo.GetComponent<Image>();
            bg.color = selected
                ? new Color(0.24f, 0.34f, 0.48f, 1f)
                : new Color(0.15f, 0.17f, 0.21f, 1f);

            var btn = itemGo.GetComponent<Button>();
            btn.onClick.AddListener(onClick);

            var textGo = new GameObject("Label", typeof(RectTransform));
            textGo.transform.SetParent(itemGo.transform, false);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) tmp.font = fontAsset;
            tmp.text = text;
            tmp.fontSize = 18f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 14f;
            tmp.fontSizeMax = 18f;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
            tmp.textWrappingMode = TextWrappingModes.Normal;
        }

        public static string GetPartDisplayName(NotebookPart part)
        {
            return part switch
            {
                NotebookPart.Evidence => "증거·단서",
                NotebookPart.Suspects => "용의자",
                NotebookPart.Witnesses => "증인",
                NotebookPart.Timeline => "사건 재구성 타임라인",
                _ => string.Empty
            };
        }
    }
}
