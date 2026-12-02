using ArSL.Data;
using ArSL.Features.Learn;
using ArSL.Features.Quiz;
using ArSL.Features.Stats;
using ArSL.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ArSL.Core
{
    public enum AppSection
    {
        Home,
        Learn,
        Quiz,
        Stats
    }

    /// <summary>
    /// Root MonoBehaviour for Sign Language Learning System (SLLS) (Option 1 Light Modern UI with Right-Hand Sidebar):
    /// Orchestrates Home Dashboard, Learn (30 Letters & Numbers 0-9, Days, Family), and Interactive Quizzes.
    /// </summary>
    public class ArSLAppController : MonoBehaviour
    {
        private SignDatabaseService _db;
        private ProgressManager _progress;

        private GameObject _homePanel;
        private GameObject _learnPanel;
        private GameObject _quizPanel;
        private GameObject _statsPanel;
        private GameObject _aboutModal;

        private LearnModuleController _learnController;
        private QuizModuleController _quizController;
        private StatsModuleController _statsController;

        private Button _navHomeBtn;
        private Button _navLearnBtn;
        private Button _navQuizBtn;
        private Button _navStatsBtn;

        private Text _sidebarStatsText;
        private RectTransform _safeAreaRoot;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;
        private AppSection _currentSection = AppSection.Home;

        private bool _initialized;

        private void Start()
        {
            InitializeApp();
        }

        public void InitializeApp()
        {
            if (_initialized) return;
            _initialized = true;

            ConfigurePlatformDisplay();

            _db = SignDatabaseService.LoadDefault();
            _progress = new ProgressManager();
            _progress.OnProgressChanged += RefreshHomeStats;

            EnsureCameraAndEventSystem();
            Canvas canvas = EnsureRootCanvas();
            BuildOption1ShellUI(canvas.transform);
            ApplySafeAreaIfNeeded(force: true);

            ShowSection(AppSection.Home);
            RefreshHomeStats();
        }

        private static void ConfigurePlatformDisplay()
        {
#if UNITY_ANDROID || UNITY_IOS
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
#endif
        }

        private void Update()
        {
            if (!_initialized) return;

            ApplySafeAreaIfNeeded(force: false);

            if (WasBackPressed())
            {
                if (_aboutModal != null && _aboutModal.activeSelf)
                    ShowAboutModal(false);
                else if (_currentSection != AppSection.Home)
                    ShowSection(AppSection.Home);
#if UNITY_ANDROID && !UNITY_EDITOR
                else
                    Application.Quit();
#endif
            }
        }

        private static bool WasBackPressed()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        private void ApplySafeAreaIfNeeded(bool force)
        {
            if (_safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
                return;

            Rect safe = Screen.safeArea;
            Vector2Int size = new Vector2Int(Screen.width, Screen.height);
            if (!force && safe == _lastSafeArea && size == _lastScreenSize)
                return;

            _lastSafeArea = safe;
            _lastScreenSize = size;

            Vector2 anchorMin = new Vector2(safe.xMin / size.x, safe.yMin / size.y);
            Vector2 anchorMax = new Vector2(safe.xMax / size.x, safe.yMax / size.y);
            _safeAreaRoot.anchorMin = anchorMin;
            _safeAreaRoot.anchorMax = anchorMax;
            _safeAreaRoot.offsetMin = Vector2.zero;
            _safeAreaRoot.offsetMax = Vector2.zero;
        }

        private static void EnsureCameraAndEventSystem()
        {
            if (Camera.main == null)
            {
                GameObject camGo = new GameObject("Main Camera", typeof(Camera));
                camGo.tag = "MainCamera";
                Camera cam = camGo.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = UiTheme.BgPage;
            }
            else
            {
                Camera.main.backgroundColor = UiTheme.BgPage;
            }

            EnsureEventSystem();
        }

        public static void EnsureEventSystem()
        {
#if UNITY_2023_1_OR_NEWER
            if (FindFirstObjectByType<EventSystem>() != null)
#else
            if (FindObjectOfType<EventSystem>() != null)
#endif
                return;

            GameObject es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            System.Type inputModuleType = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (inputModuleType != null)
                es.AddComponent(inputModuleType);
            else
                es.AddComponent<StandaloneInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private Canvas EnsureRootCanvas()
        {
            Canvas existing = GetComponentInChildren<Canvas>();
            if (existing != null) return existing;

            GameObject canvasGo = new GameObject("SLLS_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        private void BuildOption1ShellUI(Transform canvasTransform)
        {
            Image rootBg = UiTheme.CreatePanel("Background", canvasTransform, UiTheme.BgPage);
            UiTheme.StretchFill(rootBg.rectTransform);

            _safeAreaRoot = UiTheme.CreateRect("SafeAreaRoot", rootBg.transform);
            UiTheme.StretchFill(_safeAreaRoot);

            // Right-Hand Navigation Sidebar (252px wide)
            Image sidebar = UiTheme.CreatePanel("RightSidebar", _safeAreaRoot, UiTheme.CardWhite);
            sidebar.rectTransform.anchorMin = new Vector2(1, 0);
            sidebar.rectTransform.anchorMax = new Vector2(1, 1);
            sidebar.rectTransform.pivot = new Vector2(1, 0.5f);
            sidebar.rectTransform.sizeDelta = new Vector2(252f, 0);

            Image divider = UiTheme.CreatePanel("SidebarBorder", sidebar.transform, UiTheme.BorderLight);
            divider.rectTransform.anchorMin = new Vector2(0, 0);
            divider.rectTransform.anchorMax = new Vector2(0, 1);
            divider.rectTransform.pivot = new Vector2(0, 0.5f);
            divider.rectTransform.sizeDelta = new Vector2(1.5f, 0);

            VerticalLayoutGroup sideVlg = sidebar.gameObject.AddComponent<VerticalLayoutGroup>();
            sideVlg.padding = new RectOffset(18, 18, 24, 20);
            sideVlg.spacing = 12f;
            sideVlg.childForceExpandWidth = true;
            sideVlg.childForceExpandHeight = false;

            Image brandCard = UiTheme.CreateRoundedCard("BrandBadge", sidebar.transform, UiTheme.SoftBlueTint, radius: 16, withShadow: false, withBorder: false);
            brandCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 84f;
            VerticalLayoutGroup bvlg = brandCard.gameObject.AddComponent<VerticalLayoutGroup>();
            bvlg.padding = new RectOffset(12, 12, 10, 10);
            bvlg.spacing = 2f;

            Text appBrand = UiTheme.CreateArabicText("AppBrand", brandCard.transform, "SLLS", 28, TextAnchor.MiddleCenter, UiTheme.PrimaryBlue, FontStyle.Bold);
            appBrand.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

            Text appSub = UiTheme.CreateArabicText("AppSub", brandCard.transform, "Sign Language Learning System", 12, TextAnchor.MiddleCenter, UiTheme.TextMuted, FontStyle.Bold);
            appSub.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

            UiTheme.CreateRect("SpacerTop", sidebar.transform).gameObject.AddComponent<LayoutElement>().preferredHeight = 8f;

            _navHomeBtn = UiTheme.CreateButton("NavHome", sidebar.transform, "الرئيسية", UiTheme.PrimaryBlue, () => ShowSection(AppSection.Home), 18, Color.white, 14);
            _navHomeBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;

            _navLearnBtn = UiTheme.CreateButton("NavLearn", sidebar.transform, "الدروس والتعلّم", UiTheme.CardWhite, () => ShowSection(AppSection.Learn), 18, UiTheme.TextDark, 14);
            _navLearnBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;

            _navQuizBtn = UiTheme.CreateButton("NavQuiz", sidebar.transform, "الاختبارات والتدريب", UiTheme.CardWhite, () => ShowSection(AppSection.Quiz), 18, UiTheme.TextDark, 14);
            _navQuizBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;

            _navStatsBtn = UiTheme.CreateButton("NavStats", sidebar.transform, "الإحصائيات والمستوى", UiTheme.CardWhite, () => ShowSection(AppSection.Stats), 18, UiTheme.TextDark, 14);
            _navStatsBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 54f;

            UiTheme.CreateRect("FlexSpacer", sidebar.transform).gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            Image sideStatsCard = UiTheme.CreateRoundedCard("SidebarStats", sidebar.transform, UiTheme.PreviewSurface, radius: 16, withShadow: false, withBorder: true);
            sideStatsCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 104f;
            Button sideStatsBtn = sideStatsCard.gameObject.AddComponent<Button>();
            sideStatsBtn.targetGraphic = sideStatsCard;
            sideStatsBtn.onClick.AddListener(() => ShowSection(AppSection.Stats));
            _sidebarStatsText = UiTheme.CreateArabicText("SideStatsText", sideStatsCard.transform, string.Empty, 15, TextAnchor.MiddleCenter, UiTheme.TextDark, FontStyle.Bold);
            UiTheme.StretchFill(_sidebarStatsText.rectTransform, 10f);

            RectTransform contentRoot = UiTheme.CreateRect("ContentContainer", _safeAreaRoot);
            contentRoot.anchorMin = Vector2.zero;
            contentRoot.anchorMax = Vector2.one;
            contentRoot.offsetMin = Vector2.zero;
            contentRoot.offsetMax = new Vector2(-254f, 0);

            _homePanel = BuildHomePanel(contentRoot);

            _learnPanel = UiTheme.CreateRect("LearnSection", contentRoot).gameObject;
            UiTheme.StretchFill(_learnPanel.GetComponent<RectTransform>());
            _learnController = _learnPanel.AddComponent<LearnModuleController>();
            _learnController.BuildUI(_learnPanel.transform, _db, _progress, category =>
            {
                ShowSection(AppSection.Quiz);
                _quizController.StartQuizForCategory(category);
            });

            _quizPanel = UiTheme.CreateRect("QuizSection", contentRoot).gameObject;
            UiTheme.StretchFill(_quizPanel.GetComponent<RectTransform>());
            _quizController = _quizPanel.AddComponent<QuizModuleController>();
            _quizController.BuildUI(_quizPanel.transform, _db, _progress);

            _statsPanel = UiTheme.CreateRect("StatsSection", contentRoot).gameObject;
            UiTheme.StretchFill(_statsPanel.GetComponent<RectTransform>());
            _statsController = _statsPanel.AddComponent<StatsModuleController>();
            _statsController.BuildUI(_statsPanel.transform, _db, _progress, tab =>
            {
                ShowSection(AppSection.Learn);
                _learnController.SelectTab(tab);
            });

            _aboutModal = BuildAboutModal(canvasTransform);
        }

        private GameObject BuildHomePanel(Transform parent)
        {
            RectTransform home = UiTheme.CreateRect("HomeSection", parent);
            UiTheme.StretchFill(home, 22f);

            VerticalLayoutGroup vlg = home.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Image hero = UiTheme.CreateRoundedCard("HeroCard", home, UiTheme.CardWhite, radius: 22);
            hero.gameObject.AddComponent<LayoutElement>().preferredHeight = 296f;

            RectTransform heroInner = UiTheme.CreateRect("HeroInner", hero.transform);
            UiTheme.StretchFill(heroInner, 18f);

            // Corner Info & Team button (Top-Left of Home Hero)
            Button aboutBtn = UiTheme.CreateButton("AboutProjectBtn", heroInner, "عن المشروع والفريق", UiTheme.SoftBlueTint, () => ShowAboutModal(true), 14, UiTheme.PrimaryBlue, 12);
            RectTransform aboutRect = aboutBtn.GetComponent<RectTransform>();
            aboutRect.anchorMin = new Vector2(0f, 0.84f);
            aboutRect.anchorMax = new Vector2(0.24f, 1f);
            aboutRect.offsetMin = Vector2.zero;
            aboutRect.offsetMax = Vector2.zero;

            // Clean Brand Logo Showcase (no sign photos on Home)
            Image logoBox = UiTheme.CreateRoundedCard("HeroLogoBox", heroInner, UiTheme.PreviewSurface, radius: 18, withShadow: false, withBorder: true);
            logoBox.rectTransform.anchorMin = new Vector2(0f, 0.02f);
            logoBox.rectTransform.anchorMax = new Vector2(0.36f, 0.80f);
            logoBox.rectTransform.offsetMin = Vector2.zero;
            logoBox.rectTransform.offsetMax = Vector2.zero;

            Image logoImg = UiTheme.CreatePanel("SllsLogo", logoBox.transform, Color.white);
            logoImg.preserveAspect = true;
            UiTheme.StretchFill(logoImg.rectTransform, 18f);
            Sprite logoSprite = Resources.Load<Sprite>("Branding/slls_logo");
            if (logoSprite == null)
            {
                Texture2D tex = Resources.Load<Texture2D>("Branding/slls_logo");
                if (tex != null)
                    logoSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
            if (logoSprite != null)
            {
                logoImg.sprite = logoSprite;
            }
            else
            {
                logoImg.gameObject.SetActive(false);
                Text fallbackLogo = UiTheme.CreateArabicText("LogoFallback", logoBox.transform, "SLLS", 46, TextAnchor.MiddleCenter, UiTheme.PrimaryBlue, FontStyle.Bold);
                UiTheme.StretchFill(fallbackLogo.rectTransform, 12f);
            }

            RectTransform heroInfo = UiTheme.CreateRect("HeroInfo", heroInner);
            heroInfo.anchorMin = new Vector2(0.39f, 0.04f);
            heroInfo.anchorMax = new Vector2(1f, 0.96f);
            heroInfo.offsetMin = Vector2.zero;
            heroInfo.offsetMax = Vector2.zero;

            VerticalLayoutGroup hivlg = heroInfo.gameObject.AddComponent<VerticalLayoutGroup>();
            hivlg.spacing = 12f;
            hivlg.childForceExpandWidth = true;
            hivlg.childForceExpandHeight = false;

            Image pillTag = UiTheme.CreateRoundedCard("HeroPill", heroInfo, UiTheme.SoftBlueTint, radius: 12, withShadow: false, withBorder: false);
            pillTag.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
            Text pillTxt = UiTheme.CreateArabicText("PillTxt", pillTag.transform, "SLLS — نظام تعليم لغة الإشارة العربية", 16, TextAnchor.MiddleCenter, UiTheme.PrimaryBlue, FontStyle.Bold);
            UiTheme.StretchFill(pillTxt.rectTransform, 4f);

            Text heroTitle = UiTheme.CreateArabicText("HeroTitle", heroInfo, "Sign Language Learning System (SLLS)", 24, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            heroTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;

            Text heroDesc = UiTheme.CreateArabicText("HeroDesc", heroInfo,
                "لغة الإشارة جسر للتواصل — نحو عالم بلا حواجز",
                20, TextAnchor.MiddleRight, UiTheme.TextMuted, FontStyle.Bold);
            heroDesc.gameObject.AddComponent<LayoutElement>().preferredHeight = 64f;

            RectTransform ctaRow = UiTheme.CreateRect("CtaRow", heroInfo);
            ctaRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            HorizontalLayoutGroup ctaHlg = ctaRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ctaHlg.spacing = 12f;
            ctaHlg.childForceExpandWidth = true;
            ctaHlg.childForceExpandHeight = true;

            UiTheme.CreateButton("HeroQuizBtn", ctaRow, "تحدي الاختبارات", UiTheme.MintEmerald, () => ShowSection(AppSection.Quiz), 17, Color.white, 14);
            UiTheme.CreateButton("HeroLearnBtn", ctaRow, "ابدأ الدروس الآن", UiTheme.PrimaryBlue, () => ShowSection(AppSection.Learn), 17, Color.white, 14);

            // Clean 4x2 Module Cards Grid (Learn + Quizzes)
            RectTransform cardsRow = UiTheme.CreateRect("QuickCardsRow", home);
            LayoutElement rowLe = cardsRow.gameObject.AddComponent<LayoutElement>();
            rowLe.preferredHeight = 250f;
            rowLe.flexibleHeight = 1f;

            GridLayoutGroup grid = cardsRow.gameObject.AddComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.spacing = new Vector2(12f, 12f);
            grid.cellSize = new Vector2(232f, 118f);
            grid.childAlignment = TextAnchor.MiddleCenter;

            CreateHomeCard(cardsRow, "العائلة (9)", "فيديوهات إشارات الأسرة", UiTheme.MintEmerald, () =>
            {
                ShowSection(AppSection.Learn);
                _learnController.SelectTab(LearnTab.Family);
            });

            CreateHomeCard(cardsRow, "أيام الأسبوع (7)", "السبت إلى الجمعة بالصور", UiTheme.PrimaryBlue, () =>
            {
                ShowSection(AppSection.Learn);
                _learnController.SelectTab(LearnTab.Days);
            });

            CreateHomeCard(cardsRow, "الأرقام (0 - 9)", "الأرقام الأساسية بالصور", UiTheme.MintEmerald, () =>
            {
                ShowSection(AppSection.Learn);
                _learnController.SelectTab(LearnTab.Numbers);
            });

            CreateHomeCard(cardsRow, "الحروف الأبجدية", "30 حرفاً بصور حقيقية", UiTheme.PrimaryBlue, () =>
            {
                ShowSection(AppSection.Learn);
                _learnController.SelectTab(LearnTab.Letters);
            });

            CreateHomeCard(cardsRow, "اختبار العائلة", "تعرّف على إشارة الفيديو", UiTheme.PrimaryBlue, () =>
            {
                ShowSection(AppSection.Quiz);
                _quizController.StartQuiz(QuizMode.Family);
            });

            CreateHomeCard(cardsRow, "اختبار أيام الأسبوع", "تحدي الأيام السبعة", UiTheme.MintEmerald, () =>
            {
                ShowSection(AppSection.Quiz);
                _quizController.StartQuiz(QuizMode.Days);
            });

            CreateHomeCard(cardsRow, "اختبار الحروف والأرقام", "تقييم بصري تفاعلي", UiTheme.PrimaryBlue, () =>
            {
                ShowSection(AppSection.Quiz);
                _quizController.StartQuiz(QuizMode.Letters);
            });

            CreateHomeCard(cardsRow, "تحدي كتابة الاسم", "رتّب إشارات اسمك", UiTheme.MintEmerald, () =>
            {
                ShowSection(AppSection.Quiz);
                _quizController.StartQuiz(QuizMode.SpellName);
            });

            return home.gameObject;
        }

        private void ShowAboutModal(bool show)
        {
            if (_aboutModal != null)
                _aboutModal.SetActive(show);
        }

        private GameObject BuildAboutModal(Transform canvasTransform)
        {
            Image overlay = UiTheme.CreatePanel("AboutOverlay", canvasTransform, new Color(0.059f, 0.090f, 0.165f, 0.50f));
            UiTheme.StretchFill(overlay.rectTransform);
            Button dismissBtn = overlay.gameObject.AddComponent<Button>();
            dismissBtn.transition = Selectable.Transition.None;
            dismissBtn.onClick.AddListener(() => ShowAboutModal(false));

            Image dialog = UiTheme.CreateRoundedCard("AboutDialog", overlay.transform, UiTheme.CardWhite, radius: 22);
            dialog.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            dialog.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            dialog.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            dialog.rectTransform.sizeDelta = new Vector2(680f, 575f);

            // Prevent clicks inside the white card from closing the overlay
            dialog.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;

            VerticalLayoutGroup vlg = dialog.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(22, 22, 18, 18);
            vlg.spacing = 12f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            RectTransform headerRow = UiTheme.CreateRect("AboutHeader", dialog.transform);
            headerRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 46f;

            Button closeBtn = UiTheme.CreateButton("CloseAboutBtn", headerRow, "✕ إغلاق", UiTheme.SoftRedTint, () => ShowAboutModal(false), 15, UiTheme.ErrorRed, 12);
            RectTransform closeRect = closeBtn.GetComponent<RectTransform>();
            closeRect.anchorMin = new Vector2(0f, 0.05f);
            closeRect.anchorMax = new Vector2(0.22f, 0.95f);
            closeRect.offsetMin = Vector2.zero;
            closeRect.offsetMax = Vector2.zero;

            Text headerTitle = UiTheme.CreateArabicText("AboutTitle", headerRow, "عن المشروع وفريق العمل", 22, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            headerTitle.rectTransform.anchorMin = new Vector2(0.24f, 0f);
            headerTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            headerTitle.rectTransform.offsetMin = Vector2.zero;
            headerTitle.rectTransform.offsetMax = Vector2.zero;

            Image infoCard = UiTheme.CreateRoundedCard("ProjectInfoBox", dialog.transform, UiTheme.SoftBlueTint, radius: 14, withShadow: false, withBorder: false);
            infoCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 156f;
            Text infoTxt = UiTheme.CreateArabicText("ProjectInfoTxt", infoCard.transform,
                "هذا برنامج يعلّم لغة الإشارة المصرية مثل\n" +
                "(الحروف والأرقام وأيام الأسبوع والأسرة).\n" +
                "يهدف لكسر حاجز التواصل مع الصم وضعاف السمع،\n" +
                "ويوفّر تدريبات بصرية تفاعلية متدرّجة بدون صوت،\n" +
                "مع تقييم ذاتي مستمر وحفظ للمستوى بدون إنترنت.",
                14, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            UiTheme.StretchFill(infoTxt.rectTransform, 14f);

            Text teamHeading = UiTheme.CreateArabicText("TeamHeading", dialog.transform, "أعضاء فريق العمل (7 أعضاء):", 18, TextAnchor.MiddleRight, UiTheme.PrimaryBlue, FontStyle.Bold);
            teamHeading.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            Image teamBox = UiTheme.CreateRoundedCard("TeamListBox", dialog.transform, UiTheme.PreviewSurface, radius: 14, withShadow: false, withBorder: true);
            teamBox.gameObject.AddComponent<LayoutElement>().preferredHeight = 250f;
            Text teamTxt = UiTheme.CreateArabicText("TeamNamesTxt", teamBox.transform,
                "1. عبدالرحمن رافت احمد\n" +
                "2. عبدالعزيز جمال عبدالعزيز\n" +
                "3. محمد علي محمد\n" +
                "4. محمود يحيي سيد\n" +
                "5. عبدالله مصطفى أحمد\n" +
                "6. معتز حمدي عباس\n" +
                "7. محمد عبد الخالق محمد",
                17, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            UiTheme.StretchFill(teamTxt.rectTransform, 14f);

            overlay.gameObject.SetActive(false);
            return overlay.gameObject;
        }

        private static void CreateHomeCard(Transform parent, string title, string subtitle, Color accentColor, UnityEngine.Events.UnityAction onClick)
        {
            Image card = UiTheme.CreateRoundedCard($"Card_{title}", parent, UiTheme.CardWhite, radius: 18);
            Button btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = card;
            btn.onClick.AddListener(onClick);

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 12, 12);
            vlg.spacing = 6f;

            Text t = UiTheme.CreateArabicText("Title", card.transform, title, 19, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            Text sub = UiTheme.CreateArabicText("Subtitle", card.transform, subtitle, 14, TextAnchor.MiddleRight, UiTheme.TextMuted);
            sub.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;

            Image bar = UiTheme.CreateRoundedCard("AccentBar", card.transform, accentColor, radius: 4, withShadow: false, withBorder: false);
            bar.gameObject.AddComponent<LayoutElement>().preferredHeight = 7f;
        }

        public void ShowSection(AppSection section)
        {
            _currentSection = section;
            if (section != AppSection.Learn)
                _learnController?.StopVideoPlayback();
            if (section != AppSection.Quiz)
                _quizController?.StopVideoPlayback();

            _homePanel.SetActive(section == AppSection.Home);
            _learnPanel.SetActive(section == AppSection.Learn);
            _quizPanel.SetActive(section == AppSection.Quiz);
            _statsPanel.SetActive(section == AppSection.Stats);

            if (section == AppSection.Learn)
                _learnController?.RefreshView();
            if (section == AppSection.Stats)
                _statsController?.RefreshStats();

            SetNavPill(_navHomeBtn, section == AppSection.Home);
            SetNavPill(_navLearnBtn, section == AppSection.Learn);
            SetNavPill(_navQuizBtn, section == AppSection.Quiz);
            SetNavPill(_navStatsBtn, section == AppSection.Stats);
        }

        private static void SetNavPill(Button btn, bool active)
        {
            UiTheme.SetButtonColors(
                btn,
                active ? UiTheme.PrimaryBlue : UiTheme.CardWhite,
                active ? Color.white : UiTheme.TextDark);
        }

        private void RefreshHomeStats()
        {
            if (_progress == null || _db == null) return;

            int totalSigns = _db.Letters.Count + _db.Numbers.Count + _db.Days.Count + _db.Family.Count;
            string sideStats = $"تقدمك\n{_progress.LearnedCount} / {totalSigns} إشارة\nالدقة: {_progress.OverallAccuracyPercent:0}%";
            UiTheme.SetArabicText(_sidebarStatsText, sideStats);

            if (_statsController != null)
                _statsController.RefreshStats();
        }

        private void OnDestroy()
        {
            if (_progress != null)
                _progress.OnProgressChanged -= RefreshHomeStats;
        }
    }
}
