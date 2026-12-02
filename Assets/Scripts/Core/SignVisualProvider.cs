using System.Collections.Generic;
using ArSL.Data;
using UnityEngine;

namespace ArSL.Core
{
    /// <summary>
    /// Loads the user's real sign photos from Resources/Signs and provides a clean
    /// minimalist fallback card if a custom photo has not been supplied yet.
    /// </summary>
    public static class SignVisualProvider
    {
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static Font _cachedArabicFont;

        public static Font GetArabicFont()
        {
            if (_cachedArabicFont != null)
                return _cachedArabicFont;

            _cachedArabicFont = Resources.Load<Font>("Fonts/arabic_ui");
            if (_cachedArabicFont != null)
                return _cachedArabicFont;

            string[] preferredFonts =
            {
                "Tahoma",
                "Segoe UI",
                "Arial",
                "Noto Sans Arabic",
                "Geeza Pro",
                "DejaVu Sans"
            };

            _cachedArabicFont = Font.CreateDynamicFontFromOSFont(preferredFonts, 28);
            if (_cachedArabicFont == null)
                _cachedArabicFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (_cachedArabicFont == null)
                _cachedArabicFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            return _cachedArabicFont;
        }

        public static Sprite GetSignSprite(SignEntry entry)
        {
            if (entry == null)
                return null;

            string cacheKey = !string.IsNullOrEmpty(entry.id) ? entry.id : entry.characterOrText;
            if (SpriteCache.TryGetValue(cacheKey, out Sprite cached) && cached != null)
                return cached;

            Sprite loaded = null;
            if (!string.IsNullOrEmpty(entry.imageResourcePath))
            {
                loaded = Resources.Load<Sprite>(entry.imageResourcePath);
                if (loaded == null)
                {
                    Texture2D tex = Resources.Load<Texture2D>(entry.imageResourcePath);
                    if (tex != null)
                        loaded = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                }
            }

            if (loaded != null)
            {
                SpriteCache[cacheKey] = loaded;
                return loaded;
            }

            Sprite fallback = CreateMinimalCardSprite();
            SpriteCache[cacheKey] = fallback;
            return fallback;
        }

        private static Sprite CreateMinimalCardSprite()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bg = new Color(0.933f, 0.953f, 0.976f, 1f);
            Color border = new Color(0.80f, 0.87f, 0.94f, 1f);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < 3 || x >= size - 3 || y < 3 || y >= size - 3;
                    pixels[y * size + x] = isBorder ? border : bg;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
