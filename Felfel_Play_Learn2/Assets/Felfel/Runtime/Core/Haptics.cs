using UnityEngine;

namespace Felfel.Core
{
    /// <summary>
    /// A single light tap, and only on a correct answer.
    ///
    /// There is deliberately no haptic for a wrong answer, no buzz, no long vibration and no
    /// pattern. A wrong answer must never produce a physical sensation the child reads as being
    /// told off, so this class simply offers no way to express one.
    /// </summary>
    public static class Haptics
    {
        private static float _lastTap;
        private const float MinimumGap = 0.25f;

        public static bool Enabled = true;

        public static void LightTap()
        {
            if (!Enabled) return;
            if (Time.unscaledTime - _lastTap < MinimumGap) return;
            _lastTap = Time.unscaledTime;

#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
