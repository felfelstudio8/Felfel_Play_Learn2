using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Felfel.Core;
using Felfel.Input;
using Felfel.Audio;
using Felfel.Data;
using Felfel.Localization;
using Felfel.Modules.Shared;

namespace Felfel.Modules.NumberGarden
{
    /// <summary>
    /// The Number Garden skin. All flow lives in TwoChoiceRound; this supplies the fantasy:
    /// counting real fruit and creatures, choosing between two garden gates, and watching the
    /// chosen route open into the garden.
    ///
    /// The choices are physical gates with number plaques, never cards. A correct answer opens
    /// the gate, a dragonfly lands on it a beat later, and the quantity is reinforced by the
    /// ladybug parade rather than by a number appearing on screen.
    /// </summary>
    public class NumberGardenSkin : MonoBehaviour, IRoundSkin
    {
        [Header("Scene")]
        [SerializeField] private CharacterRig felfel;
        [SerializeField] private CharacterRig nawwara;
        [SerializeField] private Transform countArea;
        [SerializeField] private ChoiceTarget leftGate;
        [SerializeField] private ChoiceTarget rightGate;
        [SerializeField] private SpriteRenderer leftPlaque;
        [SerializeField] private SpriteRenderer rightPlaque;
        [SerializeField] private ArabicText leftPlaqueText;
        [SerializeField] private ArabicText rightPlaqueText;

        [Header("Prefabs")]
        [SerializeField] private SpriteRenderer countablePrefab;
        [SerializeField] private SpriteRenderer ladybugPrefab;
        [SerializeField] private SpriteRenderer dragonflyPrefab;

        [Header("Sprites (assigned by the composer from the approved library)")]
        [SerializeField] private Sprite gateClosedSprite;
        [SerializeField] private Sprite gateOpenSprite;
        [SerializeField] private List<FamilySprite> familySprites = new List<FamilySprite>();

        [System.Serializable]
        public class FamilySprite { public ObjectFamily family; public Sprite sprite; }

        private Pool<SpriteRenderer> _countables;
        private Pool<SpriteRenderer> _ladybugs;

        private readonly List<SpriteRenderer> _placed = new List<SpriteRenderer>();
        private List<NumberRound> _session;
        private NumberRound _round;
        private ChoiceSide _correctSide;
        private TwoChoiceRound _engine;

        public ChoiceSide CorrectSide { get { return _correctSide; } }
        public string CurrentConceptId { get { return _round != null ? _round.ConceptId : ""; } }

        public void Init(List<NumberRound> session, TwoChoiceRound engine)
        {
            _session = session;
            _engine = engine;
            _countables = new Pool<SpriteRenderer>(countablePrefab, countArea, 10);
            _ladybugs = new Pool<SpriteRenderer>(ladybugPrefab, countArea, 10);
        }

        private Sprite SpriteFor(ObjectFamily f)
        {
            for (int i = 0; i < familySprites.Count; i++)
                if (familySprites[i] != null && familySprites[i].family == f) return familySprites[i].sprite;
            return null;
        }

        // ------------------------------------------------------------------ entrance
        public IEnumerator PlayEntrance(int roundIndex, int roundCount)
        {
            _round = _session[Mathf.Clamp(roundIndex, 0, _session.Count - 1)];

            // Anti-pattern rule: never three correct answers on the same side.
            _correctSide = RoundSelector.PickCorrectSide(_engine.ForbiddenCorrectSide());

            ResetScene();
            LayoutCountables(_round.targetValue, _round.objectFamily);
            AssignPlaques();

            // The scene settles in rather than snapping: 1-2 s per the round-flow contract.
            for (int i = 0; i < _placed.Count; i++)
            {
                SpriteRenderer sr = _placed[i];
                Vector3 target = sr.transform.localPosition;
                sr.transform.localPosition = target + new Vector3(0f, 0.9f, 0f);
                Tween.Move(sr.transform, target, 0.55f, EaseType.OutBack, i * 0.055f);
            }
            yield return new WaitForSeconds(0.6f + _placed.Count * 0.055f);
        }

