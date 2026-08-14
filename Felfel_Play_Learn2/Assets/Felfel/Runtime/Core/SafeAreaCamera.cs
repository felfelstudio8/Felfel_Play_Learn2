using UnityEngine;

namespace Felfel.Core
{
    /// <summary>
    /// Keeps the authored 16:9 landscape composition fully visible on any device.
    ///
    /// Scenes are composed against a fixed orthographic size. On a taller or narrower screen a
    /// fixed size would crop the sides, which on this product means cropping an answer choice -
    /// so instead the ortho size grows until the authored width fits. The result is extra
    /// scenery above and below on unusual aspect ratios, never a missing choice.
    ///
    /// It also insets for the notch/cutout safe area, so nothing important sits under a camera
    /// hole on a modern phone.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public class SafeAreaCamera : MonoBehaviour
    {
        [Tooltip("The aspect the scenes were composed against.")]
        [SerializeField] private float designAspect = 16f / 9f;

        [Tooltip("Orthographic half-height used while authoring.")]
        [SerializeField] private float designOrthoSize = 5.4f;

        private Camera _camera;
        private int _lastWidth, _lastHeight;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            Apply();
        }

        private void Update()
        {
            if (Screen.width == _lastWidth && Screen.height == _lastHeight) return;
            Apply();
        }

        private void Apply()
        {
            if (_camera == null) return;
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;

            float aspect = Screen.height == 0 ? designAspect : Screen.width / (float)Screen.height;

            // Narrower than designed: widen the view so the authored width still fits.
            _camera.orthographicSize = aspect < designAspect
                ? designOrthoSize * (designAspect / aspect)
                : designOrthoSize;
        }

        /// <summary>Safe-area inset in world units, for UI that must clear a notch.</summary>
        public Vector2 SafeInsetWorld()
        {
            if (_camera == null || Screen.width == 0 || Screen.height == 0) return Vector2.zero;
            Rect safe = Screen.safeArea;
            float unitsPerPixelY = (_camera.orthographicSize * 2f) / Screen.height;
            float unitsPerPixelX = unitsPerPixelY;
            return new Vector2(safe.x * unitsPerPixelX,
                               (Screen.height - (safe.y + safe.height)) * unitsPerPixelY);
        }
    }
}
