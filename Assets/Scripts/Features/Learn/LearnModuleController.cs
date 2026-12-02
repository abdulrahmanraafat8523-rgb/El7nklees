using System;
using System.Collections.Generic;
using ArSL.Core;
using ArSL.Data;
using ArSL.UI;
using UnityEngine;
using UnityEngine.UI;

namespace ArSL.Features.Learn
{
    public enum LearnTab
    {
        Letters,
        Numbers,
        Days,
        Family
    }

    /// <summary>
    /// Learn section styled in Option 1 Light Modern UI:
    /// Displays the user's real sign photos for the 30 Arabic Letters and Numbers 0-9.
    /// </summary>
    public class LearnModuleController : MonoBehaviour
    {
        private SignDatabaseService _db;
        private ProgressManager _progress;
        private Action<SignCategory> _onStartQuizForCategory;

        private LearnTab _activeTab = LearnTab.Letters;
        private int _selectedIndex;
        private readonly List<SignEntry> _activeSigns = new List<SignEntry>();

        private RectTransform _gridContent;
        private Image _detailHandImage;
        private RectTransform _videoSlot;
        private SignVideoPreview _videoPreview;
        private Text _detailTitleText;
        private Image _detailBadgeBg;
        private Text _detailCharBadgeText;
        private Text _detailHintText;
        private Text _detailDescText;
        private Button _learnedToggleBtn;

        private Button _tabLettersBtn;
        private Button _tabNumbersBtn;
        private Button _tabDaysBtn;
        private Button _tabFamilyBtn;

        public void BuildUI(
            Transform parent,
            SignDatabaseService db,
            ProgressManager progress,
            Action<SignCategory> onStartQuizForCategory)
        {
            _db = db;
            _progress = progress;
            _onStartQuizForCategory = onStartQuizForCategory;

            RectTransform root = UiTheme.CreateRect("LearnRoot", parent);
            UiTheme.StretchFill(root, 18f);

            BuildSubTabBar(root);
            BuildBodySplit(root);
            SelectTab(LearnTab.Letters);
        }

        private void BuildSubTabBar(RectTransform root)
        {
            Image bar = UiTheme.CreateRoundedCard("SubTabs", root, UiTheme.CardWhite, radius: 16);
            bar.rectTransform.anchorMin = new Vector2(0, 1);
            bar.rectTransform.anchorMax = new Vector2(1, 1);
            bar.rectTransform.pivot = new Vector2(0.5f, 1);
            bar.rectTransform.sizeDelta = new Vector2(0, 62f);

            HorizontalLayoutGroup hlg = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 9, 9);
            hlg.spacing = 12f;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            _tabFamilyBtn = UiTheme.CreateButton("TabFamily", bar.transform, "العائلة (9)", UiTheme.PreviewSurface, () => SelectTab(LearnTab.Family), 17, UiTheme.TextDark, 12);
            _tabDaysBtn = UiTheme.CreateButton("TabDays", bar.transform, "أيام الأسبوع (7)", UiTheme.PreviewSurface, () => SelectTab(LearnTab.Days), 17, UiTheme.TextDark, 12);
            _tabNumbersBtn = UiTheme.CreateButton("TabNumbers", bar.transform, "الأرقام (0 - 9)", UiTheme.PreviewSurface, () => SelectTab(LearnTab.Numbers), 17, UiTheme.TextDark, 12);
            _tabLettersBtn = UiTheme.CreateButton("TabLetters", bar.transform, "الحروف الأبجدية (30)", UiTheme.PrimaryBlue, () => SelectTab(LearnTab.Letters), 17, Color.white, 12);
        }

