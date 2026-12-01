using System;
using System.Collections.Generic;
using System.Text;

namespace ArSL.Utils
{
    /// <summary>
    /// Lightweight Arabic contextual glyph shaper and visual RTL reorderer for Unity UI Text.
    /// Converts logical Unicode Arabic (0600-06FF) into Presentation Forms-B (FE70-FEFF)
    /// and reverses RTL runs while preserving LTR digit/Latin runs.
    /// </summary>
    public static class ArabicTextShaper
    {
        private struct GlyphForms
        {
            public readonly char Isolated;
            public readonly char Final;
            public readonly char Initial;
            public readonly char Medial;
            public readonly bool ConnectsAfter;

            public GlyphForms(char isolated, char finalForm, char initial = '\0', char medial = '\0', bool connectsAfter = true)
            {
                Isolated = isolated;
                Final = finalForm;
                Initial = initial == '\0' ? isolated : initial;
                Medial = medial == '\0' ? finalForm : medial;
                ConnectsAfter = connectsAfter;
            }
        }

        private static readonly Dictionary<char, GlyphForms> GlyphMap = new Dictionary<char, GlyphForms>
        {
            { '\u0621', new GlyphForms('\uFE80', '\uFE80', connectsAfter: false) }, // ء
            { '\u0622', new GlyphForms('\uFE81', '\uFE82', connectsAfter: false) }, // آ
            { '\u0623', new GlyphForms('\uFE83', '\uFE84', connectsAfter: false) }, // أ
            { '\u0624', new GlyphForms('\uFE85', '\uFE86', connectsAfter: false) }, // ؤ
            { '\u0625', new GlyphForms('\uFE87', '\uFE88', connectsAfter: false) }, // إ
            { '\u0626', new GlyphForms('\uFE89', '\uFE8A', '\uFE8B', '\uFE8C') },   // ئ
            { '\u0627', new GlyphForms('\uFE8D', '\uFE8E', connectsAfter: false) }, // ا
            { '\u0628', new GlyphForms('\uFE8F', '\uFE90', '\uFE91', '\uFE92') },   // ب
            { '\u0629', new GlyphForms('\uFE93', '\uFE94', connectsAfter: false) }, // ة
            { '\u062A', new GlyphForms('\uFE95', '\uFE96', '\uFE97', '\uFE98') },   // ت
            { '\u062B', new GlyphForms('\uFE99', '\uFE9A', '\uFE9B', '\uFE9C') },   // ث
            { '\u062C', new GlyphForms('\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0') },   // ج
            { '\u062D', new GlyphForms('\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4') },   // ح
            { '\u062E', new GlyphForms('\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8') },   // خ
            { '\u062F', new GlyphForms('\uFEA9', '\uFEAA', connectsAfter: false) }, // د
            { '\u0630', new GlyphForms('\uFEAB', '\uFEAC', connectsAfter: false) }, // ذ
            { '\u0631', new GlyphForms('\uFEAD', '\uFEAE', connectsAfter: false) }, // ر
            { '\u0632', new GlyphForms('\uFEAF', '\uFEB0', connectsAfter: false) }, // ز
            { '\u0633', new GlyphForms('\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4') },   // س
            { '\u0634', new GlyphForms('\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8') },   // ش
            { '\u0635', new GlyphForms('\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC') },   // ص
            { '\u0636', new GlyphForms('\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0') },   // ض
            { '\u0637', new GlyphForms('\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4') },   // ط
            { '\u0638', new GlyphForms('\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8') },   // ظ
            { '\u0639', new GlyphForms('\uFEC9', '\uFECA', '\uFECB', '\uFECC') },   // ع
            { '\u063A', new GlyphForms('\uFECD', '\uFECE', '\uFECF', '\uFED0') },   // غ
            { '\u0640', new GlyphForms('\u0640', '\u0640', '\u0640', '\u0640') },   // ـ tatweel
            { '\u0641', new GlyphForms('\uFED1', '\uFED2', '\uFED3', '\uFED4') },   // ف
            { '\u0642', new GlyphForms('\uFED5', '\uFED6', '\uFED7', '\uFED8') },   // ق
            { '\u0643', new GlyphForms('\uFED9', '\uFEDA', '\uFEDB', '\uFEDC') },   // ك
            { '\u0644', new GlyphForms('\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0') },   // ل
            { '\u0645', new GlyphForms('\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4') },   // م
            { '\u0646', new GlyphForms('\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8') },   // ن
            { '\u0647', new GlyphForms('\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC') },   // ه
            { '\u0648', new GlyphForms('\uFEED', '\uFEEE', connectsAfter: false) }, // و
            { '\u0649', new GlyphForms('\uFEEF', '\uFEF0', connectsAfter: false) }, // ى
            { '\u064A', new GlyphForms('\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4') },   // ي
        };

        /// <summary>
        /// Shapes Arabic text line-by-line for Unity's left-to-right UI Text renderer.
        /// </summary>
        public static string Shape(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            if (!ContainsArabic(input))
                return input;

            string[] lines = input.Replace("\r\n", "\n").Split('\n');
            StringBuilder output = new StringBuilder(input.Length);

            for (int i = 0; i < lines.Length; i++)
            {
                if (i > 0) output.Append('\n');
                output.Append(ShapeLine(lines[i]));
            }

            return output.ToString();
        }

        private static string ShapeLine(string line)
        {
            if (string.IsNullOrEmpty(line))
                return string.Empty;

            string shaped = ApplyContextualForms(line);
            return ReorderRtlLine(shaped);
        }

