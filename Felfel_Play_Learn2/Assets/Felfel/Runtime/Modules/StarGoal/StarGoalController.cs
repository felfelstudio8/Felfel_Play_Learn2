using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Felfel.Core;
using Felfel.Input;
using Felfel.Audio;
using Felfel.Data;
using Felfel.Modules.Shared;

namespace Felfel.Modules.StarGoal
{
    /// <summary>
    /// The energetic break: Felfel and the child protect a goal while restoring stars to the
    /// evening sky.
    ///
    /// This is the module that proves the product is a game rather than a question chain, so its
    /// rules are different from the two-choice adventures on purpose:
    ///
    ///   - A miss is NOT a loss. The ball bounces off friendly, the sky keeps its stars, and the
    ///     next ball comes back SLOWER. A struggling child gets more time, not less.
    ///   - Stars are awarded for participation, not accuracy - the locked decision from the
    ///     product contract. Playing is the achievement.
    ///   - Travel time never drops below the configured floor, whatever the session length.
    ///
    /// There is no score, no accuracy percentage, and no fail state anywhere in this class.
    /// </summary>
    public class StarGoalController : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private StarGoalConfig config;

        [Header("Scene")]
        [SerializeField] private CharacterRig felfel;
        [SerializeField] private ChoiceInputRouter input;
        [SerializeField] private Transform leftSpawn;
        [SerializeField] private Transform rightSpawn;
        [SerializeField] private Transform goalCentre;
        [SerializeField] private ChoiceTarget leftPad;
        [SerializeField] private ChoiceTarget rightPad;
        [SerializeField] private Transform skyRoot;

        [Header("Prefabs")]
        [SerializeField] private SpriteRenderer starBallPrefab;
        [SerializeField] private SpriteRenderer skyStarPrefab;

        private Pool<SpriteRenderer> _balls;
        private Pool<SpriteRenderer> _skyStars;

        public int StarsRestored { get; private set; }
        public int BallsFaced { get; private set; }

        private ChoiceSide _incomingSide = ChoiceSide.None;
        private ChoiceSide _answered = ChoiceSide.None;
        private int _sameSideRun;
        private ChoiceSide _lastSpawnSide = ChoiceSide.None;
        private float _extraSlowdown;

        public System.Action<int> SessionFinished;

        private void Awake()
        {
            _balls = new Pool<SpriteRenderer>(starBallPrefab, transform, 3);
            _skyStars = new Pool<SpriteRenderer>(skyStarPrefab, skyRoot, 24);
        }

        /// <summary>Length override for a Today's Little Adventure segment; 0 uses the config.</summary>
        private float _sessionSecondsOverride;

        public void BeginSession(float sessionSecondsOverride = 0f)
        {
            _sessionSecondsOverride = sessionSecondsOverride;
            StartCoroutine(RunSession());
        }

        private IEnumerator RunSession()
        {
            if (input != null) input.ChoiceMade += OnChoice;

            float total = _sessionSecondsOverride > 0f ? _sessionSecondsOverride : config.sessionSeconds;
            float elapsed = 0f;
            while (elapsed < total)
            {
                float progress = elapsed / total;
                yield return RunBall(progress);
                elapsed += config.gapSeconds;
                yield return new WaitForSeconds(config.gapSeconds);
                elapsed = Mathf.Min(elapsed + 0.01f, total + 1f);
            }

            if (input != null)
            {
                input.Enabled = false;
                input.ChoiceMade -= OnChoice;
            }

            yield return ConstellationFinale();
            if (SessionFinished != null) SessionFinished(StarsRestored);
        }

        private ChoiceSide PickSpawnSide()
        {
            ChoiceSide side;
            if (_sameSideRun >= config.maxSameSideRun && _lastSpawnSide != ChoiceSide.None)
            {
                side = _lastSpawnSide == ChoiceSide.Left ? ChoiceSide.Right : ChoiceSide.Left;
            }
            else
            {
                side = UnityEngine.Random.value < 0.5f ? ChoiceSide.Left : ChoiceSide.Right;
            }

            if (side == _lastSpawnSide) _sameSideRun++;
            else { _sameSideRun = 1; _lastSpawnSide = side; }
            return side;
        }

        private IEnumerator RunBall(float progress)
        {
            BallsFaced++;
            _incomingSide = PickSpawnSide();
            _answered = ChoiceSide.None;

            // The child must reach the side the ball is heading TO, which is the side it comes
            // from mirrored across the goal - so the ball is visibly saveable from that pad.
            ChoiceSide saveSide = _incomingSide;

            float travel = config.TravelAt(progress) + _extraSlowdown;
            _extraSlowdown = Mathf.Max(0f, _extraSlowdown - 0.15f);

            SpriteRenderer ball = _balls.Get();
            Transform from = saveSide == ChoiceSide.Left ? leftSpawn : rightSpawn;
            ball.transform.position = from.position;
            ball.sortingOrder = 50;

            if (input != null) input.Enabled = true;
            if (felfel != null) felfel.FaceLeft(saveSide == ChoiceSide.Left);

            Vector3 start = from.position;
            Vector3 end = goalCentre != null ? goalCentre.position : start;

            float t = 0f;
            while (t < travel)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / travel);
                Vector3 p = Vector3.Lerp(start, end, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 0.7f;         // gentle arc
                ball.transform.position = p;
                ball.transform.Rotate(new Vector3(0f, 0f, 90f * Time.deltaTime));

                if (_answered == saveSide) break;
                yield return null;
            }

