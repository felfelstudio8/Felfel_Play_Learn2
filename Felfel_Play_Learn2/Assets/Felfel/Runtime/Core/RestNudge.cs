using System;
using UnityEngine;

namespace Felfel.Core
{
    /// <summary>
    /// A gentle rest suggestion after about ten continuous minutes of play.
    ///
    /// It is a suggestion, not a gate: nothing is blocked, nothing is taken away, no reward is
    /// lost, and the child can carry on immediately. That is the whole design constraint - a
    /// nudge that punished continued play would be a pressure mechanic, which the product
    /// contract bans.
    ///
    /// The timer counts CONTINUOUS play. Backgrounding the app or sitting on the Home World map
    /// does not accumulate time, so a child who already took a break is not nudged for it.
    /// </summary>
    [DisallowMultipleComponent]
    public class RestNudge : MonoBehaviour
    {
        public static RestNudge Instance { get; private set; }

        [Tooltip("Continuous play before the nudge, in minutes.")]
        [SerializeField] private float nudgeAfterMinutes = 10f;

        [Tooltip("Idle time that counts as a break and resets the timer, in seconds.")]
        [SerializeField] private float breakResetsAfterSeconds = 90f;

        /// <summary>Raised once when the threshold is crossed. The view shows a soft prompt.</summary>
        public event Action NudgeRequested;

        private float _activeSeconds;
        private float _idleSeconds;
        private bool _counting;
        private bool _nudgedThisStretch;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            UnityEngine.Object.DontDestroyOnLoad(gameObject);
        }

        /// <summary>Called when an adventure session starts; the map does not count as play.</summary>
        public void BeginPlay()
        {
            _counting = true;
            _idleSeconds = 0f;
        }

        public void EndPlay()
        {
            _counting = false;
        }

        private void Update()
        {
            if (!_counting)
            {
                _idleSeconds += Time.unscaledDeltaTime;
                if (_idleSeconds >= breakResetsAfterSeconds) Reset();
                return;
            }

            _activeSeconds += Time.unscaledDeltaTime;
            if (_nudgedThisStretch) return;

            if (_activeSeconds >= nudgeAfterMinutes * 60f)
            {
                _nudgedThisStretch = true;
                SaveSystem.Data.lastSessionMinutes = Mathf.RoundToInt(_activeSeconds / 60f);
                SaveSystem.MarkDirty();
                if (NudgeRequested != null) NudgeRequested();
            }
        }

        /// <summary>The child took a real break. Start counting again from zero.</summary>
        public void Reset()
        {
            _activeSeconds = 0f;
            _idleSeconds = 0f;
            _nudgedThisStretch = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) EndPlay();
        }
    }
}
