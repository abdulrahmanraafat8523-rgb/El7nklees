using System;
using System.Collections.Generic;

namespace ArSL.Data
{
    public enum SignCategory
    {
        Letter = 0,
        Number = 1,
        Word = 2,
        DayOfWeek = 3,
        Family = 4
    }

    [Serializable]
    public class SignEntry
    {
        public string id;
        public SignCategory category;
        public string characterOrText;
        public string displayName;
        public string description;
        public string handShapeHint;
        public string imageResourcePath;
        public string videoFileName;
        public string[] aliases;
        public bool isDynamicMotion;
        public string motionStyle;
    }

    [Serializable]
    public class VideoLessonEntry
    {
        public string id;
        public string title;
        public string category;
        public string description;
        public string videoFileName;
        public string demoTextToSpell;
    }

    [Serializable]
    public class SignDatabaseData
    {
        public List<SignEntry> letters = new List<SignEntry>();
        public List<SignEntry> numbers = new List<SignEntry>();
        public List<SignEntry> words = new List<SignEntry>();
        public List<SignEntry> days = new List<SignEntry>();
        public List<SignEntry> family = new List<SignEntry>();
        public List<VideoLessonEntry> videoLessons = new List<VideoLessonEntry>();
    }
}