        private static string ApplyContextualForms(string input)
        {
            // Strip tashkeel diacritics before shaping to avoid breaking adjacency in UI Text.
            List<char> clean = new List<char>(input.Length);
            foreach (char c in input)
            {
                if (!IsDiacritic(c))
                    clean.Add(c);
            }

            StringBuilder sb = new StringBuilder(clean.Count);
            for (int i = 0; i < clean.Count; i++)
            {
                char current = clean[i];

                // Handle Lam-Alef ligatures (ل + ا/أ/إ/آ)
                if (current == '\u0644' && i + 1 < clean.Count && IsAlefLigatureTarget(clean[i + 1]))
                {
                    bool prevConnects = i > 0 && ConnectsToNext(clean[i - 1]);
                    sb.Append(GetLamAlefLigature(clean[i + 1], prevConnects));
                    i++;
                    continue;
                }

                GlyphForms forms;
                if (!GlyphMap.TryGetValue(current, out forms))
                {
                    sb.Append(current);
                    continue;
                }

                bool connectPrev = i > 0 && ConnectsToNext(clean[i - 1]);
                bool connectNext = forms.ConnectsAfter && (i + 1 < clean.Count) && IsArabicLetter(clean[i + 1]);

                if (connectPrev && connectNext)
                    sb.Append(forms.Medial);
                else if (connectPrev)
                    sb.Append(forms.Final);
                else if (connectNext)
                    sb.Append(forms.Initial);
                else
                    sb.Append(forms.Isolated);
            }

            return sb.ToString();
        }

        private struct TextRun
        {
            public readonly string Text;
            public readonly bool IsLtr;

            public TextRun(string text, bool isLtr)
            {
                Text = text;
                IsLtr = isLtr;
            }
        }

        private static string ReorderRtlLine(string shaped)
        {
            // Tokenize into RTL runs (Arabic + neutral spaces/punctuation between Arabic) and LTR runs (Latin/digits).
            List<TextRun> runs = new List<TextRun>();
            StringBuilder currentRun = new StringBuilder();
            bool? currentIsLtr = null;

            for (int i = 0; i < shaped.Length; i++)
            {
                char c = shaped[i];
                bool charIsLtr = IsLtrChar(c);
                bool charIsNeutral = IsNeutralChar(c);

                if (charIsNeutral)
                {
                    // Keep spaces/punctuation attached to current run if inside LTR, else treat as RTL neutral
                    if (currentIsLtr == true && i + 1 < shaped.Length && IsLtrChar(shaped[i + 1]))
                    {
                        currentRun.Append(c);
                    }
                    else
                    {
                        if (currentIsLtr == true && currentRun.Length > 0)
                        {
                            runs.Add(new TextRun(currentRun.ToString(), true));
                            currentRun.Clear();
                            currentIsLtr = false;
                        }
                        if (currentIsLtr == null) currentIsLtr = false;
                        currentRun.Append(c);
                    }
                    continue;
                }

                if (currentIsLtr == null)
                {
                    currentIsLtr = charIsLtr;
                    currentRun.Append(c);
                }
                else if (currentIsLtr == charIsLtr)
                {
                    currentRun.Append(c);
                }
                else
                {
                    runs.Add(new TextRun(currentRun.ToString(), currentIsLtr.Value));
                    currentRun.Clear();
                    currentIsLtr = charIsLtr;
                    currentRun.Append(c);
                }
            }

            if (currentRun.Length > 0)
                runs.Add(new TextRun(currentRun.ToString(), currentIsLtr ?? false));

            // Reverse run order for RTL base direction, and reverse characters inside RTL runs.
            StringBuilder result = new StringBuilder(shaped.Length);
            for (int i = runs.Count - 1; i >= 0; i--)
            {
                TextRun run = runs[i];
                if (run.IsLtr)
                {
                    result.Append(run.Text);
                }
                else
                {
                    for (int j = run.Text.Length - 1; j >= 0; j--)
                        result.Append(MirrorBracket(run.Text[j]));
                }
            }

            return result.ToString();
        }

        private static char MirrorBracket(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '{': return '}';
                case '}': return '{';
                case '<': return '>';
                case '>': return '<';
                default: return c;
            }
        }

        private static bool IsAlefLigatureTarget(char c)
        {
            return c == '\u0627' || c == '\u0623' || c == '\u0625' || c == '\u0622';
        }

        private static char GetLamAlefLigature(char alef, bool prevConnects)
        {
            switch (alef)
            {
                case '\u0622': return prevConnects ? '\uFEF6' : '\uFEF5'; // لآ
                case '\u0623': return prevConnects ? '\uFEF8' : '\uFEF7'; // لأ
                case '\u0625': return prevConnects ? '\uFEFA' : '\uFEF9'; // لإ
                default:       return prevConnects ? '\uFEFC' : '\uFEFB'; // لا
            }
        }

        private static bool ConnectsToNext(char c)
        {
            GlyphForms forms;
            return GlyphMap.TryGetValue(c, out forms) && forms.ConnectsAfter;
        }

        private static bool IsArabicLetter(char c)
        {
            return GlyphMap.ContainsKey(c);
        }

        private static bool IsDiacritic(char c)
        {
            return (c >= '\u064B' && c <= '\u065F') || c == '\u0670';
        }

        private static bool IsLtrChar(char c)
        {
            return (c >= 'A' && c <= 'Z') ||
                   (c >= 'a' && c <= 'z') ||
                   (c >= '0' && c <= '9') ||
                   (c >= '\u0660' && c <= '\u0669'); // Arabic-Indic digits are written LTR
        }

        private static bool IsNeutralChar(char c)
        {
            return char.IsWhiteSpace(c) ||
                   char.IsPunctuation(c) ||
                   char.IsSymbol(c);
        }

        public static bool ContainsArabic(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (char c in text)
            {
                if ((c >= '\u0600' && c <= '\u06FF') || (c >= '\u0750' && c <= '\u077F'))
                    return true;
            }
            return false;
        }
    }
}