        private void ResetScene()
        {
            _countables.ReleaseAll();
            _ladybugs.ReleaseAll();
            _placed.Clear();
            if (leftGate != null) leftGate.SetSprite(gateClosedSprite);
            if (rightGate != null) rightGate.SetSprite(gateClosedSprite);
            if (leftGate != null) leftGate.SetHighlight(false);
            if (rightGate != null) rightGate.SetHighlight(false);
        }

        /// <summary>
        /// Lay the countables out so they are individually countable: a loose grid with jitter,
        /// never overlapping, capped at the family's legible density.
        /// </summary>
        private void LayoutCountables(int count, ObjectFamily family)
        {
            Sprite s = SpriteFor(family);
            int cols = count <= 3 ? count : Mathf.CeilToInt(Mathf.Sqrt(count));
            if (cols < 1) cols = 1;
            float spacing = 1.15f;

            for (int i = 0; i < count; i++)
            {
                SpriteRenderer sr = _countables.Get();
                sr.sprite = s;
                int row = i / cols;
                int col = i % cols;
                int inRow = Mathf.Min(cols, count - row * cols);

                float x = (col - (inRow - 1) * 0.5f) * spacing;
                float y = -row * spacing * 0.85f;
                // Small deterministic-feeling jitter so the group looks planted, not printed.
                x += Mathf.Sin(i * 12.9898f) * 0.07f;
                y += Mathf.Cos(i * 78.233f) * 0.05f;

                sr.transform.localPosition = new Vector3(x, y, 0f);
                sr.sortingOrder = 10 + row;
                _placed.Add(sr);
            }
        }

        /// <summary>
        /// Put the target numeral on the correct gate's plaque and the distractor on the other.
        /// Numerals are Arabic-Indic, per the product contract.
        /// </summary>
        private void AssignPlaques()
        {
            int correct = _round.targetValue;
            int wrong = _round.distractorValue;
            if (wrong == correct) wrong = correct >= 10 ? correct - 1 : correct + 1;

            bool leftIsCorrect = _correctSide == ChoiceSide.Left;
            if (leftPlaqueText != null) leftPlaqueText.SetLiteral(Loc.Number(leftIsCorrect ? correct : wrong));
            if (rightPlaqueText != null) rightPlaqueText.SetLiteral(Loc.Number(leftIsCorrect ? wrong : correct));

            if (leftGate != null) leftGate.Side = ChoiceSide.Left;
            if (rightGate != null) rightGate.Side = ChoiceSide.Right;
        }

        // -------------------------------------------------------------------- prompt
        public IEnumerator PlayPrompt()
        {
            float hold = 1.4f;
            if (AudioService.Instance != null)
                hold = AudioService.Instance.PlayVoice(_round.instructionSlotId);

            // Felfel acts the objective out: gesture at the objects, then at the gates. A child
            // who cannot read, and hears nothing, still knows what to do.
            if (felfel != null) yield return felfel.PlayPose("count", 0.5f);
            if (nawwara != null) yield return NawwaraGlowPulse(0.4f);

            yield return new WaitForSeconds(Mathf.Max(0.4f, hold - 0.9f));
        }

        private IEnumerator NawwaraGlowPulse(float seconds)
        {
            nawwara.SetPose("glow");
            yield return new WaitForSeconds(seconds);
            nawwara.SetPose("float");
        }

        public void SetChoicesInteractive(bool interactive)
        {
            if (leftGate != null) leftGate.SetInteractive(interactive);
            if (rightGate != null) rightGate.SetInteractive(interactive);
        }

        // ------------------------------------------------------------------- correct
        public IEnumerator PlayCorrect(ChoiceSide chosen)
        {
            ChoiceTarget gate = chosen == ChoiceSide.Left ? leftGate : rightGate;
            if (gate != null)
            {
                gate.PlayPress();
                gate.SetSprite(gateOpenSprite);
            }
            if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.GateOpen);
            Haptics.LightTap();

            if (felfel != null) StartCoroutine(felfel.Celebrate());

            // The count is reinforced one object at a time - the ladybug parade.
            yield return LadybugParade();

            // A beat later, a dragonfly lands on the chosen gate. Small, unhurried, alive.
            if (dragonflyPrefab != null && gate != null) StartCoroutine(DragonflyLand(gate.transform));

