using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hotel1.Notebook
{
    internal sealed class CaseFinaleView
    {
        private static readonly Color Ink = new Color32(22, 20, 19, 255);
        private static readonly Color Rim = new Color32(79, 70, 58, 220);
        private static readonly Color Tile = new Color32(36, 33, 30, 255);
        private static readonly Color Pale = new Color32(238, 233, 219, 255);
        private static readonly Color Muted = new Color32(168, 162, 150, 255);
        private static readonly Color Gold = new Color32(206, 174, 108, 255);
        private static readonly Color Mint = new Color32(156, 218, 182, 255);
        private static readonly Color Ember = new Color32(216, 118, 96, 255);

        private readonly Canvas _canvas;
        private readonly TMP_FontAsset _font;
        private RectTransform _root;
        private RectTransform _card;
        private TextMeshProUGUI _pinDigits;
        private TextMeshProUGUI _pinStatus;
        private TextMeshProUGUI _pinMessage;
        private Image _pinScreen;
        private Image _fade;
        private readonly List<Button> _pinButtons = new List<Button>();

        internal CaseFinaleView(Canvas canvas, TMP_FontAsset font)
        {
            _canvas = canvas;
            _font = font;
        }

        internal void Hide()
        {
            if (_root == null) return;
            _root.gameObject.SetActive(false);
            Object.Destroy(_root.gameObject);
            _root = null;
        }

        private void CreateOverlay(string name, Color tint)
        {
            Hide();
            _root = Rect(name, _canvas.transform, 0, 0, 1, 1);
            Stretch(_root);
            _root.SetAsLastSibling();
            _root.gameObject.AddComponent<Image>().color = tint;
        }

        private void Card(string name, float width, float height, Color accent)
        {
            CreateOverlay(name, new Color32(8, 11, 14, 215));
            _card = Rect(name + " Card", _root, -width / 2, -height / 2, width, height);
            _card.anchorMin = _card.anchorMax = new Vector2(.5f, .5f);
            _card.anchoredPosition = new Vector2(-width / 2, height / 2);
            Panel(_card, "Surface", 0, 0, width, height, Ink);
            Panel(_card, "Top edge", 0, 0, width, 3, accent);
        }

        internal void ShowPin(Action<int> digit, Action delete, Action clear, Action submit, Action close)
        {
            Card("Safe keypad", 530, 716, Gold);
            Panel(_card, "Steel trim", 14, 15, 502, 686, Rim);
            Panel(_card, "Steel face", 17, 18, 496, 680, new Color32(28, 34, 37, 255));
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? 23 : 497;
                float y = i < 2 ? 24 : 681;
                Panel(_card, "Fastener", x, y, 9, 9, Muted);
                Panel(_card, "Fastener slot", x + 1, y + 4, 7, 1, Ink);
            }
            Text(_card, "Safe model", "HAEWON HOTEL    /    404", 40, 30, 440, 38, 19, Gold);
            Text(_card, "Safe name", "객실 금고", 40, 68, 350, 52, 37, Pale);
            ButtonAt(_card, "Close safe", "닫기", 399, 73, 89, 41, close, Tile, 19);
            _pinScreen = Panel(_card, "Display", 40, 128, 450, 106, new Color32(11, 19, 18, 255));
            _pinStatus = Text(_card, "Lock status", "LOCKED", 56, 138, 155, 26, 17, Ember);
            _pinDigits = Text(_card, "PIN digits", "", 56, 162, 418, 58, 39, Mint, TextAlignmentOptions.Center);
            _pinMessage = Text(_card, "PIN message", "", 40, 245, 450, 58, 21, Muted, TextAlignmentOptions.TopLeft);
            _pinButtons.Clear();
            for (int i = 0; i < 12; i++)
            {
                int value = i == 10 ? 0 : i + 1;
                Action action = i == 9 ? clear : i == 11 ? delete : () => digit(value);
                string label = i == 9 ? "초기화" : i == 11 ? "삭제" : value.ToString();
                _pinButtons.Add(ButtonAt(_card, "Key " + label, label, 40 + (i % 3) * 153,
                    307 + (i / 3) * 68, 144, 59, action, Tile, i == 9 || i == 11 ? 20 : 30));
            }
            _pinButtons.Add(ButtonAt(_card, "Check PIN", "확인  ·  ENTER", 40, 589, 450, 64, submit, Gold, 24, Ink));
            Text(_card, "Safe controls", "숫자키 / 클릭     ·     Backspace 삭제     ·     Esc 닫기",
                37, 660, 456, 28, 16, Muted, TextAlignmentOptions.Center);
        }

        internal void UpdatePin(string pin, string message, bool rejected)
        {
            string[] digits = { "–", "–", "–", "–" };
            for (int i = 0; i < pin.Length; i++) digits[i] = pin[i].ToString();
            _pinDigits.text = string.Join("   ", digits);
            _pinDigits.color = rejected ? Ember : Mint;
            _pinMessage.text = message;
            _pinMessage.color = rejected ? Ember : Muted;
            _pinScreen.color = rejected ? new Color32(46, 22, 21, 255) : new Color32(11, 19, 18, 255);
        }

        internal void PinAccepted()
        {
            _pinStatus.text = "UNLOCKED";
            _pinStatus.color = Mint;
            _pinDigits.text = "O P E N";
            _pinDigits.color = Mint;
            _pinScreen.color = new Color32(15, 34, 25, 255);
            _pinMessage.text = "잠금이 해제되었습니다.";
            _pinMessage.color = Mint;
            foreach (Button button in _pinButtons) button.interactable = false;
        }

        internal void ShowContents(IReadOnlyList<CaseRecordData> records, Func<string, bool> unlocked,
            Action<CaseRecordData> read, Action close)
        {
            Card("Safe evidence", 760, 602, Mint);
            Text(_card, "Open indicator", "404호 금고    /    UNLOCKED", 44, 30, 650, 35, 20, Mint);
            Text(_card, "Contents title", "금고 안쪽의 숨은 공간", 44, 73, 670, 60, 39, Pale);
            Text(_card, "Contents instructions", "남겨진 기록을 각각 확인할 수 있다.", 44, 135, 660, 37, 23, Muted);
            for (int i = 0; i < records.Count; i++)
            {
                CaseRecordData record = records[i];
                ButtonAt(_card, record.recordId, $"{record.recordId}   {record.title}    ·    {(unlocked(record.recordId) ? "확인함" : "열람")}",
                    44, 196 + i * 78, 672, 65, () => read(record), Tile, 23, Pale, TextAlignmentOptions.MidlineLeft);
            }
            ButtonAt(_card, "Close contents", "금고에서 물러나기", 447, 525, 269, 48, close, Tile, 21);
        }

        internal void ShowReport(CaseReport report, int index, Func<string, bool> unlocked,
            Action<int> answer, Action<int> evidence, Action<int> move, Action confirm, Action close)
        {
            Card("Final case report", 1280, 824, Gold);
            var question = CaseReport.Questions[index];
            int completed = report.CompletedCount(unlocked);
            Text(_card, "Report identifier", "FINAL CASE REPORT    /    CASE FILE 2016-1107", 54, 24, 775, 30, 17, Gold);
            Text(_card, "Report title", "해원호텔 304호 미제살인사건 · 최종 보고서", 54, 56, 900, 54, 38, Pale);
            Text(_card, "Completion", $"작성 진행   {completed} / {CaseReport.Questions.Length}", 930, 52, 296, 52,
                23, completed == CaseReport.Questions.Length ? Mint : Gold, TextAlignmentOptions.MidlineRight);
            Panel(_card, "Rule", 54, 124, 1172, 1, Rim);

            var missingList = new List<string>();
            for (int i = 0; i < CaseReport.Questions.Length; i++)
            {
                int page = i;
                bool ready = report.AnswerAt(i) >= 0 && report.EvidenceAt(i) >= 0;
                if (!ready) missingList.Add($"Q{i + 1:00}");
                string pillText = $"Q{i + 1:00}  ·  {(ready ? "작성" : "미작성")}";
                Color pillBg = i == index ? Gold : (ready ? new Color32(42, 54, 46, 255) : Tile);
                Color pillFg = i == index ? Ink : (ready ? Mint : Muted);
                ButtonAt(_card, "Question " + (i + 1), pillText,
                    54 + i * 158, 142, 146, 44, () => move(page - index), pillBg, 18, pillFg);
            }
            Text(_card, "Question", $"{question.Id}    {question.Title}", 54, 204, 1172, 54, 30, Pale);
            Panel(_card, "Answer section", 54, 274, 566, 336, new Color32(28, 25, 23, 255));
            Panel(_card, "Answer accent", 54, 274, 566, 3, Gold);
            Panel(_card, "Evidence section", 640, 274, 586, 336, new Color32(28, 25, 23, 255));
            Panel(_card, "Evidence accent", 640, 274, 586, 3, Gold);
            Text(_card, "Answer label", "결론 선택", 76, 286, 512, 38, 22, Gold);
            Text(_card, "Evidence label", "제출 근거 선택", 662, 286, 538, 38, 22, Gold);
            for (int i = 0; i < question.Answers.Length; i++)
            {
                int option = i;
                bool selected = report.AnswerAt(index) == i;
                ButtonAt(_card, "Answer " + i, $"{(char)('A' + i)}    {question.Answers[i]}", 76, 336 + i * 64,
                    522, 54, () => answer(option), selected ? Gold : Tile, 22,
                    selected ? Ink : Pale, TextAlignmentOptions.MidlineLeft);
            }
            for (int i = 0; i < question.Evidence.Length; i++)
            {
                int option = i;
                bool selected = report.EvidenceAt(index) == i;
                bool available = report.HasEvidence(index, i, unlocked);
                string refs = available ? string.Join(" + ", question.Evidence[i].Records) : "미확보";
                ButtonAt(_card, "Evidence " + i, $"{(char)('A' + i)}    {question.Evidence[i].Label}\n       {refs}",
                    662, 336 + i * 78, 542, 68, () => evidence(option), selected ? Gold : Tile, 20,
                    selected ? Ink : available ? Pale : Muted, TextAlignmentOptions.MidlineLeft).interactable = available;
            }

            // Selected summary strip + missing question status (never hints correctness!)
            Panel(_card, "SelectionSummaryBox", 54, 626, 1172, 76, new Color32(31, 28, 25, 255));
            Panel(_card, "SelectionSummaryBar", 54, 626, 4, 76, Gold);
            int curAns = report.AnswerAt(index);
            int curEv = report.EvidenceAt(index);
            string ansSummary = curAns >= 0 ? question.Answers[curAns] : "미선택";
            string evSummary = curEv >= 0
                ? $"{question.Evidence[curEv].Label} ({string.Join(" + ", question.Evidence[curEv].Records)})"
                : "미선택";
            Text(_card, "SelectionSummaryLine1", $"현재 선택 ({question.Id})   ·   결론: {ansSummary}   |   근거: {evSummary}",
                74, 634, 1134, 30, 18, Pale, TextAlignmentOptions.MidlineLeft);
            string missingNote = missingList.Count == 0
                ? "모든 문항 작성이 완료되었습니다. '제출 확인'으로 보고서를 확정할 수 있습니다."
                : $"미완성 문항: {string.Join(", ", missingList)}   ·   모든 문항의 결론과 근거를 선택하세요.";
            Text(_card, "Report help", missingNote, 74, 666, 1134, 28, 16.5f, missingList.Count == 0 ? Mint : Muted, TextAlignmentOptions.MidlineLeft);

            Panel(_card, "FooterRule", 54, 720, 1172, 1, Rim);
            ButtonAt(_card, "Close report", "닫기  ·  Esc", 54, 740, 180, 54, close, Tile, 20);
            ButtonAt(_card, "Previous question", "◀  이전", 700, 740, 124, 54, () => move(-1), Tile, 20).interactable = index > 0;
            ButtonAt(_card, "Next question", "다음  ▶", 836, 740, 124, 54, () => move(1), Tile, 20).interactable =
                index < CaseReport.Questions.Length - 1;
            bool readyToSubmit = completed == CaseReport.Questions.Length;
            ButtonAt(_card, "Review submission", "최종 제출 확인", 974, 740, 252, 54, confirm, Gold, 22,
                readyToSubmit ? Ink : Muted).interactable = readyToSubmit;
        }

        internal void ShowConfirmation(Action back, Action submit)
        {
            Card("Confirm case submission", 700, 325, Gold);
            Text(_card, "Submission title", "이 보고서를 제출할까요?", 42, 49, 619, 71, 36, Pale);
            Text(_card, "Submission note", "제출하면 사건 보고서의 판단과 제출 근거가 확정됩니다.",
                42, 130, 610, 82, 25, Muted, TextAlignmentOptions.TopLeft);
            ButtonAt(_card, "Return to report", "돌아가기", 42, 230, 273, 55, back, Tile, 22);
            ButtonAt(_card, "File report", "보고서 제출", 340, 230, 318, 55, submit, Gold, 22, Ink);
        }

        internal void BeginEnding(Action skip)
        {
            CreateOverlay("Ending scene", Color.clear);
            _fade = Panel(_root, "Fade", 0, 0, 1, 1, new Color(0, 0, 0, 0));
            Stretch(_fade.rectTransform);
            var button = ButtonAt(_root, "Skip cinematic", "결과 보기  ·  Enter", 0, 0, 246, 51, skip, Tile, 20);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1, 0);
            rect.anchoredPosition = new Vector2(-281, 88);
        }

        internal void SetEndingScene(CaseEnding ending)
        {
            string subject;
            string line;
            Color accent;
            switch (ending)
            {
                case CaseEnding.True:
                    subject = "해원호텔 투숙객 장부";
                    line = "윤서진    /    304호\n퇴실   2026년 11월 7일";
                    accent = Gold;
                    break;
                case CaseEnding.Normal:
                    subject = "404호";
                    line = "호텔을 떠난 뒤, 전화기가 다시 울렸다.";
                    accent = Muted;
                    break;
                default:
                    subject = "23:28";
                    line = "엘리베이터가 4층에서 멈췄다.\n복도에 카트 바퀴 소리가 남았다.";
                    accent = Ember;
                    break;
            }
            // Placed cleanly above the bottom-center HorrorSubtitleCanvas band (y=92..160)
            // so Ending Caption (y=194..388, x=68..708) and Audio Subtitle (y=92..160, x=480..1440)
            // never overlap at 1280x720, 1920x1080, or 2560x1440.
            var caption = Rect("Ending caption", _root, 0, 0, 640, 194);
            caption.anchorMin = caption.anchorMax = new Vector2(0, 0);
            caption.anchoredPosition = new Vector2(68, 388);
            caption.SetAsFirstSibling();
            Panel(caption, "Caption shade", 0, 0, 640, 194, new Color32(14, 15, 17, 232));
            Panel(caption, "Caption top rim", 0, 0, 640, 1, Rim);
            Panel(caption, "Accent", 0, 0, 5, 194, accent);
            Text(caption, "Ending image title", subject, 30, 22, 580, 66,
                ending == CaseEnding.Bad ? 58 : 32, accent);
            Text(caption, "Ending image note", line, 32, 100, 580, 78, 24, Pale, TextAlignmentOptions.TopLeft);
        }

        internal void SetFade(float alpha) => _fade.color = new Color(0, 0, 0, alpha);

        internal void ShowResults(CaseReport.Score score, TimeSpan duration, (int Found, int Total) required,
            (int Found, int Total) optional, Action restart, Action mainMenu, Action credits, Action quit)
        {
            string id;
            string title;
            string outcome;
            string epilogue;
            Color accent;
            switch (score.Ending)
            {
                case CaseEnding.True:
                    id = "END_TRUE   ·   TRUE ENDING";
                    title = "마지막 투숙객";
                    outcome = "CASE CLOSED   ·   사건 해결";
                    epilogue = "새로운 증거 확보로 해원호텔 살인사건의 수사가 재개되었다.\n\n한도윤은 살인 혐의로 체포되었다. 최민석의 횡령과 호텔의 불법 사업 역시 재수사 대상에 올랐다.\n\n박정호에게 씌워졌던 살인범이라는 오명은 마침내 벗겨졌다.\n\n해원호텔의 마지막 투숙객은 10년 만에 체크아웃했다.";
                    accent = Gold;
                    break;
                case CaseEnding.Normal:
                    id = "END_NORMAL   ·   NORMAL ENDING";
                    title = "불완전한 진실";
                    outcome = "CASE UNSOLVED   ·   수사 재개";
                    epilogue = "수사는 재개되었지만, 제출한 기록만으로는 범행을 충분히 입증할 수 없었다.\n\n탐정이 호텔을 떠난 뒤 404호 전화기가 다시 울렸다.\n\n진실을 아는 것과 진실을 증명하는 것은 다르다.";
                    accent = Muted;
                    break;
                default:
                    id = "END_BAD   ·   BAD ENDING";
                    title = "반복되는 밤";
                    outcome = "CASE UNSOLVED   ·   사건 미해결";
                    epilogue = "호텔의 문이 닫힌 뒤, 아무도 없는 엘리베이터가 4층에서 멈췄다. 안쪽에서 세탁 카트의 바퀴 소리가 들렸다.\n\n23:28.\n\n그날 밤은 아직 끝나지 않았다.";
                    accent = Ember;
                    break;
            }
            Card("Case results", 1200, 740, accent);
            Text(_card, "Ending ID", id, 54, 34, 720, 32, 18, accent);
            Text(_card, "Ending title", title, 54, 72, 1060, 78, 58, Pale);
            Text(_card, "Case outcome", outcome, 56, 158, 1060, 38, 24, accent);
            Panel(_card, "Result rule", 54, 214, 1092, 1, Rim);
            Panel(_card, "Scores", 764, 246, 382, 362, Tile);
            Panel(_card, "Scores accent", 764, 246, 382, 3, accent);
            Text(_card, "Epilogue", epilogue, 55, 250, 672, 360, 24, Pale, TextAlignmentOptions.TopLeft);
            Text(_card, "Points", $"{score.Points} / 100", 790, 266, 330, 56, 40, accent);
            string time = $"{(int)duration.TotalMinutes:00}:{duration.Seconds:00}";
            Text(_card, "Results breakdown",
                $"플레이 시간   {time}\n공식 단서   {required.Found + optional.Found} / {required.Total + optional.Total}\n필수 단서   {required.Found} / {required.Total}\n선택 단서   {optional.Found} / {optional.Total}\n추리 정확도   {score.Answers * 20}%\n판단 근거 정확도   {score.Evidence * 20}%",
                790, 342, 332, 244, 22, Pale, TextAlignmentOptions.TopLeft);
            Panel(_card, "BottomRule", 54, 632, 1092, 1, Rim);
            ButtonAt(_card, "Quit", "게임 종료", 54, 654, 190, 54, quit, Tile, 20);
            ButtonAt(_card, "Credits", "크레딧", 260, 654, 174, 54, credits, Tile, 20);
            ButtonAt(_card, "MainMenu", "메인 메뉴로", 554, 654, 266, 54, mainMenu, Tile, 20);
            ButtonAt(_card, "Restart", "다시 플레이하기", 838, 654, 308, 54, restart, accent, 22, Ink);
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static Image Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private TextMeshProUGUI Text(Transform parent, string name, string value, float x, float y, float w, float h,
            float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var text = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.fontSize = size;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            text.richText = false;
            text.text = value;
            return text;
        }

        private Button ButtonAt(Transform parent, string name, string label, float x, float y, float w, float h,
            Action action, Color color, float size, Color? textColor = null, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var image = Panel(parent, name, x, y, w, h, Color.white);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Pale, .20f);
            colors.pressedColor = Color.Lerp(color, Color.black, .25f);
            colors.disabledColor = new Color32(41, 44, 47, 255);
            button.colors = colors;
            button.onClick.AddListener(() => action());
            var text = Text(image.transform, "Label", label, 12, 1, w - 24, h - 2, size, textColor ?? Pale, align);
            text.enableAutoSizing = true;
            text.fontSizeMin = size - 4;
            text.fontSizeMax = size;
            return button;
        }
    }
}
