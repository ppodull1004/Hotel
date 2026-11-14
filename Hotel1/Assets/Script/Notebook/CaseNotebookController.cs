using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Hotel1.Elevator;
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

        private readonly HashSet<string> _unlockedRecordIds = new HashSet<string>();
        private readonly Dictionary<string, CaseRecordData> _recordsById = new Dictionary<string, CaseRecordData>();
        private readonly Dictionary<NotebookPart, int> _selectedIndexByPart = new Dictionary<NotebookPart, int>
        {
            { NotebookPart.Evidence, 0 },
            { NotebookPart.Suspects, 0 },
            { NotebookPart.Witnesses, 0 },
            { NotebookPart.Timeline, 0 }
        };

        private bool _isOpen;
        private NotebookPart _currentPart = NotebookPart.Evidence;
        private CursorLockMode _previousCursorLockMode = CursorLockMode.Locked;
        private bool _previousCursorVisible;

        public bool IsOpen => _isOpen;
        public NotebookPart CurrentPart => _currentPart;
        public IReadOnlyCollection<string> UnlockedRecordIds => _unlockedRecordIds;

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

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = FindFirstObjectByType<FirstPersonController>();
            }
            if (elevatorManager == null)
            {
                elevatorManager = FindFirstObjectByType<ElevatorManager>();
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

            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }
        }

        private void InitializeDatabase()
        {
            _unlockedRecordIds.Clear();
            _recordsById.Clear();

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
                if (rec.unlockedByDefault)
                {
                    _unlockedRecordIds.Add(rec.recordId);
                }
            }
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (!_isOpen)
            {
                if (kb.nKey.wasPressedThisFrame)
                {
                    if (elevatorManager != null && elevatorManager.IsTransitioning)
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
            if (_isOpen)
            {
                return false;
            }
            if (elevatorManager != null && elevatorManager.IsTransitioning)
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

        public bool TryUnlockRecord(string recordId)
        {
            if (string.IsNullOrEmpty(recordId) || !_recordsById.ContainsKey(recordId))
            {
                return false;
            }

            if (!_unlockedRecordIds.Add(recordId))
            {
                return false;
            }

            if (_isOpen)
            {
                RefreshUI();
            }
            return true;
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
                if (rec == null || !_unlockedRecordIds.Contains(rec.recordId))
                {
                    continue;
                }

                if (part == NotebookPart.Evidence && rec.showInEvidenceTab)
                {
                    result.Add(rec);
                }
                else if (part == NotebookPart.Timeline && rec.showInTimelineTab)
                {
                    result.Add(rec);
                }
            }

            if (part == NotebookPart.Timeline)
            {
                result.Sort((a, b) =>
                {
                    if (a.hasEventTime != b.hasEventTime)
                    {
                        return a.hasEventTime ? -1 : 1;
                    }
                    if (a.hasEventTime && b.hasEventTime)
                    {
                        return a.eventTimeMinutes.CompareTo(b.eventTimeMinutes);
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
                if (a.hasEventTime != b.hasEventTime)
                {
                    return a.hasEventTime ? -1 : 1;
                }
                return a.eventTimeMinutes.CompareTo(b.eventTimeMinutes);
            });

            return result;
        }

        public void RefreshUI()
        {
            if (partTitleText != null)
            {
                partTitleText.text = GetPartDisplayName(_currentPart);
            }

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
                        ? $"[{rec.GetTimeDisplay()}] {rec.title}"
                        : rec.title;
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

        private void ShowRecordDetail(CaseRecordData rec)
        {
            if (detailTitleText != null) detailTitleText.text = rec.title;
            if (detailMetaText != null)
            {
                detailMetaText.text = _currentPart == NotebookPart.Timeline
                    ? $"시각: {rec.GetTimeDisplay()}  |  근거: {rec.GetBasisLabel()}  |  출처: {rec.sourceOrLocation}"
                    : $"근거: {rec.GetBasisLabel()}  |  출처: {rec.sourceOrLocation}";
            }
            if (detailBodyText != null) detailBodyText.text = rec.body;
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
                    sb.AppendLine($"• [{rec.GetBasisLabel()}] {rec.title} ({rec.GetTimeDisplay()})");
                    sb.AppendLine($"  {rec.body}");
                    sb.AppendLine($"  출처: {rec.sourceOrLocation}");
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
                Destroy(listContent.GetChild(i).gameObject);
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
