using System.Collections.Generic;
using System.Text;

namespace Felfel.Localization
{
    /// <summary>
    /// Arabic contextual shaping and RTL reordering for TextMeshPro.
    ///
    /// WHY THIS EXISTS: TextMeshPro does not run OpenType GSUB, so it cannot pick the
    /// initial/medial/final glyph for an Arabic letter by itself - it renders each code point
    /// in isolation, left to right, which produces disconnected, backwards text. The usual fix
    /// is the RTLTMPro package, which this environment's network policy cannot reach, so the
    /// equivalent is implemented here. See docs/REBUILD_NOTES.md.
    ///
    /// WHAT IT DOES:
    ///   1. picks the contextual form of every Arabic letter from its neighbours,
    ///   2. joins lam+alef into the single ligature glyph Arabic typography requires,
    ///   3. reverses the run so TMP's left-to-right layout draws it right to left.
    ///
    /// IMPORTANT: the isolated form is emitted as the BASE code point (U+0628), not the
    /// Presentation-Forms-B isolated code point (U+FE8F). Modern Arabic fonts - Cairo included -
    /// map the base code point to the isolated glyph and frequently ship no FE8F..FEF4 isolated
    /// forms at all. Emitting FE8F would render tofu in exactly the font this game ships.
    ///
    /// Diacritics (harakat) are carried along with the letter they attach to. This slice has no
    /// harakat in child-facing copy; the Sound Forest adventure will need that path tested.
    /// </summary>
    public static class ArabicShaper
    {
        // Contextual forms: { isolated(base), final, initial, medial }.
        // A null initial/medial marks a letter that never connects to what follows
        // (ا د ذ ر ز و and the hamza carriers), which is what drives the joining logic.
        private struct Forms
        {
            public readonly char Final, Initial, Medial;
            public readonly bool ConnectsAfter;
            public Forms(char final, char initial, char medial, bool connectsAfter)
            { Final = final; Initial = initial; Medial = medial; ConnectsAfter = connectsAfter; }
        }

