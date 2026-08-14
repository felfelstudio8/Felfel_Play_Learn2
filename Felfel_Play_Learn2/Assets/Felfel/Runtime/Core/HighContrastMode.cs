using System.Collections.Generic;
using UnityEngine;

namespace Felfel.Core
{
    /// <summary>
    /// The parent-toggled high-contrast mode.
    ///
    /// It raises the luminance separation between the two answer choices and everything else, so
    /// a child with low vision can find the choices without hunting. It does this in two ways,
    /// both of which are deliberately NOT colour-coding:
    ///
    ///   1. A scrim darkens the decorative depth layers, dropping the backdrop's contrast so it
    ///      stops competing with the learning target.
    ///   2. Each choice target gains a solid dark rim, which is a SHAPE cue - it reads for a
    ///      colour-blind child and in greyscale.
    ///
    /// It never marks one choice differently from the other. Both targets are treated
    /// identically, because encoding correctness by appearance is exactly what the contract
    /// forbids. This mode changes legibility, never meaning.
    /// </summary>
    [DisallowMultipleComponent]
    public class HighContrastMode : MonoBehaviour
    {
        [Tooltip("Decorative layers that get dimmed. Never the choices or the character.")]
        [SerializeField] private SpriteRenderer[] decorativeLayers = new SpriteRenderer[0];

        [Tooltip("Full-screen scrim placed above the backdrop and below the choices.")]
        [SerializeField] private SpriteRenderer scrim;

        [Tooltip("Rim renderers on the choice targets, enabled together in high contrast.")]
        [SerializeField] private SpriteRenderer[] choiceRims = new SpriteRenderer[0];

        [Range(0f, 0.85f)]
        [SerializeField] private float scrimOpacity = 0.42f;

        private readonly List<Color> _originalColours = new List<Color>();

        private void Awake()
        {
            _originalColours.Clear();
            for (int i = 0; i < decorativeLayers.Length; i++)
                _originalColours.Add(decorativeLayers[i] != null ? decorativeLayers[i].color : Color.white);
        }

        private void OnEnable()
        {
            Settings.Changed += Apply;
            Apply();
        }

        private void OnDisable()
        {
            Settings.Changed -= Apply;
        }

        public void Apply()
        {
            bool on = Settings.HighContrast;

            if (scrim != null)
            {
                scrim.gameObject.SetActive(on);
                if (on)
                {
                    Color c = FelfelPalette.EarthBrown;
                    c.a = scrimOpacity;
                    scrim.color = c;
                }
            }

            // Decorative depth is pushed back so the choices sit clearly in front of it.
            for (int i = 0; i < decorativeLayers.Length; i++)
            {
                if (decorativeLayers[i] == null) continue;
                Color original = i < _originalColours.Count ? _originalColours[i] : Color.white;
                decorativeLayers[i].color = on
                    ? new Color(original.r * 0.62f, original.g * 0.62f, original.b * 0.62f, original.a)
                    : original;
            }

            // Both rims, always together. Never one and not the other.
            for (int i = 0; i < choiceRims.Length; i++)
            {
                if (choiceRims[i] == null) continue;
                choiceRims[i].gameObject.SetActive(on);
                if (on) choiceRims[i].color = FelfelPalette.EarthBrown;
            }
        }

        /// <summary>
        /// Measured contrast between a choice target and what sits behind it, for the validator
        /// and for an honest accessibility claim. WCAG AA for large graphics is 3:1.
        /// </summary>
        public static float ContrastAgainstBackdrop(Color choice, Color backdrop, bool highContrast)
        {
            Color effective = highContrast
                ? new Color(backdrop.r * 0.62f, backdrop.g * 0.62f, backdrop.b * 0.62f, backdrop.a)
                : backdrop;
            return FelfelPalette.ContrastRatio(choice, effective);
        }
    }
}