        private void BuildBodySplit(RectTransform root)
        {
            RectTransform body = UiTheme.CreateRect("Body", root);
            body.anchorMin = Vector2.zero;
            body.anchorMax = Vector2.one;
            body.offsetMin = Vector2.zero;
            body.offsetMax = new Vector2(0, -76f);

            Image leftPanel = UiTheme.CreateRoundedCard("DetailArea", body, UiTheme.CardWhite, radius: 20);
            leftPanel.rectTransform.anchorMin = new Vector2(0, 0);
            leftPanel.rectTransform.anchorMax = new Vector2(0.56f, 1);
            leftPanel.rectTransform.offsetMin = Vector2.zero;
            leftPanel.rectTransform.offsetMax = new Vector2(-10f, 0);

            BuildSignDetailPanel(leftPanel.transform);

            Image rightPanel = UiTheme.CreateRoundedCard("ListArea", body, UiTheme.CardWhite, radius: 20);
            rightPanel.rectTransform.anchorMin = new Vector2(0.56f, 0);
            rightPanel.rectTransform.anchorMax = new Vector2(1, 1);
            rightPanel.rectTransform.offsetMin = new Vector2(10f, 0);
            rightPanel.rectTransform.offsetMax = Vector2.zero;

            UiTheme.CreateVerticalScrollView("ItemsScroll", rightPanel.transform, out _gridContent);
            UiTheme.StretchFill(_gridContent.parent.parent.GetComponent<RectTransform>(), 12f);
        }

        private void BuildSignDetailPanel(Transform parent)
        {
            GameObject signDetailPanel = UiTheme.CreateRect("SignDetailPanel", parent).gameObject;
            UiTheme.StretchFill(signDetailPanel.GetComponent<RectTransform>(), 18f);

            VerticalLayoutGroup vlg = signDetailPanel.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            RectTransform headerRow = UiTheme.CreateRect("HeaderRow", signDetailPanel.transform);
            headerRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;

            _detailBadgeBg = UiTheme.CreateRoundedCard("CharBadgeBg", headerRow, UiTheme.SoftBlueTint, radius: 14, withShadow: false, withBorder: false);
            _detailBadgeBg.rectTransform.anchorMin = new Vector2(0, 0);
            _detailBadgeBg.rectTransform.anchorMax = new Vector2(0.28f, 1);
            _detailBadgeBg.rectTransform.offsetMin = Vector2.zero;
            _detailBadgeBg.rectTransform.offsetMax = Vector2.zero;

            _detailCharBadgeText = UiTheme.CreateArabicText("CharBadge", _detailBadgeBg.transform, "ا", 26, TextAnchor.MiddleCenter, UiTheme.PrimaryBlue, FontStyle.Bold);
            UiTheme.StretchFill(_detailCharBadgeText.rectTransform, 4f);

            _detailTitleText = UiTheme.CreateArabicText("DetailTitle", headerRow, "حرف الألف", 26, TextAnchor.MiddleRight, UiTheme.TextDark, FontStyle.Bold);
            _detailTitleText.rectTransform.anchorMin = new Vector2(0.30f, 0);
            _detailTitleText.rectTransform.anchorMax = new Vector2(1, 1);
            _detailTitleText.rectTransform.offsetMin = Vector2.zero;
            _detailTitleText.rectTransform.offsetMax = Vector2.zero;

            // Large centered photo display
            Image handFrame = UiTheme.CreateRoundedCard("HandFrame", signDetailPanel.transform, UiTheme.PreviewSurface, radius: 18, withShadow: false, withBorder: true);
            LayoutElement visLe = handFrame.gameObject.AddComponent<LayoutElement>();
            visLe.preferredHeight = 270f;
            visLe.flexibleHeight = 1f;

            RectTransform handRect = UiTheme.CreateRect("HandImage", handFrame.transform);
            UiTheme.StretchFill(handRect, 14f);
            _detailHandImage = handRect.gameObject.AddComponent<Image>();
            _detailHandImage.preserveAspect = true;

            _videoSlot = UiTheme.CreateRect("VideoSlot", handFrame.transform);
            UiTheme.StretchFill(_videoSlot, 10f);
            _videoPreview = SignVideoPreview.AttachTo(_videoSlot, 0f);

            Image hintBox = UiTheme.CreateRoundedCard("HintBox", signDetailPanel.transform, UiTheme.SoftMintTint, radius: 12, withShadow: false, withBorder: false);
            hintBox.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            _detailHintText = UiTheme.CreateArabicText("HintText", hintBox.transform, string.Empty, 18, TextAnchor.MiddleCenter, UiTheme.TextDark, FontStyle.Bold);
            UiTheme.StretchFill(_detailHintText.rectTransform, 8f);

            Image descBox = UiTheme.CreateRoundedCard("DescBox", signDetailPanel.transform, UiTheme.BgPage, radius: 14, withShadow: false, withBorder: true);
            descBox.gameObject.AddComponent<LayoutElement>().preferredHeight = 86f;
            _detailDescText = UiTheme.CreateArabicText("DescText", descBox.transform, string.Empty, 17, TextAnchor.MiddleRight, UiTheme.TextMuted);
            UiTheme.StretchFill(_detailDescText.rectTransform, 12f);

            RectTransform actionsRow = UiTheme.CreateRect("ActionsRow", signDetailPanel.transform);
            actionsRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            HorizontalLayoutGroup hlg = actionsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            UiTheme.CreateButton("PrevBtn", actionsRow, "السابق", UiTheme.PreviewSurface, () => NavigateSign(-1), 16, UiTheme.TextDark, 12);
            _learnedToggleBtn = UiTheme.CreateButton("LearnedBtn", actionsRow, "تحديد كمتعلَّم", UiTheme.MintEmerald, ToggleLearnedCurrent, 16, Color.white, 12);
            UiTheme.CreateButton("QuizBtn", actionsRow, "اختبر نفسك", UiTheme.PrimaryBlue, StartQuizForCurrentTab, 16, Color.white, 12);
            UiTheme.CreateButton("NextBtn", actionsRow, "التالي", UiTheme.PreviewSurface, () => NavigateSign(1), 16, UiTheme.TextDark, 12);
        }

