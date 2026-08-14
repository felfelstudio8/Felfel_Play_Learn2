using System;
using UnityEngine;

namespace Felfel.Input
{
    public enum ChoiceSide { None = 0, Left = 1, Right = 2 }

    /// <summary>
    /// The one two-choice contract every adventure uses. Touch, mouse/keyboard mock and any
    /// future movement provider all satisfy this, so no adventure ever knows how the child
    /// answered - only that they did.
    /// </summary>
    public interface IChoiceInput
    {
        /// <summary>Fires once per deliberate choice while input is enabled.</summary>
        event Action<ChoiceSide> ChoiceMade;

        /// <summary>
        /// While false the provider must not raise ChoiceMade. Used to close input during
        /// entrance, prompt playback, resolve and transition, so a child cannot answer a
        /// question that has not finished being asked.
        /// </summary>
        bool Enabled { get; set; }

        /// <summary>Human-readable id for the honesty report and the parent diagnostics.</summary>
        string ProviderId { get; }

        /// <summary>
        /// True when the provider can currently deliver choices. Touch is always ready; a
        /// movement provider is only ready once calibrated and tracking.
        /// </summary>
        bool IsReady { get; }
    }

    /// <summary>
    /// The movement seam. INTERFACE AND EVENTS ONLY in this release - there is no
    /// implementation, no camera code, and no camera permission in the manifest.
    ///
    /// Per the product contract, body play must not appear in child UI unless a real, verified
    /// pose provider exists. None does, so nothing in this build references this type at
    /// runtime; it exists so a later branch can add MediaPipe Pose Landmarker (primary) or
    /// MoveNet via Sentis (fallback) behind the same IChoiceInput the adventures already use,
    /// without touching a single line of adventure logic.
    ///
    /// Thresholds are deliberately expressed relative to shoulder width and the calibration
    /// pose, never in pixels, so they hold across body sizes and camera distances.
    /// </summary>
    public interface IPoseChoiceProvider : IChoiceInput
    {
        /// <summary>Tracking quality 0..1. Below MinimumConfidence the provider must not answer.</summary>
        float TrackingConfidence { get; }

        /// <summary>Raised when tracking is lost or regained, so the scene can pause kindly.</summary>
        event Action<bool> TrackingChanged;

        /// <summary>Reach distance needed, as a multiple of shoulder width.</summary>
        float ReachThresholdShoulders { get; set; }

        /// <summary>How long the reach must be held before it counts, in seconds.</summary>
        float DwellSeconds { get; set; }

        /// <summary>Extra distance required to leave a side once entered, preventing flicker.</summary>
        float HysteresisShoulders { get; set; }

        /// <summary>Minimum time between two accepted choices.</summary>
        float CooldownSeconds { get; set; }

        void BeginCalibration();
        void CancelCalibration();
        bool IsCalibrated { get; }
    }
}
