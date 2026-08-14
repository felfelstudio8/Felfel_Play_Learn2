using System;
using System.Collections.Generic;
using UnityEngine;

namespace Felfel.Core
{
    /// <summary>
    /// The in-house motion helper. No asset-store tween library is used.
    ///
    /// Tweens live in a pre-sized pool and are driven by one Update on a single runner, so a
    /// round produces no per-frame garbage once warmed up. Handles are versioned, so holding a
    /// stale handle after a tween completes can never steer a recycled one.
    /// </summary>
    public static class Ease
    {
        public static float Linear(float t) => t;

        /// <summary>Soft settle used for almost everything that arrives on screen.</summary>
        public static float OutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float p = t - 1f;
            return 1f + c3 * p * p * p + c1 * p * p;
        }

        /// <summary>Calm breathing/floating motion; never abrupt at either end.</summary>
        public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;

        public static float OutCubic(float t) { float p = 1f - t; return 1f - p * p * p; }
        public static float InCubic(float t) => t * t * t;
        public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);

        /// <summary>Anticipation: dips slightly before moving, for a "gathering" beat.</summary>
        public static float InBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return c3 * t * t * t - c1 * t * t;
        }

        /// <summary>Playful landing with a small bounce, used for correct-answer settles.</summary>
        public static float OutElastic(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            const float c4 = 2f * Mathf.PI / 3f;
            return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
        }

        public static float Evaluate(EaseType type, float t)
        {
            switch (type)
            {
                case EaseType.OutBack: return OutBack(t);
                case EaseType.InOutSine: return InOutSine(t);
                case EaseType.OutCubic: return OutCubic(t);
                case EaseType.InCubic: return InCubic(t);
                case EaseType.OutQuad: return OutQuad(t);
                case EaseType.InBack: return InBack(t);
                case EaseType.OutElastic: return OutElastic(t);
                default: return t;
            }
        }
    }

    public enum EaseType { Linear, OutBack, InOutSine, OutCubic, InCubic, OutQuad, InBack, OutElastic }

    public struct TweenHandle
    {
        internal int Index;
        internal int Version;
        public bool IsActive => Tween.IsActive(this);
        public void Cancel() { Tween.Cancel(this); }
        public void Complete() { Tween.Complete(this); }
    }

    public static class Tween
    {
        private class Entry
        {
            public bool Active;
            public int Version;
            public float Elapsed, Duration, Delay;
            public EaseType Ease;
            public bool UseUnscaledTime;
            public Action<float> Apply;      // receives eased 0..1
            public Action OnComplete;
        }

        private const int InitialCapacity = 64;
        private static readonly List<Entry> Entries = new List<Entry>(InitialCapacity);
        private static readonly Stack<int> Free = new Stack<int>(InitialCapacity);
        private static bool _warmed;

        /// <summary>Pre-allocate so a round never allocates mid-play.</summary>
        public static void Warmup(int capacity = InitialCapacity)
        {
            if (_warmed) return;
            for (int i = Entries.Count; i < capacity; i++)
            {
                Entries.Add(new Entry());
                Free.Push(i);
            }
            _warmed = true;
        }

        public static TweenHandle Play(float duration, Action<float> apply, EaseType ease = EaseType.OutCubic,
                                       float delay = 0f, Action onComplete = null, bool unscaledTime = false)
        {
            if (apply == null) return default(TweenHandle);
            Warmup();

            int idx;
            if (Free.Count > 0)
            {
                idx = Free.Pop();
            }
            else
            {
                Entries.Add(new Entry());
                idx = Entries.Count - 1;
            }

            Entry e = Entries[idx];
            e.Active = true;
            e.Version++;
            e.Elapsed = 0f;
            e.Duration = Mathf.Max(0.0001f, duration);
            e.Delay = Mathf.Max(0f, delay);
            e.Ease = ease;
            e.UseUnscaledTime = unscaledTime;
            e.Apply = apply;
            e.OnComplete = onComplete;

            TweenRunner.Ensure();
            TweenHandle h;
            h.Index = idx;
            h.Version = e.Version;
            return h;
        }

        internal static bool IsActive(TweenHandle h)
        {
            if (h.Index < 0 || h.Index >= Entries.Count) return false;
            Entry e = Entries[h.Index];
            return e.Active && e.Version == h.Version;
        }

        public static void Cancel(TweenHandle h)
        {
            if (!IsActive(h)) return;
            Release(h.Index, false);
        }

        public static void Complete(TweenHandle h)
        {
            if (!IsActive(h)) return;
            Entry e = Entries[h.Index];
            e.Apply(Ease.Evaluate(e.Ease, 1f));
            Release(h.Index, true);
        }

        private static void Release(int idx, bool fireComplete)
        {
            Entry e = Entries[idx];
            Action done = e.OnComplete;
            e.Active = false;
            e.Apply = null;
            e.OnComplete = null;
            Free.Push(idx);
            if (fireComplete && done != null) done();
        }

        internal static void Step()
        {
            float dt = Time.deltaTime;
            float udt = Time.unscaledDeltaTime;
            for (int i = 0; i < Entries.Count; i++)
            {
                Entry e = Entries[i];
                if (!e.Active) continue;

                float step = e.UseUnscaledTime ? udt : dt;
                if (e.Delay > 0f)
                {
                    e.Delay -= step;
                    if (e.Delay > 0f) continue;
                    step = -e.Delay;
                    e.Delay = 0f;
                }

                e.Elapsed += step;
                float t = Mathf.Clamp01(e.Elapsed / e.Duration);
                e.Apply(Ease.Evaluate(e.Ease, t));

                if (t >= 1f) Release(i, true);
            }
        }

        /// <summary>Cancels everything. Used on scene change so no tween touches a dead object.</summary>
        public static void CancelAll()
        {
            for (int i = 0; i < Entries.Count; i++)
            {
                if (Entries[i].Active) Release(i, false);
            }
        }

        // ------------------------------------------------------------ conveniences
        public static TweenHandle Move(Transform tr, Vector3 to, float duration,
                                       EaseType ease = EaseType.OutCubic, float delay = 0f, Action onComplete = null)
        {
            if (tr == null) return default(TweenHandle);
            Vector3 from = tr.localPosition;
            return Play(duration, t => { if (tr != null) tr.localPosition = Vector3.LerpUnclamped(from, to, t); },
                        ease, delay, onComplete);
        }

        public static TweenHandle Scale(Transform tr, Vector3 to, float duration,
                                        EaseType ease = EaseType.OutBack, float delay = 0f, Action onComplete = null)
        {
            if (tr == null) return default(TweenHandle);
            Vector3 from = tr.localScale;
            return Play(duration, t => { if (tr != null) tr.localScale = Vector3.LerpUnclamped(from, to, t); },
                        ease, delay, onComplete);
        }

        public static TweenHandle Fade(SpriteRenderer sr, float toAlpha, float duration,
                                       EaseType ease = EaseType.OutQuad, float delay = 0f, Action onComplete = null)
        {
            if (sr == null) return default(TweenHandle);
            Color from = sr.color;
            return Play(duration, t =>
            {
                if (sr == null) return;
                Color c = from;
                c.a = Mathf.LerpUnclamped(from.a, toAlpha, t);
                sr.color = c;
            }, ease, delay, onComplete);
        }

        public static TweenHandle FadeGroup(CanvasGroup cg, float toAlpha, float duration,
                                            EaseType ease = EaseType.OutQuad, float delay = 0f, Action onComplete = null)
        {
            if (cg == null) return default(TweenHandle);
            float from = cg.alpha;
            return Play(duration, t => { if (cg != null) cg.alpha = Mathf.LerpUnclamped(from, toAlpha, t); },
                        ease, delay, onComplete);
        }

        /// <summary>The standard tactile press: squash in, overshoot back.</summary>
        public static void Punch(Transform tr, float strength = 0.12f, float duration = 0.28f)
        {
            if (tr == null) return;
            Vector3 baseScale = tr.localScale;
            Play(duration, t =>
            {
                if (tr == null) return;
                float bump = Mathf.Sin(t * Mathf.PI) * strength;
                tr.localScale = baseScale * (1f + bump);
            }, EaseType.Linear, 0f, () => { if (tr != null) tr.localScale = baseScale; });
        }
    }

    /// <summary>Single driver for every tween. Created on demand, survives scene loads.</summary>
    [DisallowMultipleComponent]
    public class TweenRunner : MonoBehaviour
    {
        private static TweenRunner _instance;

        internal static void Ensure()
        {
            if (_instance != null) return;
            GameObject go = new GameObject("~FelfelTweenRunner");
            _instance = go.AddComponent<TweenRunner>();
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        private void Update()
        {
            Tween.Step();
        }
    }
}
