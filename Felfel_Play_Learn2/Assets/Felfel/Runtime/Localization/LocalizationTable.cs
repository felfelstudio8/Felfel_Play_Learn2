using System;
using System.Collections.Generic;
using UnityEngine;

namespace Felfel.Localization
{
    [Serializable]
    public class LocEntry
    {
        public string key;
        [TextArea(1, 3)] public string ar;
        [TextArea(1, 3)] public string en;
    }

    /// <summary>
    /// Every child-facing string lives here under a key. The content validator fails the build
    /// if a key referenced in a scene is missing, or if an Arabic value is empty - a blank
    /// Arabic string is the failure that produces an empty speech bubble in front of a child.
    /// </summary>
    [CreateAssetMenu(fileName = "LocalizationTable", menuName = "Felfel/Localization Table", order = 10)]
    public class LocalizationTable : ScriptableObject
    {
        public List<LocEntry> entries = new List<LocEntry>();

        private Dictionary<string, LocEntry> _index;

        public void BuildIndex()
        {
            _index = new Dictionary<string, LocEntry>(entries.Count);
            for (int i = 0; i < entries.Count; i++)
            {
                LocEntry e = entries[i];
                if (e == null || string.IsNullOrEmpty(e.key)) continue;
                _index[e.key] = e;
            }
        }

        public bool TryGet(string key, string lang, out string value)
        {
            if (_index == null) BuildIndex();
            value = null;
            LocEntry e;
            if (!_index.TryGetValue(key, out e)) return false;
            value = lang == "en" ? e.en : e.ar;
            return !string.IsNullOrEmpty(value);
        }

        public bool HasKey(string key)
        {
            if (_index == null) BuildIndex();
            return _index.ContainsKey(key);
        }
    }

    /// <summary>Static access point so a view can resolve a key without a reference chain.</summary>
    public static class Loc
    {
        private static LocalizationTable _table;
        private static string _lang = "ar";

        public static event Action LanguageChanged;

        public static string Language
        {
            get { return _lang; }
            set
            {
                if (_lang == value) return;
                _lang = (value == "en") ? "en" : "ar";
                if (LanguageChanged != null) LanguageChanged();
            }
        }

        public static bool IsRtl { get { return _lang == "ar"; } }

        public static void SetTable(LocalizationTable table)
        {
            _table = table;
            if (_table != null) _table.BuildIndex();
        }

        /// <summary>
        /// Resolve a key, already shaped for TextMeshPro. Missing keys return the key itself in
        /// brackets so a gap is obvious in a screenshot rather than silently blank.
        /// </summary>
        public static string Get(string key)
        {
            string raw;
            if (_table == null || !_table.TryGet(key, _lang, out raw))
                return "[" + key + "]";
            return ArabicShaper.Shape(raw);
        }

        /// <summary>Raw, unshaped value. Use for logs and editor tooling, never for display.</summary>
        public static string GetRaw(string key)
        {
            string raw;
            if (_table == null || !_table.TryGet(key, _lang, out raw)) return "[" + key + "]";
            return raw;
        }

        public static bool HasKey(string key) { return _table != null && _table.HasKey(key); }

        /// <summary>
        /// Format a count into the current language, using Arabic-Indic digits in Arabic.
        /// The numeric run is wrapped so it is not reversed inside an RTL line.
        /// </summary>
        public static string Number(int value)
        {
            return IsRtl ? ArabicShaper.Number(value) : value.ToString();
        }
    }
}
