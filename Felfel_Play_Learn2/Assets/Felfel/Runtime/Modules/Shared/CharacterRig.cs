using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Felfel.Core;

namespace Felfel.Modules.Shared
{
    /// <summary>
    /// Felfel and Nawwara are pose-swap rigs: the approved library supplies one clean cutout per
    /// pose, and motion comes from swapping the sprite plus transform animation (squash,
    /// anticipation, overshoot) driven by the in-house tween helper.
    ///
    /// This is a deliberate choice over a cut-out bone rig. The approved art is whole-figure
    /// renders, not separated body parts, so slicing them into limbs would mean redrawing -
    /// which the art direction forbids. Pose-swap keeps every frame exactly as approved.
    /// </summary>
    [DisallowMultipleComponent]
    public class CharacterRig : MonoBehaviour
    {
        [System.Serializable]
        public class Pose
        {
            public string id;
            public Sprite sprite;
        }

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private List<Pose> poses = new List<Pose>();
        [SerializeField] private string idlePoseId = "idle";

        [Header("Idle life")]
        [Tooltip("Gentle breathing so the character is never a static cut-out.")]
        [SerializeField] private float breatheAmplitude = 0.018f;
        [SerializeField] private float breathePeriod = 2.6f;

        private Dictionary<string, Sprite> _index;
        private Vector3 _baseScale;
        private float _phase;
        private bool _breathing = true;

        public SpriteRenderer Body { get { return body; } }

        private void Awake()
        {
            if (body == null) body = GetComponentInChildren<SpriteRenderer>();
            _baseScale = transform.localScale;
            _index = new Dictionary<string, Sprite>(poses.Count);
            for (int i = 0; i < poses.Count; i++)
            {
                if (poses[i] == null || string.IsNullOrEmpty(poses[i].id)) continue;
                _index[poses[i].id] = poses[i].sprite;
            }
            _phase = UnityEngine.Random.value * Mathf.PI * 2f;
            SetPose(idlePoseId);
        }

        private void Update()
        {
            if (!_breathing) return;
            _phase += Time.deltaTime / Mathf.Max(0.1f, breathePeriod) * Mathf.PI * 2f;
            float s = 1f + Mathf.Sin(_phase) * breatheAmplitude;
            transform.localScale = new Vector3(_baseScale.x, _baseScale.y * s, _baseScale.z);
        }

        public void SetPose(string id)
        {
            if (body == null || _index == null || string.IsNullOrEmpty(id)) return;
            Sprite s;
            if (_index.TryGetValue(id, out s) && s != null) body.sprite = s;
        }

        public void FaceLeft(bool left)
        {
            if (body != null) body.flipX = left;
        }

        /// <summary>Hold a pose for a beat, then return to idle.</summary>
        public IEnumerator PlayPose(string id, float seconds)
        {
            SetPose(id);
            yield return new WaitForSeconds(seconds);
            SetPose(idlePoseId);
        }

        /// <summary>Point at one side with a small lean, the way a person actually points.</summary>
        public IEnumerator Point(bool left, float seconds = 1.0f)
        {
            SetPose("point");
            FaceLeft(left);
            float lean = left ? -6f : 6f;
            Tween.Play(0.22f, t => transform.localEulerAngles = new Vector3(0, 0, lean * t), EaseType.OutBack);
            yield return new WaitForSeconds(seconds);
            Tween.Play(0.25f, t => transform.localEulerAngles = new Vector3(0, 0, lean * (1f - t)), EaseType.OutQuad);
            SetPose(idlePoseId);
        }

        /// <summary>Anticipate down, then spring up. The celebration beat after a correct answer.</summary>
        public IEnumerator Celebrate(float seconds = 1.1f)
        {
            _breathing = false;
            SetPose("celebrate");

            Vector3 start = transform.localPosition;
            float hop = 0.55f;

            Tween.Play(0.14f, t => transform.localScale = new Vector3(
                _baseScale.x * (1f + 0.10f * t), _baseScale.y * (1f - 0.12f * t), _baseScale.z), EaseType.OutQuad);
            yield return new WaitForSeconds(0.14f);

            Tween.Play(0.42f, t =>
            {
                float arc = Mathf.Sin(t * Mathf.PI);
                transform.localPosition = start + new Vector3(0f, arc * hop, 0f);
                transform.localScale = new Vector3(
                    _baseScale.x * (1f - 0.05f * arc), _baseScale.y * (1f + 0.09f * arc), _baseScale.z);
            }, EaseType.Linear);

            yield return new WaitForSeconds(Mathf.Max(0.42f, seconds - 0.14f));
            transform.localPosition = start;
            transform.localScale = _baseScale;
            SetPose(idlePoseId);
            _breathing = true;
        }

        /// <summary>
        /// The gentle "let's look again" beat. Note there is no sad pose, no slump and no
        /// downward motion - a wrong answer must never read as disappointment.
        /// </summary>
        public IEnumerator GentleOops(float seconds = 0.9f)
        {
            SetPose("oops");
            Tween.Play(0.5f, t => transform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * Mathf.PI * 2f) * 4f));
            yield return new WaitForSeconds(seconds);
            transform.localEulerAngles = Vector3.zero;
            SetPose(idlePoseId);
        }

        /// <summary>Walk to a local x position with a two-frame step cycle.</summary>
        public IEnumerator WalkTo(float localX, float speed = 2.6f)
        {
            Vector3 from = transform.localPosition;
            Vector3 to = new Vector3(localX, from.y, from.z);
            float distance = Mathf.Abs(to.x - from.x);
            if (distance < 0.01f) yield break;

            FaceLeft(to.x < from.x);
            float duration = distance / Mathf.Max(0.1f, speed);

            bool stepA = true;
            float stepTimer = 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.localPosition = Vector3.Lerp(from, to, t);

                stepTimer += Time.deltaTime;
                if (stepTimer >= 0.18f)
                {
                    stepTimer = 0f;
                    stepA = !stepA;
                    SetPose(stepA ? "walk_a" : "walk_b");
                }
                yield return null;
            }
            transform.localPosition = to;
            SetPose(idlePoseId);
        }
    }
}
