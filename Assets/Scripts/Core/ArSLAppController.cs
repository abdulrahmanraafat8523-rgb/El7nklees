using ArSL.Data;
using ArSL.Features.Learn;
using ArSL.Features.Quiz;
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
        Quiz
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

        private LearnModuleController _learnController;
        private QuizModuleController _quizController;

        private Button _navHomeBtn;
        private Button _navLearnBtn;
        private Button _navQuizBtn;

        private Text _sidebarStatsText;
        private Text _homeStatsText;

        private bool _initialized;

        private void Start()
        {
            InitializeApp();
        }

        public void InitializeApp()
        {
            if (_initialized) return;
            _initialized = true;

            _db = SignDatabaseService.LoadDefault();
            _progress = new ProgressManager();
            _progress.OnProgressChanged += RefreshHomeStats;

            EnsureCameraAndEventSystem();
            Canvas canvas = EnsureRootCanvas();
            BuildOption1ShellUI(canvas.transform);

            ShowSection(AppSection.Home);
            RefreshHomeStats();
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

            // Right-Hand Navigation Sidebar (252px wide)
            Image sidebar = UiTheme.CreatePanel("RightSidebar", rootBg.transform, UiTheme.CardWhite);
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

            UiTheme.CreateRect("FlexSpacer", sidebar.transform).gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

            Image sideStatsCard = UiTheme.CreateRoundedCard("SidebarStats", sidebar.transform, UiTheme.PreviewSurface, radius: 16, withShadow: false, withBorder: true);
            sideStatsCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 104f;
            _sidebarStatsText = UiTheme.CreateArabicText("SideStatsText", sideStatsCard.transform, string.Empty, 15, TextAnchor.MiddleCenter, UiTheme.TextDark, FontStyle.Bold);
            UiTheme.StretchFill(_sidebarStatsText.rectTransform, 10f);

            RectTransform contentRoot = UiTheme.CreateRect("ContentContainer", rootBg.transform);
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

            Image showcaseBox = UiTheme.CreateRoundedCard("HeroShowcaseBox", heroInner, UiTheme.PreviewSurface, radius: 18, withShadow: false, withBorder: true);
            showcaseBox.rectTransform.anchorMin = new Vector2(0f, 0.02f);
            showcaseBox.rectTransform.anchorMax = new Vector2(0.42f, 0.98f);
            showcaseBox.rectTransform.offsetMin = Vector2.zero;
            showcaseBox.rectTransform.offsetMax = Vector2.zero;

            GridLayoutGroup sampleGrid = showcaseBox.gameObject.AddComponent<GridLayoutGroup>();
            sampleGrid.padding = new RectOffset(14, 14, 14, 14);
            sampleGrid.spacing = new Vector2(10f, 10f);
            sampleGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            sampleGrid.constraintCount = 2;
            sampleGrid.cellSize = new Vector2(165f, 108f);
            sampleGrid.childAlignment = TextAnchor.MiddleCenter;

            AddHeroSamplePhoto(showcaseBox.transform, _db.FindCharacterSign("ا"));
            AddHeroSamplePhoto(showcaseBox.transform, _db.FindCharacterSign("ب"));
            AddHeroSamplePhoto(showcaseBox.transform, _db.FindCharacterSign("1"));
            AddHeroSamplePhoto(showcaseBox.transform, _db.FindCharacterSign("5"));

            RectTransform heroInfo = UiTheme.CreateRect("HeroInfo", heroInner);
            heroInfo.anchorMin = new Vector2(0.45f, 0.04f);
            heroInfo.anchorMax = new Vector2(1f, 0.96f);
            heroInfo.offsetMin = Vector2.zero;
            heroInfo.offsetMax = Vector2.zero;

            VerticalLayoutGroup hivlg = heroInfo.gameObject.AddComponent<VerticalLayoutGroup>();
            hivlg.spacing = 12f;
            hivlg.childForceExpandWidth = true;
            hivlg.childForceExpandHeight = false;

            Image pillTag = UiTheme.CreateRoundedCard("HeroPill", heroInfo, UiTheme.SoftBlueTint, radius: 12, withShadow: false, withBorder: false);
            pillTag.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
            Text pillTxt = UiTheme.CreateArabicText("PillTxt", pillTag.transform, "أهلاً بك في SLLS — نظام تعليم لغة الإشارة العربية", 16, TextAnchor.MiddleCenter, UiTheme.PrimaryBlue, FontStyle.Bold);
            UiTheme.StretchFill(pillTxt.rectTransform, 4f);

            Text heroTitle = UiTheme.CreateArabicText("HeroTitle", heroInfo, "تعلّم الحروف والأرقام والأيام والعائلة", 26, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            heroTitle.gameObject.AddComponent<LayoutElement>().preferredHeight = 42f;

            Text heroDesc = UiTheme.CreateArabicText("HeroDesc", heroInfo,
                "تصفّح صور الحروف الـ 30 والأرقام وأيام الأسبوع وفيديوهات أفراد العائلة مع شرح واضح، واختبر مستواك عبر اختبارات تفاعلية وتحدي كتابة الأسماء بدون صوت.",
                17, TextAnchor.MiddleRight, UiTheme.TextMuted);
            heroDesc.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;

            RectTransform ctaRow = UiTheme.CreateRect("CtaRow", heroInfo);
            ctaRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            HorizontalLayoutGroup ctaHlg = ctaRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ctaHlg.spacing = 12f;
            ctaHlg.childForceExpandWidth = true;
            ctaHlg.childForceExpandHeight = true;

            UiTheme.CreateButton("HeroQuizBtn", ctaRow, "تحدي الاختبارات", UiTheme.MintEmerald, () => ShowSection(AppSection.Quiz), 17, Color.white, 14);
            UiTheme.CreateButton("HeroLearnBtn", ctaRow, "ابدأ الدروس الآن", UiTheme.PrimaryBlue, () => ShowSection(AppSection.Learn), 17, Color.white, 14);

            Image statsCard = UiTheme.CreateRoundedCard("StatsCard", home, UiTheme.CardWhite, radius: 16);
            statsCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
            _homeStatsText = UiTheme.CreateArabicText("StatsText", statsCard.transform, string.Empty, 18, TextAnchor.MiddleCenter, UiTheme.TextDark, FontStyle.Bold);
            UiTheme.StretchFill(_homeStatsText.rectTransform, 10f);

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

        private static void AddHeroSamplePhoto(Transform parent, SignEntry entry)
        {
            Image card = UiTheme.CreateRoundedCard($"Sample_{entry?.id}", parent, UiTheme.CardWhite, radius: 12, withShadow: true, withBorder: true);
            Image img = UiTheme.CreatePanel("Photo", card.transform, Color.white);
            img.preserveAspect = true;
            img.sprite = SignVisualProvider.GetSignSprite(entry);
            UiTheme.StretchFill(img.rectTransform, 6f);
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
            if (section != AppSection.Learn)
                _learnController?.StopVideoPlayback();
            if (section != AppSection.Quiz)
                _quizController?.StopVideoPlayback();

            _homePanel.SetActive(section == AppSection.Home);
            _learnPanel.SetActive(section == AppSection.Learn);
            _quizPanel.SetActive(section == AppSection.Quiz);

            SetNavPill(_navHomeBtn, section == AppSection.Home);
            SetNavPill(_navLearnBtn, section == AppSection.Learn);
            SetNavPill(_navQuizBtn, section == AppSection.Quiz);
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
            string stats =
                $"الإشارات المتعلَّمة: {_progress.LearnedCount} / {totalSigns}   |   " +
                $"الاختبارات المكتملة: {_progress.TotalQuizzesCompleted}   |   " +
                $"دقة الاختبارات: {_progress.OverallAccuracyPercent:0}%   |   " +
                $"أفضل تتابع: {_progress.BestQuizStreak}";
            UiTheme.SetArabicText(_homeStatsText, stats);

            string sideStats = $"تقدمك\n{_progress.LearnedCount} / {totalSigns} إشارة\nالدقة: {_progress.OverallAccuracyPercent:0}%";
            UiTheme.SetArabicText(_sidebarStatsText, sideStats);
        }

        private void OnDestroy()
        {
            if (_progress != null)
                _progress.OnProgressChanged -= RefreshHomeStats;
        }
    }
}
