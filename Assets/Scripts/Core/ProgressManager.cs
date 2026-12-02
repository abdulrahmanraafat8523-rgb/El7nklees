using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArSL.Core
{
    [Serializable]
    public class UserProgressData
    {
        public List<string> learnedSignIds = new List<string>();
        public List<string> completedVideoIds = new List<string>();
        public int totalQuizzesCompleted;
        public int totalQuestionsAnswered;
        public int totalCorrectAnswers;
        public int bestQuizStreak;
    }

    /// <summary>
    /// Persists learned letters/numbers/words and quiz statistics locally via PlayerPrefs JSON.
    /// </summary>
    public class ProgressManager
    {
        private const string SaveKey = "ArSL_UserProgress_v1";
        private readonly UserProgressData _data;
        private readonly HashSet<string> _learnedSet;
        private readonly HashSet<string> _completedVideoSet;

        public event Action OnProgressChanged;

        public int LearnedCount => _learnedSet.Count;
        public int CompletedVideoCount => _completedVideoSet.Count;
        public int TotalQuizzesCompleted => _data.totalQuizzesCompleted;
        public int TotalQuestionsAnswered => _data.totalQuestionsAnswered;
        public int TotalCorrectAnswers => _data.totalCorrectAnswers;
        public int BestQuizStreak => _data.bestQuizStreak;

        public float OverallAccuracyPercent =>
            _data.totalQuestionsAnswered > 0
                ? (_data.totalCorrectAnswers * 100f) / _data.totalQuestionsAnswered
                : 0f;

        public ProgressManager()
        {
            string raw = PlayerPrefs.GetString(SaveKey, string.Empty);
            _data = !string.IsNullOrEmpty(raw)
                ? JsonUtility.FromJson<UserProgressData>(raw) ?? new UserProgressData()
                : new UserProgressData();

            _learnedSet = new HashSet<string>(_data.learnedSignIds ?? new List<string>());
            _completedVideoSet = new HashSet<string>(_data.completedVideoIds ?? new List<string>());
        }

        public bool IsSignLearned(string signId)
        {
            return !string.IsNullOrEmpty(signId) && _learnedSet.Contains(signId);
        }

        public void SetSignLearned(string signId, bool learned)
        {
            if (string.IsNullOrEmpty(signId)) return;

            bool changed = learned ? _learnedSet.Add(signId) : _learnedSet.Remove(signId);
            if (!changed) return;

            _data.learnedSignIds = new List<string>(_learnedSet);
            Save();
            OnProgressChanged?.Invoke();
        }

        public bool IsVideoCompleted(string videoId)
        {
            return !string.IsNullOrEmpty(videoId) && _completedVideoSet.Contains(videoId);
        }

        public void MarkVideoCompleted(string videoId)
        {
            if (string.IsNullOrEmpty(videoId)) return;
            if (_completedVideoSet.Add(videoId))
            {
                _data.completedVideoIds = new List<string>(_completedVideoSet);
                Save();
                OnProgressChanged?.Invoke();
            }
        }

        public void RecordQuizResult(int answered, int correct, int maxStreak)
        {
            _data.totalQuizzesCompleted++;
            _data.totalQuestionsAnswered += Mathf.Max(0, answered);
            _data.totalCorrectAnswers += Mathf.Max(0, correct);
            if (maxStreak > _data.bestQuizStreak)
                _data.bestQuizStreak = maxStreak;

            Save();
            OnProgressChanged?.Invoke();
        }

        public void ResetAll()
        {
            _learnedSet.Clear();
            _completedVideoSet.Clear();
            _data.learnedSignIds.Clear();
            _data.completedVideoIds.Clear();
            _data.totalQuizzesCompleted = 0;
            _data.totalQuestionsAnswered = 0;
            _data.totalCorrectAnswers = 0;
            _data.bestQuizStreak = 0;
            Save();
            OnProgressChanged?.Invoke();
        }

        public void ForceSave()
        {
            Save();
        }

        private void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(_data));
            PlayerPrefs.Save();
        }
    }
}
