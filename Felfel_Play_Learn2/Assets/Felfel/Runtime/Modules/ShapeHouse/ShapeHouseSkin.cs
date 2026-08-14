using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Felfel.Core;
using Felfel.Input;
using Felfel.Audio;
using Felfel.Data;
using Felfel.Modules.Shared;

namespace Felfel.Modules.ShapeHouse
{
    /// <summary>
    /// The Shape House skin: a friendly crooked house that cannot finish its festival until its
    /// windows, roof ornaments and doors receive the correct shapes.
    ///
    /// Every answer visibly repairs the house. All five shapes share one amber material by
    /// design, so a shape can never be identified by colour - only by its form. That is the
    /// accessibility requirement and the learning goal at the same time.
    /// </summary>
    public class ShapeHouseSkin : MonoBehaviour, IRoundSkin
    {
        [Header("Scene")]
        [SerializeField] private CharacterRig felfel;
        [SerializeField] private CharacterRig nawwara;
        [SerializeField] private CharacterRig mishmish;
        [SerializeField] private SpriteRenderer house;
        [SerializeField] private ChoiceTarget leftSlot;
        [SerializeField] private ChoiceTarget rightSlot;

        [Header("Sockets on the house, filled as the festival is repaired")]
        [SerializeField] private List<Socket> sockets = new List<Socket>();

        [System.Serializable]
        public class Socket
        {
            public string socketId;
            public Transform anchor;
            public SpriteRenderer filled;
        }

        [Header("Extras")]
        [SerializeField] private SpriteRenderer windmill;
        [SerializeField] private SpriteRenderer lantern;
        [SerializeField] private Transform mishmishWindow;

        [Header("Shape sprites (assigned by the composer from the approved library)")]
        [SerializeField] private List<ShapeSprite> shapeSprites = new List<ShapeSprite>();

        [System.Serializable]
        public class ShapeSprite { public ShapeKind kind; public Sprite sprite; }

        private List<ShapeRound> _session;
        private ShapeRound _round;
        private ChoiceSide _correctSide;
        private TwoChoiceRound _engine;
        private int _repaired;
        private bool _mishmishShown;

        public ChoiceSide CorrectSide { get { return _correctSide; } }
        public string CurrentConceptId { get { return _round != null ? _round.ConceptId : ""; } }

        public void Init(List<ShapeRound> session, TwoChoiceRound engine)
        {
            _session = session;
            _engine = engine;
        }

        private Sprite SpriteFor(ShapeKind k)
        {
            for (int i = 0; i < shapeSprites.Count; i++)
                if (shapeSprites[i] != null && shapeSprites[i].kind == k) return shapeSprites[i].sprite;
            return null;
        }

        private Socket SocketFor(string id)
        {
            for (int i = 0; i < sockets.Count; i++)
                if (sockets[i] != null && sockets[i].socketId == id) return sockets[i];
            return sockets.Count > 0 ? sockets[Mathf.Min(_repaired, sockets.Count - 1)] : null;
        }

        // ------------------------------------------------------------------ entrance
        public IEnumerator PlayEntrance(int roundIndex, int roundCount)
        {
            _round = _session[Mathf.Clamp(roundIndex, 0, _session.Count - 1)];
            _correctSide = RoundSelector.PickCorrectSide(_engine.ForbiddenCorrectSide());

            ApplyChoices();

            // The two candidate shapes drift in and settle.
            ChoiceTarget[] both = { leftSlot, rightSlot };
            for (int i = 0; i < both.Length; i++)
            {
                if (both[i] == null) continue;
                Vector3 to = both[i].transform.localPosition;
                both[i].transform.localPosition = to + new Vector3(0f, 1.1f, 0f);
                Tween.Move(both[i].transform, to, 0.5f, EaseType.OutBack, i * 0.1f);
            }

            // The empty socket this round will repair pulses gently, so the child sees where
            // the answer is going before they are asked to choose.
            Socket target = SocketFor(_round.placementSocketId);
            if (target != null && target.anchor != null) Tween.Punch(target.anchor, 0.14f, 0.5f);

            yield return new WaitForSeconds(0.75f);
        }

        private void ApplyChoices()
        {
            Sprite correct = SpriteFor(_round.targetShape);
            Sprite wrong = SpriteFor(_round.distractorShape);
            bool leftIsCorrect = _correctSide == ChoiceSide.Left;

            if (leftSlot != null)
            {
                leftSlot.SetSprite(leftIsCorrect ? correct : wrong);
                leftSlot.Side = ChoiceSide.Left;
                ApplyVariant(leftSlot, leftIsCorrect);
            }
            if (rightSlot != null)
            {
                rightSlot.SetSprite(leftIsCorrect ? wrong : correct);
                rightSlot.Side = ChoiceSide.Right;
                ApplyVariant(rightSlot, !leftIsCorrect);
            }
        }

        /// <summary>
        /// Adventurers band adds a safe rotation and an outline presentation. The rotation is
        /// capped in the data (+/-45 deg) so it can never turn one shape into another - that
        /// would be an optical trick, which the contract forbids.
        /// </summary>
        private void ApplyVariant(ChoiceTarget t, bool isCorrect)
        {
            float rot = _round.promptType == ShapePromptType.Direct ? 0f : _round.rotationDegrees;
            t.transform.localEulerAngles = new Vector3(0f, 0f, isCorrect ? rot : -rot * 0.5f);

            if (t.Visual != null)
            {
                Color c = t.Visual.color;
                c.a = _round.useOutline ? 0.92f : 1f;
                t.Visual.color = c;
            }
        }

