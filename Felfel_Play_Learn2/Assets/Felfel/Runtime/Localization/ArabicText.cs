using TMPro;
using UnityEngine;

namespace Felfel.Localization
{
    /// <summary>
    /// Attach beside any TMP_Text that shows a localized string. It resolves the key, shapes the
    /// Arabic, and sets right-to-left alignment - so no scene ever contains a raw Arabic literal
    /// that would render disconnected and backwards.
    ///
    /// Setting text directly on the TMP component instead of going through this is the mistake
    /// this component exists to prevent; the content validator flags TMP_Texts that carry Arabic
    /// characters without an ArabicText alongside them.
    /// </summary>
    [DisallowMultipleComponent]
    public class ArabicText : MonoBehaviour
    {
        [SerializeField] private TMP_Text target;
        [SerializeField] private string locKey;

        /// <summary>Set when the string is built at runtime (e.g. a count) rather than from a key.</summary>
        private string _literalOverride;

        public string LocKey
        {
            get { return locKey; }
            set { locKey = value; _literalOverride = null; Refresh(); }
        }

        private void Awake()
        {
            if (target == null) target = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            Loc.LanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            Loc.LanguageChanged -= Refresh;
        }

        /// <summary>Show a string that was composed at runtime. It is shaped here, not by the caller.</summary>
        public void SetLiteral(string raw)
        {
            _literalOverride = raw;
            Refresh();
        }

        public void Refresh()
        {
            if (target == null) target = GetComponent<TMP_Text>();
            if (target == null) return;

            string shaped = _literalOverride != null
                ? ArabicShaper.Shape(_literalOverride)
                : (string.IsNullOrEmpty(locKey) ? "" : Loc.Get(locKey));

            target.text = shaped;

            // The shaper already produced visual order, so TMP must not reorder it again.
            target.isRightToLeftText = false;

            if (Loc.IsRtl)
            {
                if (target.alignment == TextAlignmentOptions.Left) target.alignment = TextAlignmentOptions.Right;
                else if (target.alignment == TextAlignmentOptions.TopLeft) target.alignment = TextAlignmentOptions.TopRight;
            }
        }
    }
}
