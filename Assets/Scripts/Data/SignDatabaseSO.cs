using System.Collections.Generic;
using UnityEngine;

namespace ArSL.Data
{
    /// <summary>
    /// Optional ScriptableObject asset so designers can edit signs directly in the Unity Inspector.
    /// At runtime, SignDatabaseService loads this asset if present, or falls back to Resources/Data/arsl_database.json.
    /// </summary>
    [CreateAssetMenu(fileName = "SignDatabase", menuName = "ArSL/Sign Database")]
    public class SignDatabaseSO : ScriptableObject
    {
        public List<SignEntry> letters = new List<SignEntry>();
        public List<SignEntry> numbers = new List<SignEntry>();
        public List<SignEntry> words = new List<SignEntry>();
        public List<SignEntry> days = new List<SignEntry>();
        public List<SignEntry> family = new List<SignEntry>();
        public List<VideoLessonEntry> videoLessons = new List<VideoLessonEntry>();

        public SignDatabaseData ToData()
        {
            return new SignDatabaseData
            {
                letters = new List<SignEntry>(letters),
                numbers = new List<SignEntry>(numbers),
                words = new List<SignEntry>(words),
                days = new List<SignEntry>(days),
                family = new List<SignEntry>(family),
                videoLessons = new List<VideoLessonEntry>(videoLessons)
            };
        }

        public void LoadFromData(SignDatabaseData data)
        {
            if (data == null) return;
            letters = data.letters ?? new List<SignEntry>();
            numbers = data.numbers ?? new List<SignEntry>();
            words = data.words ?? new List<SignEntry>();
            days = data.days ?? new List<SignEntry>();
            family = data.family ?? new List<SignEntry>();
            videoLessons = data.videoLessons ?? new List<VideoLessonEntry>();
        }
    }
}