        // -------------------------------------------------------------------- prompt
        public IEnumerator PlayPrompt()
        {
            float hold = 1.4f;
            if (AudioService.Instance != null)
                hold = AudioService.Instance.PlayVoice(_round.instructionSlotId);

            if (felfel != null) yield return felfel.PlayPose("think", 0.45f);
            yield return new WaitForSeconds(Mathf.Max(0.35f, hold - 0.45f));
        }

        public void SetChoicesInteractive(bool interactive)
        {
            if (leftSlot != null) leftSlot.SetInteractive(interactive);
            if (rightSlot != null) rightSlot.SetInteractive(interactive);
        }

        // ------------------------------------------------------------------- correct
        public IEnumerator PlayCorrect(ChoiceSide chosen)
        {
            ChoiceTarget picked = chosen == ChoiceSide.Left ? leftSlot : rightSlot;
            Socket socket = SocketFor(_round.placementSocketId);
            if (picked != null) picked.PlayPress();

            // The shape physically travels to its place on the house and settles with a bounce.
            if (picked != null && socket != null && socket.anchor != null)
            {
                Vector3 worldTarget = socket.anchor.position;
                Transform t = picked.transform;
                Vector3 from = t.position;
                float dur = 0.55f;
                Tween.Play(dur, k =>
                {
                    if (t == null) return;
                    Vector3 p = Vector3.LerpUnclamped(from, worldTarget, k);
                    p.y += Mathf.Sin(k * Mathf.PI) * 0.5f;   // small arc, so it is thrown, not slid
                    t.position = p;
                }, EaseType.OutCubic);
                yield return new WaitForSeconds(dur);

                Tween.Scale(t, t.localScale * 1.12f, 0.10f, EaseType.OutQuad);
                yield return new WaitForSeconds(0.10f);
                Tween.Scale(t, t.localScale, 0.28f, EaseType.OutElastic);
            }

            if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.ShapeSnap);
            Haptics.LightTap();

            if (socket != null && socket.filled != null) socket.filled.gameObject.SetActive(true);
            _repaired++;

            // The house comes back to life a piece at a time.
            if (_repaired == 2 && windmill != null) StartCoroutine(SpinWindmill());
            if (_repaired == 3 && lantern != null) Tween.Fade(lantern, 1f, 0.8f);
            if (_repaired >= 4 && !_mishmishShown) { _mishmishShown = true; StartCoroutine(MishmishAppears()); }

            if (felfel != null) StartCoroutine(felfel.Celebrate(0.9f));
            yield return new WaitForSeconds(0.7f);
        }

        private IEnumerator SpinWindmill()
        {
            float t = 0f;
            while (t < 3.5f && windmill != null)
            {
                t += Time.deltaTime;
                windmill.transform.Rotate(new Vector3(0f, 0f, -160f * Time.deltaTime));
                yield return null;
            }
        }

        /// <summary>Mishmish the cat appears in a newly repaired window and stretches.</summary>
        private IEnumerator MishmishAppears()
        {
            if (mishmish == null) yield break;
            if (mishmishWindow != null) mishmish.transform.position = mishmishWindow.position;

            mishmish.gameObject.SetActive(true);
            mishmish.SetPose("sit");
            Vector3 s = mishmish.transform.localScale;
            mishmish.transform.localScale = s * 0.2f;
            Tween.Scale(mishmish.transform, s, 0.5f, EaseType.OutBack);

            yield return new WaitForSeconds(1.1f);
            mishmish.SetPose("stretch");
            yield return new WaitForSeconds(1.3f);
            mishmish.SetPose("sit");
        }

        // -------------------------------------------------------------------- repair
        /// <summary>
        /// Felfel compares exactly one distinguishing feature - corners, sides, points - never
        /// colour, and never a judgement. Then the sides reshuffle and the child tries again.
        /// </summary>
        public IEnumerator PlayRepair(ChoiceSide chosen)
        {
            if (felfel != null) yield return felfel.GentleOops(0.65f);

            float hold = 1.7f;
            if (AudioService.Instance != null)
                hold = AudioService.Instance.PlayVoice("sh.repair." + _round.targetShape.ToString().ToLowerInvariant());

            // Trace the correct shape's outline so its form is felt, not named.
            ChoiceTarget correct = _correctSide == ChoiceSide.Left ? leftSlot : rightSlot;
            if (correct != null)
            {
                correct.SetHighlight(true);
                for (int i = 0; i < 2; i++)
                {
                    Tween.Scale(correct.transform, correct.transform.localScale * 1.10f, 0.25f, EaseType.OutQuad);
                    yield return new WaitForSeconds(0.25f);
                    Tween.Scale(correct.transform, correct.transform.localScale / 1.10f, 0.25f, EaseType.OutQuad);
                    yield return new WaitForSeconds(0.25f);
                }
                correct.SetHighlight(false);
            }

            _correctSide = _correctSide == ChoiceSide.Left ? ChoiceSide.Right : ChoiceSide.Left;
            ApplyChoices();

            yield return new WaitForSeconds(Mathf.Max(0.2f, hold - 1.65f));
        }

        // ---------------------------------------------------------------- transition
        public IEnumerator PlayTransition()
        {
            yield return new WaitForSeconds(0.3f);
        }
    }
}
