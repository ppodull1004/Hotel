using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Hotel1.Flow
{
    /// <summary>
    /// Builds and manages the cohesive indie-mystery UI screens for PHASE C:
    /// Main Menu, Cinematic Intro, Settings, Controls Guide, Pause Menu, Confirm Dialog, Start HUD, and Screen Fade.
    /// </summary>
    internal sealed class GameFlowView
    {
        private static readonly Color VoidBg = new Color32(10, 11, 13, 255);
        private static readonly Color Scrim = new Color32(10, 11, 14, 198);
        private static readonly Color CardBg = new Color32(23, 21, 20, 246);
        private static readonly Color SubPanelBg = new Color32(31, 28, 26, 232);
        private static readonly Color ButtonNormal = new Color32(34, 31, 29, 224);
        private static readonly Color ButtonHover = new Color32(55, 48, 39, 246);
        private static readonly Color MenuBtnNormal = new Color32(24, 22, 20, 145);
        private static readonly Color MenuBtnHover = new Color32(54, 46, 36, 225);
        private static readonly Color Rim = new Color32(79, 70, 58, 210);
        private static readonly Color Brass = new Color32(206, 174, 108, 255);
        private static readonly Color Ivory = new Color32(238, 233, 219, 255);
        private static readonly Color Muted = new Color32(166, 162, 152, 255);
        private static readonly Color Ink = new Color32(18, 17, 16, 255);
        private static readonly Color Ember = new Color32(216, 118, 96, 255);

        private readonly Canvas _canvas;
        private readonly TMP_FontAsset _font;
        private readonly Sprite _whiteSprite;
        private readonly Sprite _leftScrimSprite;

        private RectTransform _screenRoot;
        private RectTransform _modalRoot;
        private RectTransform _hudRoot;
        private CanvasGroup _hudGroup;
        private Image _fadeOverlay;

        // Intro elements
        private CanvasGroup _introContentGroup;
        private Image _introLetterBg;
        private Image _introLetterBar;
        private TextMeshProUGUI _introEyebrow;
        private TextMeshProUGUI _introHeadline;
        private TextMeshProUGUI _introBody;
        private Image _introProgressFill;

        // Settings live value labels & controls for refresh
        private TextMeshProUGUI _resValueText;
        private TextMeshProUGUI _modeValueText;
        private TextMeshProUGUI _qualityValueText;
        private TextMeshProUGUI _vsyncValueText;
        private TextMeshProUGUI _brightnessValueText;
        private TextMeshProUGUI _masterValueText;
        private TextMeshProUGUI _bgmValueText;
        private TextMeshProUGUI _sfxValueText;
        private TextMeshProUGUI _sensValueText;
        private TextMeshProUGUI _invertValueText;
        private TextMeshProUGUI _reducedHorrorValueText;

        internal GameFlowView(Canvas canvas, TMP_FontAsset font)
        {
            _canvas = canvas;
            _font = font;
            _whiteSprite = CreateSolidSprite();
            _leftScrimSprite = CreateLeftGradientSprite();
            EnsureFadeOverlay();
        }

        internal void ClearScreen()
        {
            ClearModal();
            if (_screenRoot != null)
            {
                _screenRoot.gameObject.SetActive(false);
                Object.Destroy(_screenRoot.gameObject);
                _screenRoot = null;
            }
            _introContentGroup = null;
            _introLetterBg = null;
            _introLetterBar = null;
            _introEyebrow = null;
            _introHeadline = null;
            _introBody = null;
            _introProgressFill = null;
        }

        internal void ClearModal()
        {
            if (_modalRoot != null)
            {
                _modalRoot.gameObject.SetActive(false);
                Object.Destroy(_modalRoot.gameObject);
                _modalRoot = null;
            }
        }

        internal void HideStartHud()
        {
            if (_hudRoot != null)
            {
                _hudRoot.gameObject.SetActive(false);
                Object.Destroy(_hudRoot.gameObject);
                _hudRoot = null;
                _hudGroup = null;
            }
        }

        internal void SetStartHudAlpha(float alpha)
        {
            if (_hudGroup != null)
            {
                _hudGroup.alpha = Mathf.Clamp01(alpha);
            }
        }

        internal void SetFade(float alpha)
        {
            EnsureFadeOverlay();
            if (_fadeOverlay == null) return;
            float clamped = Mathf.Clamp01(alpha);
            _fadeOverlay.color = new Color(0.03f, 0.03f, 0.04f, clamped);
            _fadeOverlay.raycastTarget = clamped > 0.02f;
            _fadeOverlay.transform.SetAsLastSibling();
        }

        internal void ShowMainMenu(Action onNewGame, Action onSettings, Action onControls, Action onCredits, Action onQuit)
        {
            ClearScreen();
            HideStartHud();
            _screenRoot = CreateStretchRoot("MainMenuRoot");

            // Atmospheric horizontal gradient scrim (left dark for editorial typography, right clear for 3D hotel)
            var scrimGo = new GameObject("LeftGradientScrim", typeof(RectTransform), typeof(Image));
            var scrimRt = (RectTransform)scrimGo.transform;
            scrimRt.SetParent(_screenRoot, false);
            Stretch(scrimRt);
            var scrimImg = scrimGo.GetComponent<Image>();
            scrimImg.sprite = _leftScrimSprite;
            scrimImg.type = Image.Type.Simple;
            scrimImg.color = Color.white;
            scrimImg.raycastTarget = false;

            // Subtle top & bottom cinematic bars
            var topBar = Panel(_screenRoot, "TopBar", 0, 0, 1920, 34, new Color32(8, 9, 11, 215));
            topBar.raycastTarget = false;
            var botBar = Panel(_screenRoot, "BottomBar", 0, 1046, 1920, 34, new Color32(8, 9, 11, 215));
            botBar.raycastTarget = false;

            // Editorial left margin hairline
            Panel(_screenRoot, "MarginHairline", 108, 148, 2, 760, new Color32(206, 174, 108, 115));

            // Title block
            Text(_screenRoot, "Eyebrow", "HAEWON HOTEL   ·   CASE FILE 2016-1107", 142, 152, 760, 34, 18, Brass);
            Text(_screenRoot, "Title", "THE LAST ROOM", 138, 196, 860, 96, 76, Ivory, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Text(_screenRoot, "Subtitle", "해원호텔 304호 미제살인사건", 144, 304, 720, 42, 26, Brass);
            Panel(_screenRoot, "TitleRule", 144, 362, 420, 2, new Color32(206, 174, 108, 165));
            Text(_screenRoot, "Tagline", "열두 개의 객실, 네 명의 용의자, 세 명의 증인.\n모두가 진실을 이야기했지만, 그 누구도 모든 진실을 이야기하지 않았다.",
                144, 384, 650, 72, 18, Muted, TextAlignmentOptions.TopLeft);

            // Menu buttons (5 cleanly spaced editorial entries)
            float startY = 486f;
            float step = 68f;
            CreateMenuButton(_screenRoot, "BtnNewGame", "새 게임", "NEW INVESTIGATION", 144, startY, 390, 56, onNewGame, true);
            CreateMenuButton(_screenRoot, "BtnSettings", "설정", "SETTINGS", 144, startY + step, 390, 56, onSettings, false);
            CreateMenuButton(_screenRoot, "BtnControls", "조작 방법", "CONTROLS", 144, startY + step * 2, 390, 56, onControls, false);
            CreateMenuButton(_screenRoot, "BtnCredits", "크레딧", "CREDITS", 144, startY + step * 3, 390, 56, onCredits, false);
            CreateMenuButton(_screenRoot, "BtnQuit", "게임 종료", "EXIT", 144, startY + step * 4, 390, 56, onQuit, false);

            // Bottom subtle dossier footer
            Text(_screenRoot, "FooterLeft", "2026. 11. 07   ·   철거를 앞둔 해원호텔 1층 로비", 144, 966, 680, 32, 16, Muted);
            Text(_screenRoot, "FooterRight", "1인칭 미스터리 추리   ·   단일 플레이", 1410, 966, 390, 32, 16,
                new Color32(206, 174, 108, 185), TextAlignmentOptions.MidlineRight);

            KeepFadeOnTop();
        }

        internal void ShowIntro(Action onSkip)
        {
            ClearScreen();
            HideStartHud();
            _screenRoot = CreateStretchRoot("IntroRoot");
            Panel(_screenRoot, "IntroBg", 0, 0, 1920, 1080, VoidBg);

            // Subtle editorial frame
            Panel(_screenRoot, "TopRule", 120, 86, 1680, 1, new Color32(206, 174, 108, 75));
            Panel(_screenRoot, "BottomRule", 120, 956, 1680, 1, new Color32(206, 174, 108, 75));
            Text(_screenRoot, "DossierHeader", "CASE ARCHIVE   ·   2016-1107   ·   해원호텔 미제살인사건",
                120, 46, 900, 32, 16, new Color32(206, 174, 108, 180));

            // Fading center beat container
            var contentGo = new GameObject("IntroContent", typeof(RectTransform), typeof(CanvasGroup));
            var contentRt = (RectTransform)contentGo.transform;
            contentRt.SetParent(_screenRoot, false);
            contentRt.anchorMin = contentRt.anchorMax = new Vector2(0.5f, 0.5f);
            contentRt.pivot = new Vector2(0.5f, 0.5f);
            contentRt.anchoredPosition = new Vector2(0f, 16f);
            contentRt.sizeDelta = new Vector2(1260f, 560f);
            _introContentGroup = contentGo.GetComponent<CanvasGroup>();
            _introContentGroup.alpha = 0f;

            _introLetterBg = Panel(contentRt, "LetterFrame", 0, 0, 1260, 560, new Color32(29, 25, 22, 0));
            _introLetterBar = Panel(contentRt, "LetterBar", 0, 0, 5, 560, new Color32(206, 174, 108, 0));

            _introEyebrow = Text(contentRt, "BeatEyebrow", "", 56, 52, 1148, 38, 21, Brass, TextAlignmentOptions.MidlineLeft);
            _introHeadline = Text(contentRt, "BeatHeadline", "", 56, 102, 1148, 78, 50, Ivory, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Panel(contentRt, "BeatDivider", 56, 196, 180, 2, new Color32(206, 174, 108, 165));
            _introBody = Text(contentRt, "BeatBody", "", 56, 228, 1148, 290, 27, Ivory, TextAlignmentOptions.TopLeft);
            _introBody.lineSpacing = 18f;

            // Bottom progress bar
            Panel(_screenRoot, "ProgressTrack", 120, 992, 1280, 4, new Color32(50, 46, 42, 255));
            _introProgressFill = Panel(_screenRoot, "ProgressFill", 120, 992, 1280, 4, Brass);
            _introProgressFill.type = Image.Type.Filled;
            _introProgressFill.fillMethod = Image.FillMethod.Horizontal;
            _introProgressFill.fillAmount = 0f;

            // Skip button
            CreateActionButton(_screenRoot, "BtnSkipIntro", "건너뛰기   ·   Space / Esc", 1480, 968, 320, 50, onSkip, false);

            KeepFadeOnTop();
        }

        internal void UpdateIntroBeat(string eyebrow, string headline, string body, bool isLetterStyle, float contentAlpha, float totalProgress)
        {
            if (_introContentGroup == null) return;
            _introEyebrow.text = eyebrow ?? string.Empty;
            _introHeadline.text = headline ?? string.Empty;
            _introBody.text = body ?? string.Empty;
            _introContentGroup.alpha = Mathf.Clamp01(contentAlpha);
            if (_introProgressFill != null)
            {
                _introProgressFill.fillAmount = Mathf.Clamp01(totalProgress);
            }
            if (_introLetterBg != null)
            {
                _introLetterBg.color = isLetterStyle ? new Color32(31, 27, 23, 235) : new Color32(29, 25, 22, 0);
            }
            if (_introLetterBar != null)
            {
                _introLetterBar.color = isLetterStyle ? Brass : new Color32(206, 174, 108, 0);
            }
        }

        internal void ShowPauseMenu(
            int foundRecords,
            int totalRecords,
            TimeSpan elapsed,
            Action onResume,
            Action onSettings,
            Action onControls,
            Action onRestart,
            Action onMainMenu,
            Action onQuit)
        {
            ClearScreen();
            _screenRoot = CreateStretchRoot("PauseRoot");
            Panel(_screenRoot, "PauseScrim", 0, 0, 1920, 1080, Scrim);

            RectTransform card = CreateCenteredCard(_screenRoot, "PauseCard", 560, 720, Brass);
            Text(card, "PauseEyebrow", "CASE INVESTIGATION PAUSED", 46, 36, 468, 28, 16, Brass);
            Text(card, "PauseTitle", "일시정지", 46, 68, 468, 56, 44, Ivory, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Panel(card, "PauseRule", 46, 134, 468, 1, Rim);

            // Progress strip
            Panel(card, "ProgressBox", 46, 152, 468, 54, SubPanelBg);
            string timeText = $"{(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}";
            Text(card, "ProgressText", $"공식 단서  {foundRecords} / {totalRecords}    ·    경과 시간  {timeText}",
                64, 152, 432, 54, 18, Ivory);

            float y = 228f;
            float step = 68f;
            CreateMenuButton(card, "BtnResume", "계속하기", "RESUME", 46, y, 468, 56, onResume, true);
            CreateMenuButton(card, "BtnPauseSettings", "설정", "SETTINGS", 46, y + step, 468, 56, onSettings, false);
            CreateMenuButton(card, "BtnPauseControls", "조작 방법", "CONTROLS", 46, y + step * 2, 468, 56, onControls, false);
            CreateMenuButton(card, "BtnPauseRestart", "처음부터 다시 시작", "RESTART", 46, y + step * 3, 468, 56, onRestart, false);
            CreateMenuButton(card, "BtnPauseMainMenu", "메인 메뉴로 돌아가기", "MAIN MENU", 46, y + step * 4, 468, 56, onMainMenu, false);
            CreateMenuButton(card, "BtnPauseQuit", "게임 종료", "EXIT", 46, y + step * 5, 468, 56, onQuit, false);

            Text(card, "PauseHint", "Esc 키로 게임을 계속할 수 있습니다.", 46, 654, 468, 32, 16, Muted, TextAlignmentOptions.Center);

            KeepFadeOnTop();
        }

        internal void ShowSettings(GameSettingsManager settings, Action onClose)
        {
            ClearModal();
            if (settings == null) return;

            _modalRoot = CreateStretchRoot("SettingsModal");
            Panel(_modalRoot, "SettingsScrim", 0, 0, 1920, 1080, new Color32(8, 9, 12, 224));

            RectTransform card = CreateCenteredCard(_modalRoot, "SettingsCard", 1220, 810, Brass);
            Text(card, "SettingsEyebrow", "SYSTEM PREFERENCES", 52, 34, 500, 28, 16, Brass);
            Text(card, "SettingsTitle", "설정", 52, 64, 500, 56, 44, Ivory, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Text(card, "SettingsNote", "변경된 설정은 즉시 적용되며 게임을 종료해도 유지됩니다.", 560, 82, 608, 34, 17, Muted, TextAlignmentOptions.MidlineRight);
            Panel(card, "TopRule", 52, 134, 1116, 1, Rim);

            // Left column: Graphics
            Panel(card, "GraphicsPanel", 52, 158, 540, 540, SubPanelBg);
            Panel(card, "GraphicsAccent", 52, 158, 540, 3, Brass);
            Text(card, "GraphicsHeader", "그래픽 설정", 76, 174, 490, 36, 24, Brass, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);

            _resValueText = CreateCycleRow(card, "RowResolution", "화면 해상도", 76, 224, 492,
                () =>
                {
                    int idx = settings.GetCurrentResolutionIndex();
                    int count = settings.AvailableResolutions.Count;
                    if (count > 0) settings.SetResolutionByIndex((idx - 1 + count) % count);
                    RefreshSettingsValues(settings);
                },
                () =>
                {
                    int idx = settings.GetCurrentResolutionIndex();
                    int count = settings.AvailableResolutions.Count;
                    if (count > 0) settings.SetResolutionByIndex((idx + 1) % count);
                    RefreshSettingsValues(settings);
                });

            _modeValueText = CreateCycleRow(card, "RowWindowMode", "화면 모드", 76, 288, 492,
                () => { settings.SetFullscreen(!settings.Current.fullscreen); RefreshSettingsValues(settings); },
                () => { settings.SetFullscreen(!settings.Current.fullscreen); RefreshSettingsValues(settings); });

            _qualityValueText = CreateCycleRow(card, "RowQuality", "그래픽 품질", 76, 352, 492,
                () =>
                {
                    int n = Mathf.Max(1, QualitySettings.names.Length);
                    settings.SetQualityLevel((settings.Current.qualityLevel - 1 + n) % n);
                    RefreshSettingsValues(settings);
                },
                () =>
                {
                    int n = Mathf.Max(1, QualitySettings.names.Length);
                    settings.SetQualityLevel((settings.Current.qualityLevel + 1) % n);
                    RefreshSettingsValues(settings);
                });

            _vsyncValueText = CreateCycleRow(card, "RowVSync", "수직 동기화", 76, 416, 492,
                () => { settings.SetVSync(!settings.Current.vsync); RefreshSettingsValues(settings); },
                () => { settings.SetVSync(!settings.Current.vsync); RefreshSettingsValues(settings); });

            _brightnessValueText = CreateSliderRow(card, "RowBrightness", "화면 밝기 / 감마", 76, 484, 492,
                -1.5f, 1.5f, settings.Current.brightness,
                val => { settings.SetBrightness(val); RefreshSettingsValues(settings); });

            _reducedHorrorValueText = CreateCycleRow(card, "RowReducedHorror", "공포 조명 효과 감소", 76, 560, 492,
                () => { settings.SetReducedHorrorLighting(!settings.Current.reducedHorrorLighting); RefreshSettingsValues(settings); },
                () => { settings.SetReducedHorrorLighting(!settings.Current.reducedHorrorLighting); RefreshSettingsValues(settings); });
            Text(card, "ReducedHorrorHint", "조명 깜빡임과 급격한 조도 변화를 완화합니다. (광과민성 배려)", 76, 616, 492, 28, 14.5f, Muted, TextAlignmentOptions.MidlineLeft);

            // Right top: Audio
            Panel(card, "AudioPanel", 628, 158, 540, 286, SubPanelBg);
            Panel(card, "AudioAccent", 628, 158, 540, 3, Brass);
            Text(card, "AudioHeader", "사운드 설정", 652, 174, 490, 36, 24, Brass, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);

            _masterValueText = CreateSliderRow(card, "RowMasterVol", "전체 볼륨", 652, 224, 492,
                0f, 1f, settings.Current.masterVolume,
                val => { settings.SetMasterVolume(val); RefreshSettingsValues(settings); });

            _bgmValueText = CreateSliderRow(card, "RowBgmVol", "배경음 볼륨", 652, 294, 492,
                0f, 1f, settings.Current.bgmVolume,
                val => { settings.SetBgmVolume(val); RefreshSettingsValues(settings); });

            _sfxValueText = CreateSliderRow(card, "RowSfxVol", "효과음 볼륨", 652, 364, 492,
                0f, 1f, settings.Current.sfxVolume,
                val => { settings.SetSfxVolume(val); RefreshSettingsValues(settings); });

            // Right bottom: Controls
            Panel(card, "ControlPanel", 628, 464, 540, 234, SubPanelBg);
            Panel(card, "ControlAccent", 628, 464, 540, 3, Brass);
            Text(card, "ControlHeader", "조작 설정", 652, 480, 490, 36, 24, Brass, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);

            _sensValueText = CreateSliderRow(card, "RowSensitivity", "마우스 감도", 652, 526, 492,
                0.05f, 0.45f, settings.Current.mouseSensitivity,
                val => { settings.SetMouseSensitivity(val); RefreshSettingsValues(settings); });

            _invertValueText = CreateCycleRow(card, "RowInvertY", "Y축 시점 반전", 652, 600, 492,
                () => { settings.SetInvertY(!settings.Current.invertY); RefreshSettingsValues(settings); },
                () => { settings.SetInvertY(!settings.Current.invertY); RefreshSettingsValues(settings); });

            // Footer buttons
            Panel(card, "BottomRule", 52, 718, 1116, 1, Rim);
            CreateActionButton(card, "BtnResetDefaults", "기본값 복원", 52, 736, 240, 52, () =>
            {
                settings.ResetToDefaults();
                ShowSettings(settings, onClose);
            }, false);
            CreateActionButton(card, "BtnCloseSettings", "적용 및 닫기   ·   Esc", 878, 736, 290, 52, onClose, true);

            RefreshSettingsValues(settings);
            KeepFadeOnTop();
        }

        internal void ShowControls(Action onClose)
        {
            ClearModal();
            _modalRoot = CreateStretchRoot("ControlsModal");
            Panel(_modalRoot, "ControlsScrim", 0, 0, 1920, 1080, new Color32(8, 9, 12, 224));

            RectTransform card = CreateCenteredCard(_modalRoot, "ControlsCard", 1220, 740, Brass);
            Text(card, "ControlsEyebrow", "INVESTIGATION MANUAL", 52, 34, 520, 28, 16, Brass);
            Text(card, "ControlsTitle", "조작 방법", 52, 64, 520, 56, 44, Ivory, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Text(card, "ControlsSubtitle", "해원호텔 현장 조사 및 사건 수첩 기본 조작 안내", 540, 82, 628, 34, 17, Muted, TextAlignmentOptions.MidlineRight);
            Panel(card, "TopRule", 52, 134, 1116, 1, Rim);

            // Left: Basic Controls
            Panel(card, "LeftPanel", 52, 158, 536, 480, SubPanelBg);
            Panel(card, "LeftAccent", 52, 158, 536, 3, Brass);
            Text(card, "LeftHeader", "기본 조작", 76, 176, 488, 38, 24, Brass, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);

            (string key, string desc)[] basics =
            {
                ("W A S D", "1인칭 이동"),
                ("마우스", "시점 조작 (설정에서 감도·Y축 반전 변경)"),
                ("E", "문서·단서 조사 및 상호작용"),
                ("N", "탐정 수첩 열기 / 닫기 (← → 파트 전환)"),
                ("1 ~ 4", "엘리베이터 내부에서 목적층 선택"),
                ("Esc", "열린 UI 우선 닫기 / 조사 중 일시정지")
            };
            for (int i = 0; i < basics.Length; i++)
            {
                float rowY = 230f + i * 64f;
                Panel(card, $"KeyBadge_{i}", 76, rowY, 126, 44, new Color32(46, 40, 34, 255));
                Panel(card, $"KeyRim_{i}", 76, rowY + 42, 126, 2, Brass);
                Text(card, $"KeyText_{i}", basics[i].key, 76, rowY, 126, 44, 18, Brass, TextAlignmentOptions.Center, FontStyles.Bold);
                Text(card, $"KeyDesc_{i}", basics[i].desc, 220, rowY, 346, 44, 19, Ivory, TextAlignmentOptions.MidlineLeft);
            }

            // Right: Investigation & Systems
            Panel(card, "RightPanel", 616, 158, 552, 480, SubPanelBg);
            Panel(card, "RightAccent", 616, 158, 552, 3, Brass);
            Text(card, "RightHeader", "금고 · 증거 대조 · 최종 보고서", 640, 176, 504, 38, 24, Brass, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);

            CreateGuideBlock(card, "GuideSafe", "금고 비밀번호 입력",
                "금고에 가까이 다가가 E키로 키패드를 엽니다.\n숫자키·넘패드·마우스로 4자리를 입력하고 Enter로 확인,\nBackspace로 삭제, Esc로 닫습니다.",
                640, 232, 504, 122);

            CreateGuideBlock(card, "GuideCompare", "탐정 수첩 및 증거 대조",
                "N키로 증거·용의자·증인·타임라인을 확인할 수 있습니다.\n연관 단서를 모두 확보하면 상단의 '증거 대조' 버튼이\n활성화되어 진술과 기록을 대조할 수 있습니다.",
                640, 368, 504, 122);

            CreateGuideBlock(card, "GuideReport", "최종 사건 보고서 작성",
                "필수 단서 18개를 모두 확보하면 1층 프런트 서류 또는\n수첩 내 R키로 최종 보고서를 열 수 있습니다.\n5개 문항의 결론과 확보한 근거를 선택해 제출합니다.",
                640, 504, 504, 122);

            Panel(card, "BottomRule", 52, 654, 1116, 1, Rim);
            CreateActionButton(card, "BtnCloseControls", "닫기   ·   Esc", 928, 670, 240, 52, onClose, true);

            KeepFadeOnTop();
        }

        internal void ShowCredits(Action onClose)
        {
            ClearModal();
            _modalRoot = CreateStretchRoot("CreditsModal");
            Panel(_modalRoot, "CreditsScrim", 0, 0, 1920, 1080, new Color32(6, 7, 10, 232));

            RectTransform card = CreateCenteredCard(_modalRoot, "CreditsCard", 1220, 800, Brass);
            Text(card, "CreditsEyebrow", "PRODUCTION CREDITS & ASSET LICENSES", 52, 34, 620, 28, 16, Brass);
            Text(card, "CreditsTitle", "제작 크레딧", 52, 64, 520, 56, 44, Ivory, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Text(card, "CreditsSubtitle", "THE LAST ROOM   ·   해원호텔 304호 미제살인사건", 560, 82, 608, 34, 17, Muted, TextAlignmentOptions.MidlineRight);
            Panel(card, "TopRule", 52, 134, 1116, 1, Rim);

            // Scrollable editorial credits container
            var scrollGo = new GameObject("CreditsScroll", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            var scrollRt = (RectTransform)scrollGo.transform;
            scrollRt.SetParent(card, false);
            scrollRt.anchorMin = scrollRt.anchorMax = scrollRt.pivot = new Vector2(0f, 1f);
            scrollRt.anchoredPosition = new Vector2(52f, -154f);
            scrollRt.sizeDelta = new Vector2(1116f, 540f);
            var sBg = scrollGo.GetComponent<Image>();
            sBg.sprite = _whiteSprite;
            sBg.color = SubPanelBg;

            var contentGo = new GameObject("CreditsBody", typeof(RectTransform), typeof(TextMeshProUGUI), typeof(ContentSizeFitter));
            var contentRt = (RectTransform)contentGo.transform;
            contentRt.SetParent(scrollRt, false);
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = new Vector2(0f, -20f);
            contentRt.sizeDelta = new Vector2(-56f, 0f);

            var tmp = contentGo.GetComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.fontSize = 18.5f;
            tmp.lineSpacing = 12f;
            tmp.color = Ivory;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.text =
                "<color=#CEAE6C><b>■ 게임 정보</b></color>\n" +
                "  타이틀: THE LAST ROOM (해원호텔 304호 미제살인사건)\n" +
                "  제작자: [제출 전 기입: 제작자 이름 / 소속]\n" +
                "  게임 엔진: Unity 6000.0.83f1  ·  Universal Render Pipeline (URP 17.0.4)  ·  New Input System (1.19.0)\n\n" +
                "<color=#CEAE6C><b>■ 외부 그래픽 에셋 (CC0 1.0 Universal — Public Domain)</b></color>\n" +
                "  출처: Poly Haven (https://polyhaven.com)\n" +
                "  • quatrefoil_jacquard_fabric, rough_linen, poly_wool_herringbone — colormass, Rico Cilliers\n" +
                "  • beige_wall_001 — Dimitrios Savva, Rico Cilliers\n" +
                "  • dirty_carpet — Rohit Seervi  |  granite_tile_02 — Charlotte Baglioni\n" +
                "  • american_walnut_veneer, ash_veneer — Jenelle van Heerden\n" +
                "  • brown_planks_05, brown_leather, metal_plate_02, metal_plate — Rob Tuytel\n\n" +
                "<color=#CEAE6C><b>■ 자체 제작 그래픽 및 3D 에셋</b></color>\n" +
                "  • 호텔 3D 메시 16종 (Assets/Meshes/Hotel/*.asset) 및 재사용 호텔 프리팹 25종 (Assets/Prefabs/Hotel/*.prefab)\n" +
                "  • URP MetallicGlossMap 변환 텍스처 및 404호 커튼 그림자 텍스처 (Tex_ShadowSilhouette404.png)\n" +
                "  • 탐정 수첩·문서 뷰어·익명 인물 실루엣·UI 절차적 텍스처 (NotebookVisualSkin)\n\n" +
                "<color=#CEAE6C><b>■ 사운드 및 음악 에셋 (외부 음원 미사용 · 프로젝트 자체 합성)</b></color>\n" +
                "  • Unity C# DSP 절차적 합성 파이프라인으로 제작한 오리지널 WAV 음원 60종 (Assets/Audio/)\n" +
                "  • 공간 환경음 7종 · BGM 8종 · 재질별 발소리 12종 · 상호작용/UI/금고/엘리베이터 SFX 23종 · 공포 이벤트 10종\n\n" +
                "<color=#CEAE6C><b>■ AI 개발 도구 활용 내역</b></color>\n" +
                "  • 기획 문서화, C# 시스템 구현 보조, 에셋 통합 및 Editor 자동화 검증 과정에서 AI 코딩 어시스턴트(Antigravity, Codex CLI)를 활용함.\n\n" +
                "<color=#CEAE6C><b>■ 라이선스 및 폰트 표기</b></color>\n" +
                "  • 외부 PBR 텍스처: CC0 1.0 Universal (상업·비상업 자유 이용, 저작자 표시 완료)\n" +
                "  • UI 한글 폰트: 프로젝트 내 기존 TextMeshPro 폰트 에셋 (Assets/Fonts/MalgunGothic_TMP.asset)";

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.viewport = scrollRt;
            sr.content = contentRt;
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 36f;

            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRt);
            sr.verticalNormalizedPosition = 1f;

            Panel(card, "BottomRule", 52, 712, 1116, 1, Rim);
            Text(card, "CreditsHint", "마우스 휠로 전체 내역을 확인할 수 있습니다.", 52, 730, 620, 44, 16, Muted);
            CreateActionButton(card, "BtnCloseCredits", "닫기   ·   Esc", 928, 728, 240, 52, onClose, true);

            KeepFadeOnTop();
        }

        internal void ShowConfirm(string title, string message, string confirmLabel, Action onCancel, Action onConfirm)
        {
            ClearModal();
            _modalRoot = CreateStretchRoot("ConfirmModal");
            Panel(_modalRoot, "ConfirmScrim", 0, 0, 1920, 1080, new Color32(6, 7, 10, 228));

            RectTransform card = CreateCenteredCard(_modalRoot, "ConfirmCard", 680, 320, Ember);
            Text(card, "ConfirmEyebrow", "CONFIRM ACTION", 44, 32, 592, 26, 15, Ember);
            Text(card, "ConfirmTitle", title, 44, 62, 592, 50, 34, Ivory, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Text(card, "ConfirmBody", message, 44, 126, 592, 92, 21, Muted, TextAlignmentOptions.TopLeft);
            Panel(card, "ConfirmRule", 44, 228, 592, 1, Rim);

            CreateActionButton(card, "BtnConfirmCancel", "취소", 44, 246, 276, 52, onCancel, false);
            CreateActionButton(card, "BtnConfirmAccept", confirmLabel, 356, 246, 280, 52, onConfirm, true, Ember);

            KeepFadeOnTop();
        }

        internal void ShowStartHud()
        {
            HideStartHud();
            var hudGo = new GameObject("StartHudBanner", typeof(RectTransform), typeof(CanvasGroup));
            _hudRoot = (RectTransform)hudGo.transform;
            _hudRoot.SetParent(_canvas.transform, false);
            _hudRoot.anchorMin = _hudRoot.anchorMax = _hudRoot.pivot = new Vector2(0f, 1f);
            _hudRoot.anchoredPosition = new Vector2(36f, -32f);
            _hudRoot.sizeDelta = new Vector2(680f, 114f);
            _hudGroup = hudGo.GetComponent<CanvasGroup>();
            _hudGroup.blocksRaycasts = false;
            _hudGroup.interactable = false;

            Panel(_hudRoot, "HudBg", 0, 0, 680, 114, new Color32(18, 17, 16, 218));
            Panel(_hudRoot, "HudAccent", 0, 0, 4, 114, Brass);
            Text(_hudRoot, "HudGoalEyebrow", "첫 조사 목표   ·   E00 의뢰인 편지 확보됨", 22, 14, 636, 26, 15, Brass, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Text(_hudRoot, "HudGoalBody", "1층 로비 프런트(장부·열쇠함)와 빨래방을 조사해 사건 기록을 확인하세요.", 22, 42, 636, 30, 18, Ivory);
            Text(_hudRoot, "HudKeys", "WASD 이동   ·   E 조사   ·   N 탐정 수첩   ·   1~4 엘리베이터   ·   Esc 일시정지", 22, 76, 636, 26, 15, Muted);

            KeepFadeOnTop();
        }

        private void RefreshSettingsValues(GameSettingsManager settings)
        {
            GameSettingsData d = settings.Current;
            if (_resValueText != null) _resValueText.text = $"{d.resolutionWidth} × {d.resolutionHeight}";
            if (_modeValueText != null) _modeValueText.text = d.fullscreen ? "전체 화면" : "창 모드";
            if (_qualityValueText != null)
            {
                string[] names = QualitySettings.names;
                string raw = (d.qualityLevel >= 0 && d.qualityLevel < names.Length) ? names[d.qualityLevel] : d.qualityLevel.ToString();
                _qualityValueText.text = raw == "Mobile" ? "보통 (Mobile)" : raw == "PC" ? "높음 (PC)" : raw;
            }
            if (_vsyncValueText != null) _vsyncValueText.text = d.vsync ? "켜기" : "끄기";
            if (_brightnessValueText != null) _brightnessValueText.text = $"{(d.brightness >= 0f ? "+" : "")}{d.brightness:0.00}";
            if (_masterValueText != null) _masterValueText.text = $"{Mathf.RoundToInt(d.masterVolume * 100f)}%";
            if (_bgmValueText != null) _bgmValueText.text = $"{Mathf.RoundToInt(d.bgmVolume * 100f)}%";
            if (_sfxValueText != null) _sfxValueText.text = $"{Mathf.RoundToInt(d.sfxVolume * 100f)}%";
            if (_sensValueText != null) _sensValueText.text = $"{d.mouseSensitivity:0.00}";
            if (_invertValueText != null) _invertValueText.text = d.invertY ? "켜기" : "끄기";
            if (_reducedHorrorValueText != null) _reducedHorrorValueText.text = d.reducedHorrorLighting ? "켜기" : "끄기";
        }

        private void CreateGuideBlock(Transform parent, string name, string heading, string body, float x, float y, float w, float h)
        {
            Panel(parent, name + "_Bg", x, y, w, h, new Color32(24, 22, 20, 210));
            Panel(parent, name + "_Bar", x, y, 3, h, Brass);
            Text(parent, name + "_Head", heading, x + 18, y + 10, w - 28, 30, 20, Brass, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            Text(parent, name + "_Body", body, x + 18, y + 42, w - 28, h - 48, 17.5f, Ivory, TextAlignmentOptions.TopLeft);
        }

        private TextMeshProUGUI CreateCycleRow(Transform parent, string name, string label, float x, float y, float w, Action onPrev, Action onNext)
        {
            Text(parent, name + "_Label", label, x, y, 220, 48, 20, Ivory, TextAlignmentOptions.MidlineLeft);
            float ctrlX = x + 228f;
            float ctrlW = w - 228f;
            Panel(parent, name + "_Box", ctrlX, y, ctrlW, 48, new Color32(22, 20, 18, 230));
            CreateMiniStepButton(parent, name + "_Prev", "◀", ctrlX, y, 48, 48, onPrev);
            CreateMiniStepButton(parent, name + "_Next", "▶", ctrlX + ctrlW - 48f, y, 48, 48, onNext);
            return Text(parent, name + "_Value", "", ctrlX + 50f, y, ctrlW - 100f, 48, 19, Brass, TextAlignmentOptions.Center, FontStyles.Bold);
        }

        private TextMeshProUGUI CreateSliderRow(Transform parent, string name, string label, float x, float y, float w,
            float min, float max, float initial, Action<float> onChanged)
        {
            Text(parent, name + "_Label", label, x, y, 220, 28, 19, Ivory, TextAlignmentOptions.MidlineLeft);
            TextMeshProUGUI valText = Text(parent, name + "_Value", "", x + w - 96f, y, 96, 28, 18, Brass, TextAlignmentOptions.MidlineRight, FontStyles.Bold);

            RectTransform sliderRt = Rect(name + "_Slider", parent, x, y + 32f, w, 24f);
            var slider = sliderRt.gameObject.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = false;
            slider.value = Mathf.Clamp(initial, min, max);

            // Track background
            var bgGo = new GameObject("Background", typeof(RectTransform), typeof(Image));
            var bgRt = (RectTransform)bgGo.transform;
            bgRt.SetParent(sliderRt, false);
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(1f, 0.5f);
            bgRt.sizeDelta = new Vector2(0f, 6f);
            var bgImg = bgGo.GetComponent<Image>();
            bgImg.sprite = _whiteSprite;
            bgImg.color = new Color32(58, 52, 46, 255);

            // Fill area (6px centered track matching Background)
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            var fillAreaRt = (RectTransform)fillArea.transform;
            fillAreaRt.SetParent(sliderRt, false);
            fillAreaRt.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRt.sizeDelta = new Vector2(0f, 6f);

            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            var fillRt = (RectTransform)fillGo.transform;
            fillRt.SetParent(fillAreaRt, false);
            Stretch(fillRt);
            var fillImg = fillGo.GetComponent<Image>();
            fillImg.sprite = _whiteSprite;
            fillImg.color = Brass;
            slider.fillRect = fillRt;

            // Handle area
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            var handleAreaRt = (RectTransform)handleArea.transform;
            handleAreaRt.SetParent(sliderRt, false);
            Stretch(handleAreaRt);
            handleAreaRt.offsetMin = new Vector2(8f, 0f);
            handleAreaRt.offsetMax = new Vector2(-8f, 0f);

            var handleGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            var handleRt = (RectTransform)handleGo.transform;
            handleRt.SetParent(handleAreaRt, false);
            handleRt.sizeDelta = new Vector2(16f, 22f);
            var handleImg = handleGo.GetComponent<Image>();
            handleImg.sprite = _whiteSprite;
            handleImg.color = Ivory;
            slider.targetGraphic = handleImg;
            slider.handleRect = handleRt;

            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return valText;
        }

        private void CreateMiniStepButton(Transform parent, string name, string symbol, float x, float y, float w, float h, Action onClick)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = ButtonNormal;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => { GameAudioRouter.PlayUiClick(); onClick?.Invoke(); });
            Text(rt, "Label", symbol, 0, 0, w, h, 18, Ivory, TextAlignmentOptions.Center);
        }

        private Button CreateMenuButton(Transform parent, string name, string title, string sub, float x, float y, float w, float h, Action onClick, bool primary)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = _whiteSprite;
            Color normBg = primary ? new Color32(46, 39, 30, 215) : MenuBtnNormal;
            bg.color = normBg;

            var accent = Panel(rt, "Accent", 0, 0, 4, h, Brass);
            accent.raycastTarget = false;

            TextMeshProUGUI label = Text(rt, "Label", title, 24, 0, w - 160f, h, 24, Ivory, TextAlignmentOptions.MidlineLeft,
                primary ? FontStyles.Bold : FontStyles.Normal);
            label.raycastTarget = false;

            TextMeshProUGUI subLabel = Text(rt, "SubLabel", sub, w - 196f, 0, 176f, h, 14, new Color32(206, 174, 108, 175), TextAlignmentOptions.MidlineRight);
            subLabel.raycastTarget = false;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var fx = rt.gameObject.AddComponent<MenuButtonFx>();
            fx.Configure(bg, accent, label, normBg, MenuBtnHover, Ivory, Brass, 10f);
            return btn;
        }

        private Button CreateActionButton(Transform parent, string name, string label, float x, float y, float w, float h, Action onClick, bool accentStyle, Color? overrideAccent = null)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = _whiteSprite;
            Color accentColor = overrideAccent ?? Brass;
            Color normBg = accentStyle ? accentColor : ButtonNormal;
            Color hovBg = accentStyle ? Color.Lerp(accentColor, Color.white, 0.16f) : ButtonHover;
            Color normText = accentStyle ? Ink : Ivory;
            Color hovText = accentStyle ? Ink : Brass;
            bg.color = normBg;

            Image bar = accentStyle ? null : Panel(rt, "Bar", 0, 0, 3, h, accentColor);
            if (bar != null) bar.raycastTarget = false;

            TextMeshProUGUI tmp = Text(rt, "Label", label, 0, 0, w, h, 20, normText, TextAlignmentOptions.Center,
                accentStyle ? FontStyles.Bold : FontStyles.Normal);
            tmp.raycastTarget = false;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var fx = rt.gameObject.AddComponent<MenuButtonFx>();
            fx.Configure(bg, bar, tmp, normBg, hovBg, normText, hovText, 0f);
            return btn;
        }

        private RectTransform CreateCenteredCard(Transform parent, string name, float width, float height, Color accent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(-width * 0.5f, height * 0.5f);
            rt.sizeDelta = new Vector2(width, height);

            // Outer rim + inner body + top accent bar
            Panel(rt, "Rim", -1, -1, width + 2, height + 2, Rim);
            Panel(rt, "Body", 0, 0, width, height, CardBg);
            Panel(rt, "TopAccent", 0, 0, width, 4, accent);
            return rt;
        }

        private RectTransform CreateStretchRoot(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(_canvas.transform, false);
            Stretch(rt);
            return rt;
        }

        private void EnsureFadeOverlay()
        {
            if (_fadeOverlay != null || _canvas == null) return;
            var go = new GameObject("FlowFadeOverlay", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(_canvas.transform, false);
            Stretch(rt);
            _fadeOverlay = go.GetComponent<Image>();
            _fadeOverlay.sprite = _whiteSprite;
            _fadeOverlay.color = new Color(0.03f, 0.03f, 0.04f, 0f);
            _fadeOverlay.raycastTarget = false;
        }

        private void KeepFadeOnTop()
        {
            if (_fadeOverlay != null)
            {
                _fadeOverlay.transform.SetAsLastSibling();
            }
        }

        private static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private Image Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = color;
            return img;
        }

        private TextMeshProUGUI Text(Transform parent, string name, string value, float x, float y, float w, float h,
            float size, Color color, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft, FontStyles style = FontStyles.Normal)
        {
            RectTransform rt = Rect(name, parent, x, y, w, h);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.text = value;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        private static Sprite CreateSolidSprite()
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color[] px = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }

        private static Sprite CreateLeftGradientSprite()
        {
            const int w = 256;
            var tex = new Texture2D(w, 2, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                // Smooth editorial gradient: opaque on far left, gently revealing 3D lobby on right
                float a;
                if (t < 0.30f) a = Mathf.Lerp(0.92f, 0.78f, t / 0.30f);
                else if (t < 0.65f) a = Mathf.Lerp(0.78f, 0.24f, (t - 0.30f) / 0.35f);
                else a = Mathf.Lerp(0.24f, 0.14f, (t - 0.65f) / 0.35f);
                Color c = new Color(0.055f, 0.055f, 0.068f, a);
                tex.SetPixel(x, 0, c);
                tex.SetPixel(x, 1, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, 2), new Vector2(0.5f, 0.5f));
        }
    }
}
