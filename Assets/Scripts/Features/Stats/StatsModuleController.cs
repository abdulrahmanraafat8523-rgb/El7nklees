using System;
using System.Collections.Generic;
using ArSL.Core;
using ArSL.Data;
using ArSL.Features.Learn;
using ArSL.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ArSL.Features.Stats
{
    /// <summary>
    /// Dedicated standalone screen for user statistics, per-category progress breakdown,
    /// and local progress persistence management (Save / Reset).
    /// </summary>
    public class StatsModuleController : MonoBehaviour
    {
        private SignDatabaseService _db;
        private ProgressManager _progress;
        private Action<LearnTab> _onOpenLearnTab;

        private Text _kpiLearnedValue;
        private Text _kpiQuizzesValue;
        private Text _kpiAccuracyValue;
        private Text _kpiStreakValue;

        private Slider _lettersSlider;
        private Text _lettersCountText;
        private Slider _numbersSlider;
        private Text _numbersCountText;
        private Slider _daysSlider;
        private Text _daysCountText;
        private Slider _familySlider;
        private Text _familyCountText;

        private Text _levelSummaryText;
        private Text _saveStatusText;
        private Button _resetBtn;
        private bool _confirmingReset;

        public void BuildUI(
            Transform parent,
            SignDatabaseService db,
            ProgressManager progress,
            Action<LearnTab> onOpenLearnTab)
        {
            _db = db;
            _progress = progress;
            _onOpenLearnTab = onOpenLearnTab;

            RectTransform root = UiTheme.CreateRect("StatsRoot", parent);
            UiTheme.StretchFill(root, 20f);

            VerticalLayoutGroup vlg = root.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            BuildHeaderCard(root);
            BuildKpiRow(root);
            BuildCategoryBreakdownCard(root);
            BuildSaveAndLevelCard(root);

            _progress.OnProgressChanged += RefreshStats;
            RefreshStats();
        }

        private void BuildHeaderCard(Transform root)
        {
            Image card = UiTheme.CreateRoundedCard("StatsHeaderCard", root, UiTheme.CardWhite, radius: 18);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 76f;

            RectTransform inner = UiTheme.CreateRect("HeaderInner", card.transform);
            UiTheme.StretchFill(inner, 14f);

            Image statusBadge = UiTheme.CreateRoundedCard("OfflineSavedPill", inner, UiTheme.SoftMintTint, radius: 12, withShadow: false, withBorder: false);
            statusBadge.rectTransform.anchorMin = new Vector2(0f, 0.12f);
            statusBadge.rectTransform.anchorMax = new Vector2(0.28f, 0.88f);
            statusBadge.rectTransform.offsetMin = Vector2.zero;
            statusBadge.rectTransform.offsetMax = Vector2.zero;

            Text badgeTxt = UiTheme.CreateArabicText("BadgeTxt", statusBadge.transform, "✓ محفوظ تلقائيًا (Offline)", 15, TextAnchor.MiddleCenter, UiTheme.MintEmerald, FontStyle.Bold);
            UiTheme.StretchFill(badgeTxt.rectTransform, 6f);

            RectTransform titles = UiTheme.CreateRect("Titles", inner);
            titles.anchorMin = new Vector2(0.30f, 0f);
            titles.anchorMax = new Vector2(1f, 1f);
            titles.offsetMin = Vector2.zero;
            titles.offsetMax = Vector2.zero;

            Text title = UiTheme.CreateArabicText("Title", titles, "الإحصائيات وحفظ المستوى", 23, TextAnchor.UpperRight, UiTheme.TextDark, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = Vector2.zero;
            title.rectTransform.offsetMax = Vector2.zero;

            Text sub = UiTheme.CreateArabicText("Subtitle", titles, "متابعة تقدّمك في جميع الأقسام وإدارة حفظ مستواك على الجهاز", 14, TextAnchor.LowerRight, UiTheme.TextMuted);
            sub.rectTransform.anchorMin = new Vector2(0f, 0f);
            sub.rectTransform.anchorMax = new Vector2(1f, 0.46f);
            sub.rectTransform.offsetMin = Vector2.zero;
            sub.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildKpiRow(Transform root)
        {
            RectTransform row = UiTheme.CreateRect("KpiRow", root);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 108f;

            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            _kpiStreakValue = CreateKpiCard(row, "أفضل تتابع", "0", UiTheme.AccentAmber, UiTheme.SoftAmberTint);
            _kpiAccuracyValue = CreateKpiCard(row, "دقة الاختبارات", "0%", UiTheme.MintEmerald, UiTheme.SoftMintTint);
            _kpiQuizzesValue = CreateKpiCard(row, "الاختبارات المكتملة", "0", UiTheme.PrimaryBlue, UiTheme.SoftBlueTint);
            _kpiLearnedValue = CreateKpiCard(row, "الإشارات المتعلَّمة", "0 / 56", UiTheme.PrimaryBlue, UiTheme.SoftBlueTint);
        }

        private static Text CreateKpiCard(Transform parent, string label, string initialValue, Color valueColor, Color pillColor)
        {
            Image card = UiTheme.CreateRoundedCard($"Kpi_{label}", parent, UiTheme.CardWhite, radius: 18);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 12, 12);
            vlg.spacing = 6f;

            Image topBar = UiTheme.CreateRoundedCard("TopPill", card.transform, pillColor, radius: 8, withShadow: false, withBorder: false);
            topBar.gameObject.AddComponent<LayoutElement>().preferredHeight = 28f;
            Text lbl = UiTheme.CreateArabicText("Label", topBar.transform, label, 15, TextAnchor.MiddleCenter, valueColor, FontStyle.Bold);
            UiTheme.StretchFill(lbl.rectTransform, 4f);

            Text val = UiTheme.CreateArabicText("Value", card.transform, initialValue, 26, TextAnchor.MiddleCenter, UiTheme.TextDark, FontStyle.Bold);
            val.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
            return val;
        }

        private void BuildCategoryBreakdownCard(Transform root)
        {
            Image card = UiTheme.CreateRoundedCard("BreakdownCard", root, UiTheme.CardWhite, radius: 18);
            LayoutElement le = card.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 296f;
            le.flexibleHeight = 1f;

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 14, 14);
            vlg.spacing = 10f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            Text heading = UiTheme.CreateArabicText("BreakdownTitle", card.transform, "تفصيل التقدّم حسب القسم", 19, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            heading.gameObject.AddComponent<LayoutElement>().preferredHeight = 32f;

            CreateCategoryRow(card.transform, "الحروف الأبجدية", UiTheme.PrimaryBlue, () => _onOpenLearnTab?.Invoke(LearnTab.Letters), out _lettersSlider, out _lettersCountText);
            CreateCategoryRow(card.transform, "الأرقام (0 - 9)", UiTheme.MintEmerald, () => _onOpenLearnTab?.Invoke(LearnTab.Numbers), out _numbersSlider, out _numbersCountText);
            CreateCategoryRow(card.transform, "أيام الأسبوع", UiTheme.PrimaryBlue, () => _onOpenLearnTab?.Invoke(LearnTab.Days), out _daysSlider, out _daysCountText);
            CreateCategoryRow(card.transform, "أفراد العائلة", UiTheme.MintEmerald, () => _onOpenLearnTab?.Invoke(LearnTab.Family), out _familySlider, out _familyCountText);
        }

        private static void CreateCategoryRow(
            Transform parent,
            string title,
            Color barColor,
            UnityEngine.Events.UnityAction onContinue,
            out Slider slider,
            out Text countText)
        {
            Image row = UiTheme.CreateRoundedCard($"Row_{title}", parent, UiTheme.PreviewSurface, radius: 14, withShadow: false, withBorder: true);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;

            RectTransform inner = UiTheme.CreateRect("RowInner", row.transform);
            UiTheme.StretchFill(inner, 8f);

            Button goBtn = UiTheme.CreateButton("ContinueBtn", inner, "مواصلة", barColor, onContinue, 14, Color.white, 10);
            RectTransform btnRect = goBtn.GetComponent<RectTransform>();
            btnRect.anchorMin = new Vector2(0f, 0.08f);
            btnRect.anchorMax = new Vector2(0.13f, 0.92f);
            btnRect.offsetMin = Vector2.zero;
            btnRect.offsetMax = Vector2.zero;

            countText = UiTheme.CreateArabicText("CountTxt", inner, "0 / 0", 16, TextAnchor.MiddleCenter, UiTheme.TextDark, FontStyle.Bold);
            countText.rectTransform.anchorMin = new Vector2(0.15f, 0f);
            countText.rectTransform.anchorMax = new Vector2(0.28f, 1f);
            countText.rectTransform.offsetMin = Vector2.zero;
            countText.rectTransform.offsetMax = Vector2.zero;

            slider = UiTheme.CreateProgressSlider(inner, barColor);
            RectTransform sliderRect = slider.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0.30f, 0.34f);
            sliderRect.anchorMax = new Vector2(0.73f, 0.66f);
            sliderRect.offsetMin = Vector2.zero;
            sliderRect.offsetMax = Vector2.zero;

            Text titleTxt = UiTheme.CreateArabicText("CatTitle", inner, title, 16, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0.75f, 0f);
            titleTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleTxt.rectTransform.offsetMin = Vector2.zero;
            titleTxt.rectTransform.offsetMax = Vector2.zero;
        }

        private void BuildSaveAndLevelCard(Transform root)
        {
            Image card = UiTheme.CreateRoundedCard("SaveLevelCard", root, UiTheme.CardWhite, radius: 18);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 134f;

            RectTransform inner = UiTheme.CreateRect("SaveInner", card.transform);
            UiTheme.StretchFill(inner, 16f);

            // Left action buttons
            RectTransform actions = UiTheme.CreateRect("ActionsCol", inner);
            actions.anchorMin = new Vector2(0f, 0.05f);
            actions.anchorMax = new Vector2(0.38f, 0.95f);
            actions.offsetMin = Vector2.zero;
            actions.offsetMax = Vector2.zero;

            HorizontalLayoutGroup ahlg = actions.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 10f;
            ahlg.childForceExpandWidth = true;
            ahlg.childForceExpandHeight = true;

            _resetBtn = UiTheme.CreateButton("ResetProgressBtn", actions, "إعادة ضبط المستوى", UiTheme.SoftRedTint, OnResetClicked, 15, UiTheme.ErrorRed, 12);
            UiTheme.CreateButton("SaveNowBtn", actions, "حفظ المستوى الآن", UiTheme.MintEmerald, OnSaveNowClicked, 15, Color.white, 12);

            // Right level text & save status
            RectTransform info = UiTheme.CreateRect("LevelInfo", inner);
            info.anchorMin = new Vector2(0.41f, 0f);
            info.anchorMax = new Vector2(1f, 1f);
            info.offsetMin = Vector2.zero;
            info.offsetMax = Vector2.zero;

            VerticalLayoutGroup ivlg = info.gameObject.AddComponent<VerticalLayoutGroup>();
            ivlg.spacing = 6f;
            ivlg.childForceExpandWidth = true;
            ivlg.childForceExpandHeight = false;

            _levelSummaryText = UiTheme.CreateArabicText("LevelSummary", info, string.Empty, 17, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            _levelSummaryText.gameObject.AddComponent<LayoutElement>().preferredHeight = 56f;

            _saveStatusText = UiTheme.CreateArabicText("SaveStatus", info, "التقدّم يُحفظ تلقائيًا على هذا الجهاز (بدون إنترنت).", 14, TextAnchor.MiddleRight, UiTheme.TextMuted);
            _saveStatusText.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;
        }

        private void OnSaveNowClicked()
        {
            _confirmingReset = false;
            UiTheme.SetButtonColors(_resetBtn, UiTheme.SoftRedTint, UiTheme.ErrorRed);
            UiTheme.SetArabicText(_resetBtn.GetComponentInChildren<Text>(), "إعادة ضبط المستوى");

            _progress.ForceSave();
            _saveStatusText.color = UiTheme.MintEmerald;
            UiTheme.SetArabicText(_saveStatusText, "✓ تم حفظ مستواك وإحصائياتك محلياً على الجهاز بنجاح!");
        }

        private void OnResetClicked()
        {
            if (!_confirmingReset)
            {
                _confirmingReset = true;
                UiTheme.SetButtonColors(_resetBtn, UiTheme.ErrorRed, Color.white);
                UiTheme.SetArabicText(_resetBtn.GetComponentInChildren<Text>(), "تأكيد المسح؟");
                _saveStatusText.color = UiTheme.ErrorRed;
                UiTheme.SetArabicText(_saveStatusText, "اضغط مرة أخرى لتأكيد إعادة ضبط كل الإشارات والاختبارات.");
                return;
            }

            _confirmingReset = false;
            _progress.ResetAll();
            UiTheme.SetButtonColors(_resetBtn, UiTheme.SoftRedTint, UiTheme.ErrorRed);
            UiTheme.SetArabicText(_resetBtn.GetComponentInChildren<Text>(), "إعادة ضبط المستوى");
            _saveStatusText.color = UiTheme.AccentAmber;
            UiTheme.SetArabicText(_saveStatusText, "تمت إعادة ضبط المستوى والإحصائيات إلى الصفر.");
        }

        public void RefreshStats()
        {
            if (_progress == null || _db == null) return;

            int lettersLearned = CountLearned(_db.Letters);
            int numbersLearned = CountLearned(_db.Numbers);
            int daysLearned = CountLearned(_db.Days);
            int familyLearned = CountLearned(_db.Family);

            int totalSigns = _db.Letters.Count + _db.Numbers.Count + _db.Days.Count + _db.Family.Count;

            UiTheme.SetArabicText(_kpiLearnedValue, $"{_progress.LearnedCount} / {totalSigns}");
            UiTheme.SetArabicText(_kpiQuizzesValue, _progress.TotalQuizzesCompleted.ToString());
            UiTheme.SetArabicText(_kpiAccuracyValue, $"{_progress.OverallAccuracyPercent:0}%");
            UiTheme.SetArabicText(_kpiStreakValue, _progress.BestQuizStreak.ToString());

            UpdateCategoryRow(_lettersSlider, _lettersCountText, lettersLearned, _db.Letters.Count);
            UpdateCategoryRow(_numbersSlider, _numbersCountText, numbersLearned, _db.Numbers.Count);
            UpdateCategoryRow(_daysSlider, _daysCountText, daysLearned, _db.Days.Count);
            UpdateCategoryRow(_familySlider, _familyCountText, familyLearned, _db.Family.Count);

            float masteryRatio = totalSigns > 0 ? (float)_progress.LearnedCount / totalSigns : 0f;
            string rank = masteryRatio >= 0.9f
                ? "متقن"
                : (masteryRatio >= 0.6f ? "متقدم" : (masteryRatio >= 0.25f ? "متوسط" : "مبتدئ"));

            string levelDesc =
                $"المستوى الحالي: {rank} ({masteryRatio * 100f:0}% من الإشارات)\n" +
                $"الإجابات الصحيحة: {_progress.TotalCorrectAnswers} من أصل {_progress.TotalQuestionsAnswered} سؤال";
            UiTheme.SetArabicText(_levelSummaryText, levelDesc);
        }

        private int CountLearned(IReadOnlyList<SignEntry> list)
        {
            if (list == null) return 0;
            int count = 0;
            foreach (SignEntry item in list)
            {
                if (item != null && _progress.IsSignLearned(item.id))
                    count++;
            }
            return count;
        }

        private static void UpdateCategoryRow(Slider slider, Text label, int done, int total)
        {
            float ratio = total > 0 ? (float)done / total : 0f;
            slider.SetValueWithoutNotify(ratio);
            UiTheme.SetArabicText(label, $"{done} / {total}");
        }

        private void OnDestroy()
        {
            if (_progress != null)
                _progress.OnProgressChanged -= RefreshStats;
        }
    }
}