        private static readonly Dictionary<char, Forms> Table = new Dictionary<char, Forms>()
        {
            ['ء'] = new Forms('ء', 'ء', 'ء', false),   // ء hamza
            ['آ'] = new Forms('ﺂ', 'آ', 'ﺂ', false),   // آ alef madda
            ['أ'] = new Forms('ﺄ', 'أ', 'ﺄ', false),   // أ alef hamza above
            ['ؤ'] = new Forms('ﺆ', 'ؤ', 'ﺆ', false),   // ؤ waw hamza
            ['إ'] = new Forms('ﺈ', 'إ', 'ﺈ', false),   // إ alef hamza below
            ['ئ'] = new Forms('ﺊ', 'ﺋ', 'ﺌ', true),    // ئ yeh hamza
            ['ا'] = new Forms('ﺎ', 'ا', 'ﺎ', false),   // ا alef
            ['ب'] = new Forms('ﺐ', 'ﺑ', 'ﺒ', true),    // ب beh
            ['ة'] = new Forms('ﺔ', 'ة', 'ﺔ', false),   // ة teh marbuta
            ['ت'] = new Forms('ﺖ', 'ﺗ', 'ﺘ', true),    // ت teh
            ['ث'] = new Forms('ﺚ', 'ﺛ', 'ﺜ', true),    // ث theh
            ['ج'] = new Forms('ﺞ', 'ﺟ', 'ﺠ', true),    // ج jeem
            ['ح'] = new Forms('ﺢ', 'ﺣ', 'ﺤ', true),    // ح hah
            ['خ'] = new Forms('ﺦ', 'ﺧ', 'ﺨ', true),    // خ khah
            ['د'] = new Forms('ﺪ', 'د', 'ﺪ', false),   // د dal
            ['ذ'] = new Forms('ﺬ', 'ذ', 'ﺬ', false),   // ذ thal
            ['ر'] = new Forms('ﺮ', 'ر', 'ﺮ', false),   // ر reh
            ['ز'] = new Forms('ﺰ', 'ز', 'ﺰ', false),   // ز zain
            ['س'] = new Forms('ﺲ', 'ﺳ', 'ﺴ', true),    // س seen
            ['ش'] = new Forms('ﺶ', 'ﺷ', 'ﺸ', true),    // ش sheen
            ['ص'] = new Forms('ﺺ', 'ﺻ', 'ﺼ', true),    // ص sad
            ['ض'] = new Forms('ﺾ', 'ﺿ', 'ﻀ', true),    // ض dad
            ['ط'] = new Forms('ﻂ', 'ﻃ', 'ﻄ', true),    // ط tah
            ['ظ'] = new Forms('ﻆ', 'ﻇ', 'ﻈ', true),    // ظ zah
            ['ع'] = new Forms('ﻊ', 'ﻋ', 'ﻌ', true),    // ع ain
            ['غ'] = new Forms('ﻎ', 'ﻏ', 'ﻐ', true),    // غ ghain
            ['ـ'] = new Forms('ـ', 'ـ', 'ـ', true),    // ـ tatweel
            ['ف'] = new Forms('ﻒ', 'ﻓ', 'ﻔ', true),    // ف feh
            ['ق'] = new Forms('ﻖ', 'ﻗ', 'ﻘ', true),    // ق qaf
            ['ك'] = new Forms('ﻚ', 'ﻛ', 'ﻜ', true),    // ك kaf
            ['ل'] = new Forms('ﻞ', 'ﻟ', 'ﻠ', true),    // ل lam
            ['م'] = new Forms('ﻢ', 'ﻣ', 'ﻤ', true),    // م meem
            ['ن'] = new Forms('ﻦ', 'ﻧ', 'ﻨ', true),    // ن noon
            ['ه'] = new Forms('ﻪ', 'ﻫ', 'ﻬ', true),    // ه heh
            ['و'] = new Forms('ﻮ', 'و', 'ﻮ', false),   // و waw
            ['ى'] = new Forms('ﻰ', 'ﯨ', 'ﯩ', false),   // ى alef maksura
            ['ي'] = new Forms('ﻲ', 'ﻳ', 'ﻴ', true),    // ي yeh
            ['ٱ'] = new Forms('ﭑ', 'ٱ', 'ﭑ', false),   // ٱ alef wasla
            ['پ'] = new Forms('ﭗ', 'ﭘ', 'ﭙ', true),    // پ peh
            ['چ'] = new Forms('ﭻ', 'ﭼ', 'ﭽ', true),    // چ tcheh
            ['ڤ'] = new Forms('ﭫ', 'ﭬ', 'ﭭ', true),    // ڤ veh
            ['گ'] = new Forms('ﮓ', 'ﮔ', 'ﮕ', true),    // گ gaf
        };

        // lam + alef must become one glyph; rendering them separately is a typographic error.
        private static readonly Dictionary<char, char> LamAlef = new Dictionary<char, char>()
        {
            ['آ'] = 'ﻵ',   // lam + alef madda
            ['أ'] = 'ﻷ',   // lam + alef hamza above
            ['إ'] = 'ﻹ',   // lam + alef hamza below
            ['ا'] = 'ﻻ',   // lam + alef
        };

        private static bool IsHaraka(char c) =>
            (c >= 'ً' && c <= 'ْ') || c == 'ٓ' || c == 'ٔ' ||
            c == 'ٕ' || c == 'ٰ';

        private static bool IsArabicLetter(char c) => Table.ContainsKey(c);

        /// <summary>True if the string contains any Arabic-script character.</summary>
        public static bool ContainsArabic(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
                if ((c >= '؀' && c <= 'ۿ') || (c >= 'ﭐ' && c <= '﻿'))
                    return true;
            return false;
        }

        /// <summary>
        /// Shape and reorder an Arabic string for TextMeshPro. Returns the input unchanged
        /// when it contains no Arabic, so it is safe to route every localized string through.
        /// </summary>
        public static string Shape(string input)
        {
            if (!ContainsArabic(input)) return input;

            var lines = input.Split('\n');
            var outLines = new string[lines.Length];
            for (int i = 0; i < lines.Length; i++) outLines[i] = ShapeLine(lines[i]);
            return string.Join("\n", outLines);
        }

