using System.Collections.Generic;
using ArSL.Core;
using ArSL.Data;
using ArSL.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ArSL.Features.Quiz
{
    public enum QuizMode
    {
        Letters,
        Numbers,
        Days,
        Family,
        SpellName
    }

    /// <summary>
    /// Interactive visual-first assessment module styled in Option 1 Light Modern UI:
    /// Pure white rounded cards, crisp 3D hand sign images, and clear visual feedback.
    /// </summary>
    public class QuizModuleController : MonoBehaviour
    {
        private const int QuestionsPerRound = 6;
        private static readonly string[] NameChallenges = { "أحمد", "علي", "سارة", "نور", "عمر", "محمد", "يوسف", "مريم" };

        private SignDatabaseService _db;
        private ProgressManager _progress;

        private QuizMode _mode = QuizMode.Letters;
        private Button _modeLettersBtn;
        private Button _modeNumbersBtn;
        private Button _modeDaysBtn;
        private Button _modeFamilyBtn;
        private Button _modeSpellBtn;

        private GameObject _questionStage;
        private GameObject _summaryStage;

        private Text _headerStatusText;
        private Slider _progressSlider;
        private Text _promptText;
        private Image _promptSignImage;
        private SignVideoPreview _promptVideoPreview;
        private Text _feedbackText;
        private RectTransform _optionsContainer;
        private Button _nextQuestionBtn;
        private Text _summaryTitleText;
        private Text _summaryDetailText;

        private int _questionIndex;
        private int _score;
        private int _currentStreak;
        private int _maxStreak;
        private bool _questionLocked;

        private SignEntry _targetEntry;
        private readonly List<Button> _optionButtons = new List<Button>();

        private readonly List<SignEntry> _spellTargetSequence = new List<SignEntry>();
        private int _spellStepCursor;
        private Text _spellProgressText;

        public void BuildUI(Transform parent, SignDatabaseService db, ProgressManager progress)
        {
            _db = db;
            _progress = progress;

            RectTransform root = UiTheme.CreateRect("QuizRoot", parent);
            UiTheme.StretchFill(root, 18f);

            BuildModeBar(root);
            BuildQuestionStage(root);
            BuildSummaryStage(root);

            StartQuiz(QuizMode.Letters);
        }

        private void BuildModeBar(RectTransform root)
        {
            Image bar = UiTheme.CreateRoundedCard("QuizModeBar", root, UiTheme.CardWhite, radius: 16);
            bar.rectTransform.anchorMin = new Vector2(0, 1);
            bar.rectTransform.anchorMax = new Vector2(1, 1);
            bar.rectTransform.pivot = new Vector2(0.5f, 1);
            bar.rectTransform.sizeDelta = new Vector2(0, 60f);

            HorizontalLayoutGroup hlg = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 9, 9);
            hlg.spacing = 10f;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            _modeSpellBtn = UiTheme.CreateButton("QuizSpell", bar.transform, "تحدي كتابة الاسم", UiTheme.PreviewSurface, () => StartQuiz(QuizMode.SpellName), 15, UiTheme.TextDark, 12);
            _modeFamilyBtn = UiTheme.CreateButton("QuizFamily", bar.transform, "اختبار العائلة", UiTheme.PreviewSurface, () => StartQuiz(QuizMode.Family), 15, UiTheme.TextDark, 12);
            _modeDaysBtn = UiTheme.CreateButton("QuizDays", bar.transform, "اختبار أيام الأسبوع", UiTheme.PreviewSurface, () => StartQuiz(QuizMode.Days), 15, UiTheme.TextDark, 12);
            _modeNumbersBtn = UiTheme.CreateButton("QuizNumbers", bar.transform, "اختبار الأرقام", UiTheme.PreviewSurface, () => StartQuiz(QuizMode.Numbers), 15, UiTheme.TextDark, 12);
            _modeLettersBtn = UiTheme.CreateButton("QuizLetters", bar.transform, "اختبار الحروف", UiTheme.PrimaryBlue, () => StartQuiz(QuizMode.Letters), 15, Color.white, 12);
        }

        private void BuildQuestionStage(RectTransform root)
        {
            _questionStage = UiTheme.CreateRect("QuestionStage", root).gameObject;
            RectTransform stageRect = _questionStage.GetComponent<RectTransform>();
            stageRect.anchorMin = Vector2.zero;
            stageRect.anchorMax = Vector2.one;
            stageRect.offsetMin = Vector2.zero;
            stageRect.offsetMax = new Vector2(0, -72f);

            VerticalLayoutGroup vlg = _questionStage.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Top progress card
            Image statusCard = UiTheme.CreateRoundedCard("StatusCard", _questionStage.transform, UiTheme.CardWhite, radius: 16);
            statusCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 68f;
            VerticalLayoutGroup svlg = statusCard.gameObject.AddComponent<VerticalLayoutGroup>();
            svlg.padding = new RectOffset(16, 16, 10, 10);
            svlg.spacing = 8f;

            _headerStatusText = UiTheme.CreateArabicText("StatusText", statusCard.transform, "السؤال 1 من 6", 18, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            _headerStatusText.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

            _progressSlider = UiTheme.CreateProgressSlider(statusCard.transform, UiTheme.MintEmerald);
            _progressSlider.gameObject.AddComponent<LayoutElement>().preferredHeight = 12f;

            // Prompt card
            Image promptCard = UiTheme.CreateRoundedCard("PromptCard", _questionStage.transform, UiTheme.CardWhite, radius: 20);
            LayoutElement pLe = promptCard.gameObject.AddComponent<LayoutElement>();
            pLe.preferredHeight = 250f;
            pLe.flexibleHeight = 1f;

            VerticalLayoutGroup pvlg = promptCard.gameObject.AddComponent<VerticalLayoutGroup>();
            pvlg.padding = new RectOffset(16, 16, 14, 14);
            pvlg.spacing = 10f;
            pvlg.childAlignment = TextAnchor.MiddleCenter;
            pvlg.childForceExpandWidth = true;
            pvlg.childForceExpandHeight = false;

            _promptText = UiTheme.CreateArabicText("PromptText", promptCard.transform, string.Empty, 23, TextAnchor.MiddleCenter, UiTheme.TextDark, FontStyle.Bold);
            _promptText.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;

            Image imgHolder = UiTheme.CreateRoundedCard("PromptImgHolder", promptCard.transform, UiTheme.PreviewSurface, radius: 16, withShadow: false, withBorder: true);
            LayoutElement imgLe = imgHolder.gameObject.AddComponent<LayoutElement>();
            imgLe.preferredHeight = 165f;
            imgLe.preferredWidth = 280f;

            _promptSignImage = UiTheme.CreatePanel("PromptImage", imgHolder.transform, Color.white);
            _promptSignImage.preserveAspect = true;
            UiTheme.StretchFill(_promptSignImage.rectTransform, 8f);

            _promptVideoPreview = SignVideoPreview.AttachTo(imgHolder.transform, 8f);

            _spellProgressText = UiTheme.CreateArabicText("SpellProgress", promptCard.transform, string.Empty, 26, TextAnchor.MiddleCenter, UiTheme.PrimaryBlue, FontStyle.Bold);
            _spellProgressText.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            _spellProgressText.gameObject.SetActive(false);

            // Options grid
            _optionsContainer = UiTheme.CreateRect("OptionsContainer", _questionStage.transform);
            _optionsContainer.gameObject.AddComponent<LayoutElement>().preferredHeight = 148f;

            // Feedback + Next row
            Image footerCard = UiTheme.CreateRoundedCard("QuizFooter", _questionStage.transform, UiTheme.CardWhite, radius: 16);
            footerCard.gameObject.AddComponent<LayoutElement>().preferredHeight = 60f;
            RectTransform footerInner = UiTheme.CreateRect("FooterInner", footerCard.transform);
            UiTheme.StretchFill(footerInner, 8f);
            HorizontalLayoutGroup fhlg = footerInner.gameObject.AddComponent<HorizontalLayoutGroup>();
            fhlg.spacing = 12f;
            fhlg.childForceExpandHeight = true;
            fhlg.childForceExpandWidth = false;

            _nextQuestionBtn = UiTheme.CreateButton("NextQuestionBtn", footerInner, "السؤال التالي", UiTheme.PrimaryBlue, AdvanceQuestion, 17, Color.white, 12);
            _nextQuestionBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 180f;
            _nextQuestionBtn.gameObject.SetActive(false);

            _feedbackText = UiTheme.CreateArabicText("FeedbackText", footerInner, string.Empty, 18, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            _feedbackText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        }

        private void BuildSummaryStage(RectTransform root)
        {
            _summaryStage = UiTheme.CreateRoundedCard("SummaryStage", root, UiTheme.CardWhite, radius: 22).gameObject;
            RectTransform rect = _summaryStage.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = new Vector2(0, -72f);

            VerticalLayoutGroup vlg = _summaryStage.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(40, 40, 60, 60);
            vlg.spacing = 18f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            _summaryTitleText = UiTheme.CreateArabicText("SummaryTitle", _summaryStage.transform, "نتيجة الاختبار", 32, TextAnchor.MiddleCenter, UiTheme.MintEmerald, FontStyle.Bold);
            _summaryTitleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;

            _summaryDetailText = UiTheme.CreateArabicText("SummaryDetail", _summaryStage.transform, string.Empty, 22, TextAnchor.MiddleCenter, UiTheme.TextDark);
            _summaryDetailText.gameObject.AddComponent<LayoutElement>().preferredHeight = 120f;

            Button retryBtn = UiTheme.CreateButton("RetryQuizBtn", _summaryStage.transform, "إعادة الاختبار", UiTheme.PrimaryBlue, () => StartQuiz(_mode), 20, Color.white, 14);
            retryBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;

            _summaryStage.SetActive(false);
        }

        public void StartQuizForCategory(SignCategory category)
        {
            QuizMode targetMode = category == SignCategory.Number
                ? QuizMode.Numbers
                : (category == SignCategory.DayOfWeek
                    ? QuizMode.Days
                    : (category == SignCategory.Family ? QuizMode.Family : QuizMode.Letters));
            StartQuiz(targetMode);
        }

        public void StartQuiz(QuizMode mode)
        {
            _mode = mode;
            _questionIndex = 0;
            _score = 0;
            _currentStreak = 0;
            _maxStreak = 0;

            UiTheme.SetButtonColors(_modeLettersBtn, mode == QuizMode.Letters ? UiTheme.PrimaryBlue : UiTheme.PreviewSurface, mode == QuizMode.Letters ? Color.white : UiTheme.TextDark);
            UiTheme.SetButtonColors(_modeNumbersBtn, mode == QuizMode.Numbers ? UiTheme.PrimaryBlue : UiTheme.PreviewSurface, mode == QuizMode.Numbers ? Color.white : UiTheme.TextDark);
            UiTheme.SetButtonColors(_modeDaysBtn, mode == QuizMode.Days ? UiTheme.PrimaryBlue : UiTheme.PreviewSurface, mode == QuizMode.Days ? Color.white : UiTheme.TextDark);
            UiTheme.SetButtonColors(_modeFamilyBtn, mode == QuizMode.Family ? UiTheme.PrimaryBlue : UiTheme.PreviewSurface, mode == QuizMode.Family ? Color.white : UiTheme.TextDark);
            UiTheme.SetButtonColors(_modeSpellBtn, mode == QuizMode.SpellName ? UiTheme.MintEmerald : UiTheme.PreviewSurface, mode == QuizMode.SpellName ? Color.white : UiTheme.TextDark);

            _summaryStage.SetActive(false);
            _questionStage.SetActive(true);

            LoadNextQuestion();
        }

        private void LoadNextQuestion()
        {
            _questionLocked = false;
            _nextQuestionBtn.gameObject.SetActive(false);
            UiTheme.SetArabicText(_feedbackText, string.Empty);

            UiTheme.SetArabicText(_headerStatusText, $"السؤال {_questionIndex + 1} من {QuestionsPerRound}   |   النقاط: {_score}   |   التتابع: {_currentStreak}");
            _progressSlider.SetValueWithoutNotify((float)_questionIndex / QuestionsPerRound);

            if (_mode == QuizMode.SpellName)
                SetupSpellNameQuestion();
            else
                SetupMultipleChoiceQuestion();
        }

        private void SetupMultipleChoiceQuestion()
        {
            _promptSignImage.transform.parent.gameObject.SetActive(true);
            _spellProgressText.gameObject.SetActive(false);

            SignCategory cat = _mode == QuizMode.Numbers
                ? SignCategory.Number
                : (_mode == QuizMode.Days
                    ? SignCategory.DayOfWeek
                    : (_mode == QuizMode.Family ? SignCategory.Family : SignCategory.Letter));

            List<SignEntry> pool = _db.GetAllQuizPool(cat);
            if (pool.Count == 0) return;

            _targetEntry = pool[Random.Range(0, pool.Count)];
            _promptSignImage.sprite = SignVisualProvider.GetSignSprite(_targetEntry);
            if (_promptVideoPreview != null)
            {
                if (cat == SignCategory.Family)
                    _promptVideoPreview.PlayVideoFile(_targetEntry.videoFileName);
                else
                    _promptVideoPreview.Stop();
            }

            string promptLabel = cat == SignCategory.Number
                ? "ما هو الرقم الموضح في الإشارة؟"
                : (cat == SignCategory.DayOfWeek
                    ? "ما هو اليوم الموضح في الإشارة؟"
                    : (cat == SignCategory.Family ? "ما هي الكلمة الموضحة في فيديو الإشارة؟" : "ما هو الحرف الموضح في الإشارة؟"));
            UiTheme.SetArabicText(_promptText, promptLabel);

            List<SignEntry> options = BuildDistractorOptions(pool, _targetEntry, 4);
            RebuildOptionGrid(4, 1);

            int optionFontSize = (cat == SignCategory.DayOfWeek || cat == SignCategory.Family) ? 19 : 22;
            foreach (SignEntry opt in options)
            {
                SignEntry captured = opt;
                Button btn = UiTheme.CreateButton($"Opt_{opt.id}", _optionsContainer, opt.characterOrText, UiTheme.CardWhite, () => OnChoiceSelected(captured), optionFontSize, UiTheme.TextDark, 16);
                _optionButtons.Add(btn);
            }
        }

        private void SetupSpellNameQuestion()
        {
            _promptVideoPreview?.Stop();
            _promptSignImage.transform.parent.gameObject.SetActive(false);
            _spellProgressText.gameObject.SetActive(true);

            string challenge = NameChallenges[Random.Range(0, NameChallenges.Length)];
            List<SignSequenceStep> steps = _db.TranslateToSignSequence(challenge, preferWholeWords: false);

            _spellTargetSequence.Clear();
            foreach (SignSequenceStep step in steps)
            {
                if (!step.IsPause && step.Sign != null)
                    _spellTargetSequence.Add(step.Sign);
            }

            _spellStepCursor = 0;
            UiTheme.SetArabicText(_promptText, $"رتّب إشارات الاسم أو الرقم التالي: {challenge}");
            RefreshSpellProgressLabel();

            HashSet<string> usedIds = new HashSet<string>();
            List<SignEntry> candidates = new List<SignEntry>();
            foreach (SignEntry s in _spellTargetSequence)
            {
                if (usedIds.Add(s.id))
                    candidates.Add(s);
            }

            List<SignEntry> extraPool = _db.GetAllQuizPool(char.IsDigit(challenge[0]) ? SignCategory.Number : SignCategory.Letter);
            int guard = 0;
            while (candidates.Count < 8 && guard < 40 && extraPool.Count > 0)
            {
                guard++;
                SignEntry pick = extraPool[Random.Range(0, extraPool.Count)];
                if (usedIds.Add(pick.id))
                    candidates.Add(pick);
            }

            Shuffle(candidates);
            RebuildOptionGrid(4, 2);

            foreach (SignEntry cand in candidates)
            {
                SignEntry captured = cand;
                Image card = UiTheme.CreateRoundedCard($"SpellOpt_{cand.id}", _optionsContainer, UiTheme.CardWhite, radius: 14);
                Button btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                btn.onClick.AddListener(() => OnSpellCardClicked(captured, card));

                Image thumb = UiTheme.CreatePanel("Thumb", card.transform, Color.white);
                thumb.sprite = SignVisualProvider.GetSignSprite(captured);
                thumb.preserveAspect = true;
                thumb.rectTransform.anchorMin = new Vector2(0.18f, 0.18f);
                thumb.rectTransform.anchorMax = new Vector2(0.82f, 0.94f);
                thumb.rectTransform.offsetMin = Vector2.zero;
                thumb.rectTransform.offsetMax = Vector2.zero;

                Text hint = UiTheme.CreateArabicText("Hint", card.transform, captured.handShapeHint, 11, TextAnchor.MiddleCenter, UiTheme.TextMuted);
                hint.rectTransform.anchorMin = new Vector2(0.04f, 0);
                hint.rectTransform.anchorMax = new Vector2(0.96f, 0.22f);
                hint.rectTransform.offsetMin = Vector2.zero;
                hint.rectTransform.offsetMax = Vector2.zero;

                _optionButtons.Add(btn);
            }
        }

        private void OnChoiceSelected(SignEntry chosen)
        {
            if (_questionLocked) return;
            _questionLocked = true;

            bool isCorrect = chosen.id == _targetEntry.id;
            if (isCorrect)
            {
                _score++;
                _currentStreak++;
                if (_currentStreak > _maxStreak) _maxStreak = _currentStreak;
                UiTheme.SetArabicText(_feedbackText, $"إجابة صحيحة! أحسنت ({_targetEntry.displayName})");
                _feedbackText.color = UiTheme.MintEmerald;
            }
            else
            {
                _currentStreak = 0;
                UiTheme.SetArabicText(_feedbackText, $"إجابة غير صحيحة — الصحيح: {_targetEntry.characterOrText}");
                _feedbackText.color = UiTheme.ErrorRed;
            }

            foreach (Button btn in _optionButtons)
            {
                bool matchesTarget = btn.name == $"Opt_{_targetEntry.id}";
                bool matchesChosen = btn.name == $"Opt_{chosen.id}";
                if (matchesTarget) UiTheme.SetButtonColors(btn, UiTheme.SoftMintTint, UiTheme.MintEmerald);
                else if (matchesChosen) UiTheme.SetButtonColors(btn, UiTheme.SoftRedTint, UiTheme.ErrorRed);
            }

            _nextQuestionBtn.gameObject.SetActive(true);
        }

        private void OnSpellCardClicked(SignEntry picked, Image cardGraphic)
        {
            if (_questionLocked || _spellStepCursor >= _spellTargetSequence.Count) return;

            SignEntry expected = _spellTargetSequence[_spellStepCursor];
            if (picked.id == expected.id)
            {
                _spellStepCursor++;
                RefreshSpellProgressLabel();
                UiTheme.SetArabicText(_feedbackText, $"ممتاز! الحرف الصحيح: {picked.characterOrText}");
                _feedbackText.color = UiTheme.MintEmerald;

                if (_spellStepCursor >= _spellTargetSequence.Count)
                {
                    _questionLocked = true;
                    _score++;
                    _currentStreak++;
                    if (_currentStreak > _maxStreak) _maxStreak = _currentStreak;
                    UiTheme.SetArabicText(_feedbackText, "أحسنت! كتبت الكلمة كاملة بالإشارة بنجاح");
                    _nextQuestionBtn.gameObject.SetActive(true);
                }
            }
            else
            {
                _currentStreak = 0;
                cardGraphic.color = UiTheme.SoftRedTint;
                UiTheme.SetArabicText(_feedbackText, $"حاول مرة أخرى — تلميح: {expected.handShapeHint}");
                _feedbackText.color = UiTheme.AccentAmber;
            }
        }

        private void RefreshSpellProgressLabel()
        {
            string built = string.Empty;
            for (int i = 0; i < _spellTargetSequence.Count; i++)
                built += i < _spellStepCursor ? _spellTargetSequence[i].characterOrText : " _ ";
            UiTheme.SetArabicText(_spellProgressText, $"التقدم: {built}");
        }

        private void AdvanceQuestion()
        {
            _questionIndex++;
            if (_questionIndex >= QuestionsPerRound)
            {
                FinishRound();
                return;
            }
            LoadNextQuestion();
        }

        public void StopVideoPlayback()
        {
            _promptVideoPreview?.Stop();
        }

        private void FinishRound()
        {
            _promptVideoPreview?.Stop();
            _progress.RecordQuizResult(QuestionsPerRound, _score, _maxStreak);
            _progressSlider.SetValueWithoutNotify(1f);

            _questionStage.SetActive(false);
            _summaryStage.SetActive(true);

            int percent = Mathf.RoundToInt((_score * 100f) / QuestionsPerRound);
            UiTheme.SetArabicText(_summaryTitleText, percent >= 70 ? "ممتاز! نتيجة رائعة" : "جيد! واصل التدريب");
            _summaryTitleText.color = percent >= 70 ? UiTheme.MintEmerald : UiTheme.AccentAmber;

            string summary = $"أجبت بشكل صحيح على {_score} من {QuestionsPerRound} أسئلة\n" +
                             $"نسبة الدقة: {percent}%\n" +
                             $"أطول سلسلة إجابات صحيحة: {_maxStreak}";
            UiTheme.SetArabicText(_summaryDetailText, summary);
        }

        private void RebuildOptionGrid(int columns, int rows)
        {
            _optionButtons.Clear();
            UiTheme.ClearChildren(_optionsContainer);

            GridLayoutGroup grid = _optionsContainer.GetComponent<GridLayoutGroup>();
            if (grid == null) grid = _optionsContainer.gameObject.AddComponent<GridLayoutGroup>();

            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = columns;
            grid.spacing = new Vector2(12f, 10f);
            grid.cellSize = rows == 1 ? new Vector2(215f, 110f) : new Vector2(215f, 68f);
            grid.childAlignment = TextAnchor.MiddleCenter;
        }

        private static List<SignEntry> BuildDistractorOptions(List<SignEntry> pool, SignEntry correct, int count)
        {
            List<SignEntry> result = new List<SignEntry> { correct };
            List<SignEntry> copy = new List<SignEntry>(pool);
            Shuffle(copy);

            foreach (SignEntry item in copy)
            {
                if (result.Count >= count) break;
                if (item.id != correct.id)
                    result.Add(item);
            }

            Shuffle(result);
            return result;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
