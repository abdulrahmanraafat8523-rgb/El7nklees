using System.Collections.Generic;
using ArSL.Core;
using ArSL.Utils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ArSL.UI
{
    /// <summary>
    /// Option 1 Light Modern UI Theme for SLLS (Sign Language Learning System):
    /// Soft off-white page (#F4F7FB), pure white rounded cards with subtle shadows,
    /// sky-blue (#0284C7) and mint-emerald (#10B981) accents, and crisp RTL Arabic text.
    /// </summary>
    public static class UiTheme
    {
        public static readonly Color BgPage = new Color(0.957f, 0.969f, 0.984f, 1f);        // #F4F7FB
        public static readonly Color CardWhite = Color.white;                                // #FFFFFF
        public static readonly Color PreviewSurface = new Color(0.933f, 0.953f, 0.976f, 1f);// #EEF3F9
        public static readonly Color BorderLight = new Color(0.886f, 0.910f, 0.941f, 1f);  // #E2E8F0
        public static readonly Color PrimaryBlue = new Color(0.008f, 0.518f, 0.780f, 1f);  // #0284C7
        public static readonly Color MintEmerald = new Color(0.063f, 0.725f, 0.506f, 1f);  // #10B981
        public static readonly Color SoftBlueTint = new Color(0.878f, 0.949f, 0.996f, 1f); // #E0F2FE
        public static readonly Color SoftMintTint = new Color(0.820f, 0.980f, 0.898f, 1f); // #D1FAE5
        public static readonly Color SoftAmberTint = new Color(0.996f, 0.953f, 0.780f, 1f);// #FEF3C7
        public static readonly Color SoftRedTint = new Color(0.996f, 0.886f, 0.886f, 1f);  // #FEE2E2
        public static readonly Color AccentAmber = new Color(0.851f, 0.467f, 0.024f, 1f);  // #D97706
        public static readonly Color ErrorRed = new Color(0.863f, 0.149f, 0.149f, 1f);     // #DC2626
        public static readonly Color TextDark = new Color(0.059f, 0.090f, 0.165f, 1f);     // #0F172A
        public static readonly Color TextMuted = new Color(0.392f, 0.455f, 0.545f, 1f);    // #64748B
        public static readonly Color ShadowTint = new Color(0.06f, 0.14f, 0.28f, 0.09f);

        private static readonly Dictionary<int, Sprite> RoundedSprites = new Dictionary<int, Sprite>();

        public static Sprite GetRoundedSprite(int radius = 18)
        {
            if (RoundedSprites.TryGetValue(radius, out Sprite cached) && cached != null)
                return cached;

            int texSize = Mathf.Max(64, radius * 4);
            Texture2D tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[texSize * texSize];
            float r = radius;

            for (int y = 0; y < texSize; y++)
            {
                for (int x = 0; x < texSize; x++)
                {
                    float dx = 0f;
                    float dy = 0f;
                    if (x < r) dx = r - x;
                    else if (x >= texSize - r) dx = x - (texSize - 1 - r);

                    if (y < r) dy = r - y;
                    else if (y >= texSize - r) dy = y - (texSize - 1 - r);

                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = dist <= r ? Mathf.Clamp01(r + 0.75f - dist) : 0f;
                    pixels[y * texSize + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            Sprite sp = Sprite.Create(
                tex,
                new Rect(0, 0, texSize, texSize),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));

            RoundedSprites[radius] = sp;
            return sp;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static RectTransform StretchFill(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
            return rect;
        }

        public static Image CreatePanel(string name, Transform parent, Color color)
        {
            RectTransform rect = CreateRect(name, parent);
            Image img = rect.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        public static Image CreateRoundedCard(string name, Transform parent, Color? bgColor = null, int radius = 18, bool withShadow = true, bool withBorder = true)
        {
            Image img = CreatePanel(name, parent, bgColor ?? CardWhite);
            img.sprite = GetRoundedSprite(radius);
            img.type = Image.Type.Sliced;

            if (withBorder)
            {
                Outline border = img.gameObject.AddComponent<Outline>();
                border.effectColor = BorderLight;
                border.effectDistance = new Vector2(1f, -1f);
            }

            if (withShadow)
            {
                Shadow sh = img.gameObject.AddComponent<Shadow>();
                sh.effectColor = ShadowTint;
                sh.effectDistance = new Vector2(0f, -4f);
            }

            return img;
        }

        public static Text CreateArabicText(
            string name,
            Transform parent,
            string logicalArabicText,
            int fontSize = 20,
            TextAnchor alignment = TextAnchor.MiddleCenter,
            Color? color = null,
            FontStyle style = FontStyle.Normal)
        {
            RectTransform rect = CreateRect(name, parent);
            Text txt = rect.gameObject.AddComponent<Text>();
            txt.font = SignVisualProvider.GetArabicFont();
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.alignment = alignment;
            txt.color = color ?? TextDark;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.supportRichText = false;
            txt.text = ArabicTextShaper.Shape(logicalArabicText);
            return txt;
        }

        public static void SetArabicText(Text txt, string logicalArabicText)
        {
            if (txt != null)
                txt.text = ArabicTextShaper.Shape(logicalArabicText);
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string logicalLabel,
            Color bgColor,
            UnityAction onClick,
            int fontSize = 18,
            Color? textColor = null,
            int radius = 14)
        {
            bool isLightSurface = bgColor.r > 0.78f && bgColor.g > 0.78f && bgColor.b > 0.78f;
            Image bg = CreateRoundedCard(name, parent, bgColor, radius, withShadow: isLightSurface, withBorder: isLightSurface);

            Button btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;

            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.94f, 0.96f, 0.99f, 1f);
            colors.pressedColor = new Color(0.86f, 0.90f, 0.95f, 1f);
            btn.colors = colors;

            Color resolvedText = textColor ?? (isLightSurface ? TextDark : Color.white);
            Text label = CreateArabicText("Label", bg.transform, logicalLabel, fontSize, TextAnchor.MiddleCenter, resolvedText, FontStyle.Bold);
            StretchFill(label.rectTransform, 8f);

            if (onClick != null)
                btn.onClick.AddListener(onClick);

            return btn;
        }

        public static void SetButtonColors(Button btn, Color bgColor, Color textColor)
        {
            if (btn == null) return;
            if (btn.targetGraphic != null) btn.targetGraphic.color = bgColor;
            Text lbl = btn.GetComponentInChildren<Text>();
            if (lbl != null) lbl.color = textColor;
        }

        public static InputField CreateInputField(Transform parent, string placeholderLogical, int fontSize = 20)
        {
            Image bg = CreateRoundedCard("InputField", parent, PreviewSurface, radius: 14, withShadow: false, withBorder: true);

            Text textComp = CreateArabicText("Text", bg.transform, string.Empty, fontSize, TextAnchor.MiddleRight, TextDark);
            StretchFill(textComp.rectTransform, 14f);

            Text placeholderComp = CreateArabicText("Placeholder", bg.transform, placeholderLogical, fontSize - 2, TextAnchor.MiddleRight, TextMuted, FontStyle.Italic);
            StretchFill(placeholderComp.rectTransform, 14f);

            InputField input = bg.gameObject.AddComponent<InputField>();
            input.textComponent = textComp;
            input.placeholder = placeholderComp;
            input.lineType = InputField.LineType.SingleLine;
            return input;
        }

        public static ScrollRect CreateVerticalScrollView(string name, Transform parent, out RectTransform content)
        {
            RectTransform scrollRectTransform = CreateRect(name, parent);
            Image bg = scrollRectTransform.gameObject.AddComponent<Image>();
            bg.color = new Color(1, 1, 1, 0.01f);

            ScrollRect scroll = scrollRectTransform.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 28f;

            RectTransform viewport = CreateRect("Viewport", scrollRectTransform);
            StretchFill(viewport);
            Image maskImg = viewport.gameObject.AddComponent<Image>();
            maskImg.color = Color.white;
            Mask mask = viewport.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            content = CreateRect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
        }

        public static Slider CreateProgressSlider(Transform parent, Color fillColor)
        {
            Image bg = CreateRoundedCard("ProgressSlider", parent, PreviewSurface, radius: 8, withShadow: false, withBorder: false);
            Slider slider = bg.gameObject.AddComponent<Slider>();
            slider.interactable = false;
            slider.minValue = 0f;
            slider.maxValue = 1f;

            RectTransform fillArea = CreateRect("FillArea", bg.transform);
            StretchFill(fillArea, 2f);

            Image fill = CreateRoundedCard("Fill", fillArea, fillColor, radius: 6, withShadow: false, withBorder: false);
            StretchFill(fill.rectTransform);

            slider.fillRect = fill.rectTransform;
            return slider;
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
                Object.Destroy(parent.GetChild(i).gameObject);
        }
    }
}