        private static string ShapeLine(string line)
        {
            // 1. Fold lam+alef pairs first; they behave as a single letter for joining.
            var folded = new List<char>(line.Length);
            var marks = new List<List<char>>(line.Length);
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (IsHaraka(c))
                {
                    if (marks.Count > 0) marks[marks.Count - 1].Add(c);
                    continue;
                }
                if (c == 'ل' && i + 1 < line.Length && LamAlef.ContainsKey(line[i + 1]))
                {
                    folded.Add(LamAlef[line[i + 1]]);
                    marks.Add(new List<char>());
                    i++;
                    continue;
                }
                folded.Add(c);
                marks.Add(new List<char>());
            }

            // 2. Pick each letter's contextual form from its neighbours.
            var shaped = new char[folded.Count];
            for (int i = 0; i < folded.Count; i++)
            {
                char c = folded[i];
                if (!IsArabicLetter(c)) { shaped[i] = c; continue; }

                bool joinPrev = i > 0 && IsArabicLetter(folded[i - 1]) && Table[folded[i - 1]].ConnectsAfter;
                bool joinNext = i + 1 < folded.Count && IsArabicLetter(folded[i + 1]);

                var f = Table[c];
                if (!f.ConnectsAfter) joinNext = false;

                if (joinPrev && joinNext) shaped[i] = f.Medial;
                else if (joinPrev) shaped[i] = f.Final;
                else if (joinNext) shaped[i] = f.Initial;
                else shaped[i] = c;               // isolated == the base code point, see class docs
            }

            // 3. Reverse into visual order, keeping Latin/digit runs internally left-to-right
            //    and re-attaching each letter's diacritics after it.
            return Reverse(shaped, marks);
        }

        // Digits and Latin run left-to-right even inside an RTL line, so they must be emitted
        // forwards. Arabic-Indic digits (٠-٩) are numbers, not letters: without this, "١٠" (ten)
        // reverses into "٠١" (which reads as one-zero) - the exact digit range this game uses.
        private static bool IsNeutralRun(char c) =>
            (c >= '0' && c <= '9') ||
            (c >= '٠' && c <= '٩') ||      // U+0660..U+0669 Arabic-Indic
            (c >= '۰' && c <= '۹') ||      // U+06F0..U+06F9 extended Arabic-Indic
            (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
            c == '.' || c == ':' || c == '%' || c == '+' || c == '-' || c == '/';

        private static readonly Dictionary<char, char> Mirrored = new Dictionary<char, char>()
        {
            ['('] = ')', [')'] = '(', ['['] = ']', [']'] = '[',
            ['{'] = '}', ['}'] = '{', ['<'] = '>', ['>'] = '<',
        };

        private static string Reverse(char[] shaped, List<List<char>> marks)
        {
            var sb = new StringBuilder(shaped.Length + 8);
            int i = shaped.Length - 1;
            while (i >= 0)
            {
                if (IsNeutralRun(shaped[i]))
                {
                    // Walk back to the start of the Latin/numeric run, then emit it forwards
                    // so "10" stays "10" rather than becoming "01".
                    int end = i;
                    while (i >= 0 && IsNeutralRun(shaped[i])) i--;
                    for (int k = i + 1; k <= end; k++)
                    {
                        sb.Append(shaped[k]);
                        foreach (char m in marks[k]) sb.Append(m);
                    }
                    continue;
                }

                char c = shaped[i];
                char m2;
                sb.Append(Mirrored.TryGetValue(c, out m2) ? m2 : c);
                foreach (char mk in marks[i]) sb.Append(mk);
                i--;
            }
            return sb.ToString();
        }

        /// <summary>
        /// Convert ASCII digits to Arabic-Indic ١٢٣. The child-facing Arabic experience uses
        /// these everywhere per the product contract.
        /// </summary>
        public static string ToArabicIndicDigits(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
                sb.Append(c >= '0' && c <= '9' ? (char)('٠' + (c - '0')) : c);
            return sb.ToString();
        }

        /// <summary>Arabic-Indic numeral string for a value, e.g. 10 -> "١٠".</summary>
        public static string Number(int value) => ToArabicIndicDigits(value.ToString());
    }
}