        public void SelectTab(LearnTab tab)
        {
            _activeTab = tab;
            _selectedIndex = 0;

            UiTheme.SetButtonColors(_tabLettersBtn, tab == LearnTab.Letters ? UiTheme.PrimaryBlue : UiTheme.PreviewSurface, tab == LearnTab.Letters ? Color.white : UiTheme.TextDark);
            UiTheme.SetButtonColors(_tabNumbersBtn, tab == LearnTab.Numbers ? UiTheme.PrimaryBlue : UiTheme.PreviewSurface, tab == LearnTab.Numbers ? Color.white : UiTheme.TextDark);
            UiTheme.SetButtonColors(_tabDaysBtn, tab == LearnTab.Days ? UiTheme.PrimaryBlue : UiTheme.PreviewSurface, tab == LearnTab.Days ? Color.white : UiTheme.TextDark);
            UiTheme.SetButtonColors(_tabFamilyBtn, tab == LearnTab.Family ? UiTheme.PrimaryBlue : UiTheme.PreviewSurface, tab == LearnTab.Family ? Color.white : UiTheme.TextDark);

            RebuildItemList();
        }

        private void RebuildItemList()
        {
            UiTheme.ClearChildren(_gridContent);

            bool isWordGrid = _activeTab == LearnTab.Days || _activeTab == LearnTab.Family;
            GridLayoutGroup grid = _gridContent.GetComponent<GridLayoutGroup>();
            if (grid == null) grid = _gridContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = isWordGrid ? new Vector2(168f, 76f) : new Vector2(96f, 96f);
            grid.spacing = new Vector2(10f, 10f);
            grid.padding = new RectOffset(8, 8, 8, 8);
            grid.childAlignment = TextAnchor.UpperRight;

            _activeSigns.Clear();
            if (_activeTab == LearnTab.Numbers)
                _activeSigns.AddRange(_db.Numbers);
            else if (_activeTab == LearnTab.Days)
                _activeSigns.AddRange(_db.Days);
            else if (_activeTab == LearnTab.Family)
                _activeSigns.AddRange(_db.Family);
            else
                _activeSigns.AddRange(_db.Letters);

            int itemFontSize = isWordGrid ? 18 : 25;
            for (int i = 0; i < _activeSigns.Count; i++)
            {
                int idx = i;
                SignEntry entry = _activeSigns[i];
                bool learned = _progress.IsSignLearned(entry.id);
                bool selected = i == _selectedIndex;

                Color cardBg = selected ? UiTheme.PrimaryBlue : (learned ? UiTheme.SoftMintTint : UiTheme.PreviewSurface);
                Color textCol = selected ? Color.white : (learned ? UiTheme.MintEmerald : UiTheme.TextDark);
                string label = learned ? $"{entry.characterOrText} ✓" : entry.characterOrText;

                UiTheme.CreateButton($"SignItem_{i}", _gridContent, label, cardBg, () => SelectSign(idx), itemFontSize, textCol, 14);
            }

            if (_activeSigns.Count > 0)
                SelectSign(Mathf.Clamp(_selectedIndex, 0, _activeSigns.Count - 1));
        }