            if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.Celebrate);
            yield return new WaitForSeconds(0.8f);
        }

        /// <summary>
        /// One ladybug marches onto each counted object in turn while Nawwara glows per count.
        /// This is the quantity reinforcement: the child sees one-to-one correspondence happen,
        /// rather than a numeral being asserted at them.
        /// </summary>
        private IEnumerator LadybugParade()
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                SpriteRenderer bug = _ladybugs.Get();
                Vector3 to = _placed[i].transform.localPosition + new Vector3(0f, 0.34f, 0f);
                bug.transform.localPosition = to + new Vector3(-1.4f, 0.5f, 0f);
                bug.sortingOrder = 40 + i;

                Tween.Move(bug.transform, to, 0.3f, EaseType.OutCubic);
                Tween.Punch(_placed[i].transform, 0.16f, 0.28f);

                if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.CountTick);
                if (nawwara != null)
                {
                    nawwara.SetPose("glow");
                    Tween.Punch(nawwara.transform, 0.10f, 0.22f);
                }
                yield return new WaitForSeconds(0.32f);
            }
            if (nawwara != null) nawwara.SetPose("float");
        }

        private IEnumerator DragonflyLand(Transform gate)
        {
            SpriteRenderer d = Instantiate(dragonflyPrefab, gate);
            d.transform.localPosition = new Vector3(-2.2f, 2.0f, 0f);
            d.sortingOrder = 60;
            yield return new WaitForSeconds(0.35f);
            Tween.Move(d.transform, new Vector3(0.25f, 0.85f, 0f), 0.9f, EaseType.OutCubic);
            yield return new WaitForSeconds(1.6f);
            Tween.Fade(d, 0f, 0.5f, EaseType.OutQuad, 0f, () => { if (d != null) Destroy(d.gameObject); });
        }

        // -------------------------------------------------------------------- repair
        /// <summary>
        /// Nothing here punishes. Felfel and Nawwara count together out loud, each object is
        /// highlighted in turn, then the sides reshuffle and the same concept is offered again.
        /// No red, no buzzer, no "wrong", no score change.
        /// </summary>
        public IEnumerator PlayRepair(ChoiceSide chosen)
        {
            if (felfel != null) yield return felfel.GentleOops(0.7f);

            float hold = 1.6f;
            if (AudioService.Instance != null) hold = AudioService.Instance.PlayVoice("ng.repair.count_together");

            // Count together: highlight each object with a tick, one at a time.
            for (int i = 0; i < _placed.Count; i++)
            {
                Tween.Punch(_placed[i].transform, 0.22f, 0.3f);
                if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.CountTick);
                if (nawwara != null) Tween.Punch(nawwara.transform, 0.12f, 0.24f);
                yield return new WaitForSeconds(0.34f);
            }

            // Walk attention across both gates so the child re-reads the two options.
            if (leftGate != null) { leftGate.SetHighlight(true); yield return new WaitForSeconds(0.45f); leftGate.SetHighlight(false); }
            if (rightGate != null) { rightGate.SetHighlight(true); yield return new WaitForSeconds(0.45f); rightGate.SetHighlight(false); }

            // Reshuffle the sides, so the retry is a fresh look rather than a memory test.
            _correctSide = _correctSide == ChoiceSide.Left ? ChoiceSide.Right : ChoiceSide.Left;
            AssignPlaques();

            yield return new WaitForSeconds(Mathf.Max(0.2f, hold - _placed.Count * 0.34f));
        }

        // ---------------------------------------------------------------- transition
        public IEnumerator PlayTransition()
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                SpriteRenderer sr = _placed[i];
                Tween.Move(sr.transform, sr.transform.localPosition + new Vector3(0f, 0.7f, 0f), 0.35f,
                           EaseType.InCubic, i * 0.02f);
                Tween.Fade(sr, 0f, 0.35f, EaseType.InCubic, i * 0.02f);
            }
            yield return new WaitForSeconds(0.55f);

            for (int i = 0; i < _placed.Count; i++)
            {
                Color c = _placed[i].color; c.a = 1f; _placed[i].color = c;
            }
            _countables.ReleaseAll();
            _ladybugs.ReleaseAll();
            _placed.Clear();
        }
    }
}
