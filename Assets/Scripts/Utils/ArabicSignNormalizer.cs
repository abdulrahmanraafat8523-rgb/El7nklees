using System.Collections.Generic;
using System.Text;

namespace ArSL.Utils
{
    /// <summary>
    /// Normalizes Arabic names, words, and numbers (including Arabic-Indic digits)
    /// into canonical sign tokens for ArSL fingerspelling and dictionary lookup.
    /// </summary>
    public static class ArabicSignNormalizer
    {
        private static readonly Dictionary<char, char> CharNormalizationMap = new Dictionary<char, char>
        {
            { 'أ', 'ا' },
            { 'إ', 'ا' },
            { 'آ', 'ا' },
            { 'ى', 'ي' },
            { 'ئ', 'ي' },
            { 'ؤ', 'و' },
            { '٠', '0' },
            { '١', '1' },
            { '٢', '2' },
            { '٣', '3' },
            { '٤', '4' },
            { '٥', '5' },
            { '٦', '6' },
            { '٧', '7' },
            { '٨', '8' },
            { '٩', '9' }
        };

        /// <summary>
        /// Strips diacritics and tatweel, normalizes Arabic-Indic digits, and maps Alef variants.
        /// Keeps spaces collapsed to single spaces.
        /// </summary>
        public static string NormalizePhrase(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return string.Empty;

            StringBuilder sb = new StringBuilder(input.Length);
            bool lastWasSpace = false;

            foreach (char raw in input.Trim())
            {
                if ((raw >= '\u064B' && raw <= '\u065F') || raw == '\u0670' || raw == '\u0640')
                    continue;

                if (char.IsWhiteSpace(raw))
                {
                    if (!lastWasSpace && sb.Length > 0)
                    {
                        sb.Append(' ');
                        lastWasSpace = true;
                    }
                    continue;
                }

                lastWasSpace = false;
                sb.Append(NormalizeChar(raw));
            }

            return sb.ToString().Trim();
        }

        public static char NormalizeChar(char c)
        {
            char mapped;
            return CharNormalizationMap.TryGetValue(c, out mapped) ? mapped : c;
        }

        /// <summary>
        /// Splits a word or name into character tokens suitable for letter-by-letter sign lookup.
        /// </summary>
        public static List<string> TokenizeCharacters(string input)
        {
            List<string> tokens = new List<string>();
            string normalized = NormalizePhrase(input);
            foreach (char c in normalized)
            {
                if (c == ' ')
                {
                    tokens.Add(" ");
                    continue;
                }

                // Skip punctuation that has no sign representation
                if (char.IsPunctuation(c) || char.IsSymbol(c))
                    continue;

                tokens.Add(c.ToString());
            }
            return tokens;
        }
    }
}
