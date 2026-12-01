using System;
using System.Collections.Generic;
using ArSL.Utils;
using UnityEngine;

namespace ArSL.Data
{
    /// <summary>
    /// Central runtime repository for Arabic Sign Language letters, numbers, words, and video lessons.
    /// Uses greedy longest-phrase matching for natural whole-word/verb signing,
    /// falling back to character-by-character fingerspelling only for names or unknown words.
    /// </summary>
    public class SignDatabaseService
    {
        private readonly SignDatabaseData _data;
        private readonly Dictionary<string, SignEntry> _tokenLookup = new Dictionary<string, SignEntry>();
        private readonly Dictionary<string, SignEntry> _wordLookup = new Dictionary<string, SignEntry>();
        private readonly Dictionary<string, SignEntry> _idLookup = new Dictionary<string, SignEntry>();
        private int _maxPhraseWordCount = 1;

        public IReadOnlyList<SignEntry> Letters => _data.letters;
        public IReadOnlyList<SignEntry> Numbers => _data.numbers;
        public IReadOnlyList<SignEntry> Words => _data.words;
        public IReadOnlyList<SignEntry> Days => _data.days;
        public IReadOnlyList<SignEntry> Family => _data.family;
        public IReadOnlyList<VideoLessonEntry> VideoLessons => _data.videoLessons;

        public SignDatabaseService(SignDatabaseData data)
        {
            _data = data ?? new SignDatabaseData();
            BuildLookups();
        }

        public static SignDatabaseService LoadDefault()
        {
            TextAsset jsonAsset = Resources.Load<TextAsset>("Data/arsl_database");
            if (jsonAsset != null && !string.IsNullOrEmpty(jsonAsset.text))
            {
                SignDatabaseData parsed = JsonUtility.FromJson<SignDatabaseData>(jsonAsset.text);
                if (parsed != null)
                    return new SignDatabaseService(parsed);
            }

            SignDatabaseSO so = Resources.Load<SignDatabaseSO>("Data/SignDatabase");
            if (so != null)
                return new SignDatabaseService(so.ToData());

            Debug.LogWarning("[ArSL] arsl_database.json and SignDatabase asset were not found in Resources/Data.");
            return new SignDatabaseService(new SignDatabaseData());
        }

        private void BuildLookups()
        {
            _tokenLookup.Clear();
            _wordLookup.Clear();
            _idLookup.Clear();
            _maxPhraseWordCount = 1;

            RegisterEntries(_data.letters, isWord: false);
            RegisterEntries(_data.numbers, isWord: false);
            RegisterEntries(_data.words, isWord: true);
            RegisterEntries(_data.days, isWord: true);
            RegisterEntries(_data.family, isWord: true);
        }

        private void RegisterEntries(List<SignEntry> entries, bool isWord)
        {
            if (entries == null) return;
            foreach (SignEntry entry in entries)
            {
                if (entry == null) continue;
                if (!string.IsNullOrEmpty(entry.id))
                    _idLookup[entry.id] = entry;

                Dictionary<string, SignEntry> target = isWord ? _wordLookup : _tokenLookup;
                RegisterKey(target, entry.characterOrText, entry, isWord);

                if (entry.aliases != null)
                {
                    foreach (string alias in entry.aliases)
                        RegisterKey(target, alias, entry, isWord);
                }
            }
        }

        private void RegisterKey(Dictionary<string, SignEntry> target, string rawKey, SignEntry entry, bool trackWordCount)
        {
            string key = ArabicSignNormalizer.NormalizePhrase(rawKey);
            if (string.IsNullOrEmpty(key)) return;

            if (!target.ContainsKey(key))
                target[key] = entry;

            if (trackWordCount)
            {
                int wordCount = key.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
                if (wordCount > _maxPhraseWordCount)
                    _maxPhraseWordCount = wordCount;
            }
        }

        public SignEntry GetById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            _idLookup.TryGetValue(id, out SignEntry entry);
            return entry;
        }

        public SignEntry FindWordSign(string phrase)
        {
            string normalized = ArabicSignNormalizer.NormalizePhrase(phrase);
            if (string.IsNullOrEmpty(normalized)) return null;
            _wordLookup.TryGetValue(normalized, out SignEntry entry);
            return entry;
        }

        public SignEntry FindCharacterSign(string token)
        {
            string normalized = ArabicSignNormalizer.NormalizePhrase(token);
            if (string.IsNullOrEmpty(normalized)) return null;
            _tokenLookup.TryGetValue(normalized, out SignEntry entry);
            return entry;
        }

        /// <summary>
        /// Translates any Arabic sentence, name, or number into a natural ArSL sequence:
        /// Matches multi-word phrases & single words/verbs first (greedy longest match),
        /// and only fingerspells proper names, numbers, or unknown words.
        /// </summary>
        public List<SignSequenceStep> TranslateToSignSequence(string input, bool preferWholeWords = true)
        {
            List<SignSequenceStep> sequence = new List<SignSequenceStep>();
            string normalized = ArabicSignNormalizer.NormalizePhrase(input);
            if (string.IsNullOrEmpty(normalized))
                return sequence;

            string[] words = normalized.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int i = 0;

            while (i < words.Length)
            {
                bool matchedPhrase = false;

                if (preferWholeWords)
                {
                    int maxSpan = Mathf.Min(_maxPhraseWordCount, words.Length - i);
                    for (int span = maxSpan; span >= 1; span--)
                    {
                        string candidate = string.Join(" ", words, i, span);
                        SignEntry match = FindWordSign(candidate);
                        if (match != null)
                        {
                            if (sequence.Count > 0)
                                sequence.Add(new SignSequenceStep(null, " ", isPause: true, isWholeWord: false));

                            sequence.Add(new SignSequenceStep(match, candidate, isPause: false, isWholeWord: true));
                            i += span;
                            matchedPhrase = true;
                            break;
                        }
                    }
                }

                if (matchedPhrase)
                    continue;

                // Fingerspell unknown words / proper names / numbers
                if (sequence.Count > 0)
                    sequence.Add(new SignSequenceStep(null, " ", isPause: true, isWholeWord: false));

                List<string> charTokens = ArabicSignNormalizer.TokenizeCharacters(words[i]);
                foreach (string token in charTokens)
                {
                    SignEntry charSign = FindCharacterSign(token);
                    if (charSign != null)
                        sequence.Add(new SignSequenceStep(charSign, token, isPause: false, isWholeWord: false));
                }

                i++;
            }

            return sequence;
        }

        public List<SignEntry> GetAllQuizPool(SignCategory category)
        {
            switch (category)
            {
                case SignCategory.Letter: return new List<SignEntry>(_data.letters);
                case SignCategory.Number: return new List<SignEntry>(_data.numbers);
                case SignCategory.Word: return new List<SignEntry>(_data.words);
                case SignCategory.DayOfWeek: return new List<SignEntry>(_data.days);
                case SignCategory.Family: return new List<SignEntry>(_data.family);
                default: return new List<SignEntry>(_data.letters);
            }
        }
    }

    public readonly struct SignSequenceStep
    {
        public readonly SignEntry Sign;
        public readonly string Token;
        public readonly bool IsPause;
        public readonly bool IsWholeWord;

        public SignSequenceStep(SignEntry sign, string token, bool isPause, bool isWholeWord = false)
        {
            Sign = sign;
            Token = token;
            IsPause = isPause;
            IsWholeWord = isWholeWord;
        }
    }
}
