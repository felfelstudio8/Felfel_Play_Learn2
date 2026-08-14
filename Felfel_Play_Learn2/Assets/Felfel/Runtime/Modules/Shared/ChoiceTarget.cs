using UnityEngine;
using Felfel.Core;
using Felfel.Input;

namespace Felfel.Modules.Shared
{
    /// <summary>
    /// One of the two answer places in the world - a garden gate, a house window, a save pad.
    ///
    /// It is never an anonymous rectangle: the visual is an approved prop, and the collider is
    /// sized from that prop's own bounds. The minimum size check enforces the accessibility
    /// floor (48 dp, with primary child actions substantially larger) in world units.
    /// </summary>
    [DisallowMultipleComponent]
    public class ChoiceTarget : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private BoxCollider2D hit;
        [SerializeField] private ChoiceTargetTag sideTag;
        [SerializeField] private SpriteRenderer highlightRing;

        [Tooltip("Solid rim shown only in high-contrast mode. A shape cue, not a colour cue, "
               + "and applied to both targets identically so it never encodes correctness.")]
        [SerializeField] private SpriteRenderer contrastRim;

        private Vector3 _baseScale;
        private TweenHandle _idle;

        public ChoiceSide Side
        {
            get { return sideTag != null ? sideTag.Side : ChoiceSide.None; }
            set { if (sideTag != null) sideTag.Side = value; }
        }

        public SpriteRenderer Visual { get { return visual; } }

        private void Awake()
        {
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (hit == null) hit = GetComponent<BoxCollider2D>();
            if (sideTag == null) sideTag = GetComponent<ChoiceTargetTag>();
            _baseScale = transform.localScale;
            SetHighlight(false);
            ApplyContrast();
        }

        private void OnEnable() { Settings.Changed += ApplyContrast; ApplyContrast(); }
        private void OnDisable() { Settings.Changed -= ApplyContrast; }

        private void ApplyContrast()
        {
            if (contrastRim == null) return;
            bool on = Settings.HighContrast;
            contrastRim.gameObject.SetActive(on);
            if (on) contrastRim.color = FelfelPalette.EarthBrown;
        }

        public SpriteRenderer ContrastRim { get { return contrastRim; } }

        public void SetSprite(Sprite s)
        {
            if (visual != null) visual.sprite = s;
            FitColliderToVisual();
        }

        /// <summary>Collider follows the art, so the touchable area is exactly the thing seen.</summary>
        public void FitColliderToVisual()
        {
            if (hit == null || visual == null || visual.sprite == null) return;
            Bounds b = visual.bounds;
            Vector3 scale = transform.lossyScale;
            float sx = Mathf.Abs(scale.x) < 0.0001f ? 1f : scale.x;
            float sy = Mathf.Abs(scale.y) < 0.0001f ? 1f : scale.y;
            hit.size = new Vector2(Mathf.Abs(b.size.x / sx), Mathf.Abs(b.size.y / sy));
        }

        public void SetInteractive(bool on)
        {
            if (hit != null) hit.enabled = on;
            if (on) StartIdlePulse(); else StopIdlePulse();
        }

        /// <summary>
        /// A slow breathing pulse while a choice is open. This is the non-verbal "you can touch
        /// this now" cue a non-reading child relies on.
        /// </summary>
        private void StartIdlePulse()
        {
            StopIdlePulse();
            _idle = Tween.Play(1.6f, t =>
            {
                if (this == null) return;
                float s = 1f + Mathf.Sin(t * Mathf.PI * 2f) * 0.022f;
                transform.localScale = _baseScale * s;
            }, EaseType.Linear, 0f, StartIdlePulse);
        }

        private void StopIdlePulse()
        {
            if (_idle.IsActive) _idle.Cancel();
            transform.localScale = _baseScale;
        }

        /// <summary>
        /// Ring used during a gentle repair to walk attention across each target in turn.
        /// Shape and motion, never colour alone - the ring animates so it reads without hue.
        /// </summary>
        public void SetHighlight(bool on)
        {
            if (highlightRing == null) return;
            highlightRing.gameObject.SetActive(on);
            if (!on) return;

            Color c = highlightRing.color;
            c.a = 0f;
            highlightRing.color = c;
            Tween.Play(0.5f, t =>
            {
                if (highlightRing == null) return;
                Color cc = highlightRing.color;
                cc.a = Mathf.Sin(t * Mathf.PI);
                highlightRing.color = cc;
                highlightRing.transform.localScale = Vector3.one * (0.9f + 0.25f * t);
            }, EaseType.OutQuad);
        }

        /// <summary>Tactile press feedback. Called the moment a touch lands, before resolution.</summary>
        public void PlayPress()
        {
            Tween.Punch(transform, 0.10f, 0.24f);
        }
    }
}
