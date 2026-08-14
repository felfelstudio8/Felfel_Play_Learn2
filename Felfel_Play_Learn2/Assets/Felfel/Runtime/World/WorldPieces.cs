using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Felfel.Core;
using Felfel.Data;

namespace Felfel.World
{
    /// <summary>
    /// A district on the map. It is a place, not a button: it drifts, reacts to touch, and when
    /// it is not yet open it stirs rather than refusing.
    /// </summary>
    public class DistrictMarker : MonoBehaviour
    {
        [SerializeField] private AdventureId id = AdventureId.NumberGarden;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private BoxCollider2D hit;
        [SerializeField] private bool playable = true;

        [Header("Idle life")]
        [SerializeField] private float bobAmplitude = 0.06f;
        [SerializeField] private float bobPeriod = 3.4f;

        public event Action<DistrictMarker> Tapped;
        public AdventureId Id { get { return id; } }
        public bool Playable { get { return playable; } }

        private Vector3 _base;
        private float _phase;

        private void Awake()
        {
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
            if (hit == null) hit = GetComponent<BoxCollider2D>();
            _base = transform.localPosition;
            _phase = UnityEngine.Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            _phase += Time.deltaTime / Mathf.Max(0.1f, bobPeriod) * Mathf.PI * 2f;
            transform.localPosition = _base + new Vector3(0f, Mathf.Sin(_phase) * bobAmplitude, 0f);
        }

        /// <summary>Called by the map's tap handling once a touch resolves onto this marker.</summary>
        public void Tap()
        {
            Tween.Punch(transform, 0.10f, 0.26f);
            if (Tapped != null) Tapped(this);
        }

        /// <summary>The "still sleeping" flourish for a district that is alive but not open.</summary>
        public void PlayStirring()
        {
            if (visual == null) return;
            Color from = visual.color;
            Tween.Play(1.2f, t =>
            {
                if (visual == null) return;
                Color c = from;
                float glow = Mathf.Sin(t * Mathf.PI);
                c.r = Mathf.Lerp(from.r, 1f, glow * 0.35f);
                c.g = Mathf.Lerp(from.g, 1f, glow * 0.35f);
                c.b = Mathf.Lerp(from.b, 1f, glow * 0.35f);
                visual.color = c;
            }, EaseType.InOutSine, 0f, () => { if (visual != null) visual.color = from; });
        }
    }

    /// <summary>
    /// One depth layer. Restrained parallax: the far hills barely move, the foreground leaves
    /// move most. Three layers minimum per the visual contract.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [Tooltip("0 = pinned to camera (sky), 1 = moves fully with the world (foreground).")]
        [Range(0f, 1f)] public float depthFactor = 0.5f;

        [Tooltip("Slow constant drift, for clouds and mist.")]
        public Vector2 driftPerSecond = Vector2.zero;

        private Vector3 _origin;
        private Transform _camera;
        private Vector3 _cameraOrigin;
        private Vector2 _drift;

        private void Start()
        {
            _origin = transform.localPosition;
            if (Camera.main != null)
            {
                _camera = Camera.main.transform;
                _cameraOrigin = _camera.position;
            }
        }

        private void LateUpdate()
        {
            _drift += driftPerSecond * Time.deltaTime;
            Vector3 offset = new Vector3(_drift.x, _drift.y, 0f);

            if (_camera != null)
            {
                Vector3 delta = _camera.position - _cameraOrigin;
                offset += new Vector3(delta.x * (1f - depthFactor), delta.y * (1f - depthFactor), 0f);
            }
            transform.localPosition = _origin + offset;
        }
    }

    /// <summary>
    /// The Wonder Seed at the centre of the garden. Six authored stages; a completed session
    /// always advances it, so growth is a reason to return that cannot be failed.
    /// </summary>
    public class WonderSeed : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private List<Sprite> stageSprites = new List<Sprite>();
        [SerializeField] private ParticleBurst growBurst;

        public int CurrentStage { get; private set; }

        private void Awake()
        {
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        }

        public void ShowStage(int stage, bool animate)
        {
            CurrentStage = Mathf.Clamp(stage, 0, Mathf.Max(0, stageSprites.Count - 1));
            if (visual == null || stageSprites.Count == 0) return;

            visual.sprite = stageSprites[CurrentStage];
            if (!animate) return;

            Vector3 s = transform.localScale;
            transform.localScale = s * 0.86f;
            Tween.Scale(transform, s, 0.7f, EaseType.OutBack);
            if (growBurst != null) growBurst.Play();
        }

        /// <summary>Play the growth beat: the plant swells, settles, and petals scatter.</summary>
        public IEnumerator GrowTo(int stage)
        {
            if (Audio.AudioService.Instance != null)
                Audio.AudioService.Instance.PlaySfx(Audio.Sfx.GardenGrow);

            Vector3 s = transform.localScale;
            Tween.Scale(transform, s * 1.12f, 0.28f, EaseType.OutQuad);
            yield return new WaitForSeconds(0.3f);

            ShowStage(stage, true);
            yield return new WaitForSeconds(0.8f);
            transform.localScale = s;
        }
    }

    /// <summary>
    /// A tiny pooled particle puff built from the approved VFX sprites. Used instead of a
    /// Unity ParticleSystem so every visible pixel comes from the approved art library.
    /// </summary>
    public class ParticleBurst : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer particlePrefab;
        [SerializeField] private int count = 8;
        [SerializeField] private float radius = 1.4f;
        [SerializeField] private float lifetime = 1.1f;

        private Pool<SpriteRenderer> _pool;

        private void Awake()
        {
            if (particlePrefab != null) _pool = new Pool<SpriteRenderer>(particlePrefab, transform, count);
        }

        public void Play()
        {
            if (_pool == null) return;
            for (int i = 0; i < count; i++)
            {
                SpriteRenderer p = _pool.Get();
                p.transform.localPosition = Vector3.zero;
                p.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.6f, 1.1f);

                float angle = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.3f, 0.3f);
                float dist = radius * UnityEngine.Random.Range(0.6f, 1f);
                Vector3 to = new Vector3(Mathf.Cos(angle) * dist, Mathf.Sin(angle) * dist + 0.4f, 0f);

                SpriteRenderer captured = p;
                Tween.Move(p.transform, to, lifetime, EaseType.OutCubic);
                Tween.Fade(p, 0f, lifetime, EaseType.InCubic, 0f, () =>
                {
                    if (captured == null) return;
                    Color c = captured.color; c.a = 1f; captured.color = c;
                    _pool.Release(captured);
                });
            }
        }
    }
}