        private void SelectSign(int index)
        {
            if (_activeSigns.Count == 0) return;
            _selectedIndex = Mathf.Clamp(index, 0, _activeSigns.Count - 1);
            SignEntry entry = _activeSigns[_selectedIndex];

            _detailHandImage.sprite = SignVisualProvider.GetSignSprite(entry);

            bool splitPhotoAndVideo = entry.category == SignCategory.DayOfWeek && !string.IsNullOrEmpty(entry.videoFileName);
            if (splitPhotoAndVideo)
            {
                RectTransform imgRect = _detailHandImage.rectTransform;
                imgRect.anchorMin = new Vector2(0.54f, 0f);
                imgRect.anchorMax = new Vector2(1f, 1f);
                imgRect.offsetMin = new Vector2(6f, 12f);
                imgRect.offsetMax = new Vector2(-12f, -12f);

                _videoSlot.anchorMin = new Vector2(0f, 0f);
                _videoSlot.anchorMax = new Vector2(0.52f, 1f);
                _videoSlot.offsetMin = new Vector2(12f, 12f);
                _videoSlot.offsetMax = new Vector2(-6f, -12f);
            }
            else
            {
                UiTheme.StretchFill(_detailHandImage.rectTransform, 14f);
                UiTheme.StretchFill(_videoSlot, 10f);
            }

            if (_videoPreview != null)
                _videoPreview.PlayVideoFile(entry.videoFileName);
            UiTheme.SetArabicText(_detailCharBadgeText, entry.characterOrText);
            UiTheme.SetArabicText(_detailTitleText, entry.displayName);
            UiTheme.SetArabicText(_detailHintText, $"شكل الحركة: {entry.handShapeHint}");
            UiTheme.SetArabicText(_detailDescText, entry.description);

            UpdateLearnedToggleUI(entry);
            HighlightSelectedGridItem();
        }

        private void HighlightSelectedGridItem()
        {
            for (int i = 0; i < _gridContent.childCount && i < _activeSigns.Count; i++)
            {
                Button btn = _gridContent.GetChild(i).GetComponent<Button>();
                if (btn == null) continue;

                bool learned = _progress.IsSignLearned(_activeSigns[i].id);
                bool sel = i == _selectedIndex;
                Color bg = sel ? UiTheme.PrimaryBlue : (learned ? UiTheme.SoftMintTint : UiTheme.PreviewSurface);
                Color txt = sel ? Color.white : (learned ? UiTheme.MintEmerald : UiTheme.TextDark);
                UiTheme.SetButtonColors(btn, bg, txt);
            }
        }

        private void UpdateLearnedToggleUI(SignEntry entry)
        {
            bool learned = _progress.IsSignLearned(entry.id);
            UiTheme.SetButtonColors(_learnedToggleBtn, learned ? UiTheme.SoftMintTint : UiTheme.MintEmerald, learned ? UiTheme.MintEmerald : Color.white);
            UiTheme.SetArabicText(_learnedToggleBtn.GetComponentInChildren<Text>(), learned ? "✓ تم التعلم" : "تحديد كمتعلَّم");
        }

        private void ToggleLearnedCurrent()
        {
            if (_activeSigns.Count == 0) return;
            SignEntry entry = _activeSigns[_selectedIndex];
            _progress.SetSignLearned(entry.id, !_progress.IsSignLearned(entry.id));
            UpdateLearnedToggleUI(entry);
            RebuildItemList();
        }

        private void NavigateSign(int delta)
        {
            if (_activeSigns.Count == 0) return;
            SelectSign((_selectedIndex + delta + _activeSigns.Count) % _activeSigns.Count);
        }

        public void StopVideoPlayback()
        {
            _videoPreview?.Stop();
        }

        public void RefreshView()
        {
            if (_db != null && _progress != null)
                RebuildItemList();
        }

        private void StartQuizForCurrentTab()
        {
            SignCategory category = _activeTab == LearnTab.Numbers
                ? SignCategory.Number
                : (_activeTab == LearnTab.Days
                    ? SignCategory.DayOfWeek
                    : (_activeTab == LearnTab.Family ? SignCategory.Family : SignCategory.Letter));
            _onStartQuizForCategory?.Invoke(category);
        }
    }
}
