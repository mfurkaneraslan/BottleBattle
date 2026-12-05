using UnityEngine;

namespace BottleBattle
{
    public enum GameLanguage
    {
        English = 0,
        Turkish = 1
    }

    /// <summary>
    /// Tiny two-language text helper. Each call site passes the English and Turkish text
    /// side by side, so translations stay next to the UI that uses them.
    /// </summary>
    public static class Loc
    {
        private const string LanguageKey = "BottleBattle.Language";
        private static GameLanguage? cached;

        public static GameLanguage Language
        {
            get
            {
                cached ??= (GameLanguage)Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey, 0), 0, 1);
                return cached.Value;
            }
            set
            {
                cached = value;
                PlayerPrefs.SetInt(LanguageKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static bool Turkish => Language == GameLanguage.Turkish;

        /// <summary>Returns the text for the current language.</summary>
        public static string T(string english, string turkish) => Turkish ? turkish : english;
    }
}