            if (input != null) input.Enabled = false;

            if (_answered == saveSide) yield return Save(ball, saveSide);
            else yield return FriendlyBounce(ball);

            _balls.Release(ball);
        }

        private IEnumerator Save(SpriteRenderer ball, ChoiceSide side)
        {
            ChoiceTarget pad = side == ChoiceSide.Left ? leftPad : rightPad;
            if (pad != null) pad.PlayPress();
            if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.StarSave);
            Haptics.LightTap();

            if (felfel != null) StartCoroutine(felfel.Celebrate(0.7f));

            // The saved star flies up and joins the sky.
            Vector3 skyTarget = NextSkySlot();
            Vector3 from = ball.transform.position;
            Tween.Play(0.7f, k =>
            {
                if (ball == null) return;
                Vector3 p = Vector3.LerpUnclamped(from, skyTarget, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 1.2f;
                ball.transform.position = p;
                ball.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.35f, k);
            }, EaseType.OutCubic);
            yield return new WaitForSeconds(0.72f);

            for (int i = 0; i < config.starsPerSave; i++) AddSkyStar(skyTarget);
            StarsRestored += config.starsPerSave;

            if (ball != null) ball.transform.localScale = Vector3.one;
        }

        /// <summary>
        /// A miss. The ball bounces away cheerfully, nothing is lost, and the next ball is
        /// slower. This is the only "failure" path in the module, and it is not one.
        /// </summary>
        private IEnumerator FriendlyBounce(SpriteRenderer ball)
        {
            if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.SoftNudge);

            Vector3 from = ball.transform.position;
            Vector3 to = from + new Vector3(UnityEngine.Random.value < 0.5f ? -2.2f : 2.2f, 1.4f, 0f);
            Tween.Play(0.55f, k =>
            {
                if (ball == null) return;
                Vector3 p = Vector3.LerpUnclamped(from, to, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 0.6f;
                ball.transform.position = p;
            }, EaseType.OutQuad);

            _extraSlowdown = config.missSlowdownSeconds;
            yield return new WaitForSeconds(0.6f);
        }

        private readonly List<Vector3> _skySlots = new List<Vector3>();

        private Vector3 NextSkySlot()
        {
            int i = _skySlots.Count;
            // A calm spread across the upper sky rather than a straight line.
            float x = -6f + (i % 9) * 1.5f + Mathf.Sin(i * 2.3f) * 0.4f;
            float y = 2.4f + (i / 9) * 1.1f + Mathf.Cos(i * 1.7f) * 0.25f;
            Vector3 p = skyRoot != null ? skyRoot.position + new Vector3(x, y, 0f) : new Vector3(x, y, 0f);
            _skySlots.Add(p);
            return p;
        }

        private void AddSkyStar(Vector3 worldPos)
        {
            SpriteRenderer s = _skyStars.Get();
            s.transform.position = worldPos;
            s.sortingOrder = 5;
            s.transform.localScale = Vector3.zero;
            Tween.Scale(s.transform, Vector3.one, 0.45f, EaseType.OutBack);
        }

        /// <summary>
        /// The saved stars drift up and briefly form Felfel's smiling face, then relax back into
        /// the sky. Participation is what fills it, so every child sees a finale.
        /// </summary>
        private IEnumerator ConstellationFinale()
        {
            IReadOnlyList<SpriteRenderer> stars = _skyStars.Live;
            if (stars.Count == 0) yield break;

            Vector3 centre = skyRoot != null ? skyRoot.position + new Vector3(0f, 3.2f, 0f) : Vector3.zero;
            Vector3[] face = BuildFacePoints(stars.Count, centre);

            for (int i = 0; i < stars.Count; i++)
            {
                SpriteRenderer s = stars[i];
                if (s == null) continue;
                Vector3 from = s.transform.position;
                Vector3 to = face[i];
                Tween.Play(1.0f, k => { if (s != null) s.transform.position = Vector3.LerpUnclamped(from, to, k); },
                           EaseType.OutCubic, i * 0.02f);
            }
            if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.Celebrate);
            yield return new WaitForSeconds(2.4f);
        }

        /// <summary>
        /// Points for a simple smiling face: two eyes and an arc of a mouth. Stars are assigned
        /// to whichever feature still needs them, so the shape reads at any star count.
        /// </summary>
        private static Vector3[] BuildFacePoints(int count, Vector3 centre)
        {
            Vector3[] pts = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                if (i == 0) { pts[i] = centre + new Vector3(-1.1f, 0.9f, 0f); continue; }   // left eye
                if (i == 1) { pts[i] = centre + new Vector3(1.1f, 0.9f, 0f); continue; }    // right eye

                // Remaining stars form the smile arc from left to right.
                int mouthIndex = i - 2;
                int mouthCount = Mathf.Max(1, count - 2);
                float u = mouthCount == 1 ? 0.5f : mouthIndex / (float)(mouthCount - 1);
                float angle = Mathf.Lerp(Mathf.PI * 1.15f, Mathf.PI * 1.85f, u);
                pts[i] = centre + new Vector3(Mathf.Cos(angle) * 2.0f, Mathf.Sin(angle) * 1.5f + 0.15f, 0f);
            }
            return pts;
        }

        private void OnChoice(ChoiceSide side)
        {
            _answered = side;
        }

        private void OnDisable()
        {
            if (input != null) input.ChoiceMade -= OnChoice;
        }
    }
}
