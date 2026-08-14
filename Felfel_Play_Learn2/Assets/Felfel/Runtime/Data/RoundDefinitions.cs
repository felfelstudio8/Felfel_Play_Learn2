using System;
using System.Collections.Generic;
using UnityEngine;

namespace Felfel.Data
{
    // ------------------------------------------------------------------ Number Garden
    public enum NumberPromptType { QuantityToNumeral = 0, NumeralToQuantity = 1, EqualQuantityMatch = 2 }

    /// <summary>Countable object families. Each is a separate illustrated prop from the approved library.</summary>
    public enum ObjectFamily { Apple = 0, Flower = 1, Firefly = 2, LanternBerry = 3, Ladybug = 4 }

    public static class ObjectFamilies
    {
        public static string SpriteName(ObjectFamily f)
        {
            switch (f)
            {
                case ObjectFamily.Flower: return "prop_ng_flower";
                case ObjectFamily.Firefly: return "prop_ng_firefly";
                case ObjectFamily.LanternBerry: return "prop_ng_berry";
                case ObjectFamily.Ladybug: return "prop_ng_ladybug";
                default: return "prop_ng_apple_a";
            }
        }

        /// <summary>
        /// How many of this family fit legibly on a mid-size phone before the layout stops
        /// being countable. The validator refuses a round that exceeds this.
        /// </summary>
        public static int MaxLegibleCount(ObjectFamily f)
        {
            switch (f)
            {
                case ObjectFamily.Firefly: return 10;
                case ObjectFamily.Ladybug: return 10;
                case ObjectFamily.LanternBerry: return 10;
                case ObjectFamily.Flower: return 8;
                default: return 8;   // apples are the largest prop
            }
        }
    }

    [Serializable]
    public class NumberRound
    {
        public Band band = Band.Buds;
        public NumberPromptType promptType = NumberPromptType.QuantityToNumeral;

        [Range(1, 10)] public int targetValue = 1;
        [Range(1, 10)] public int distractorValue = 2;

        public ObjectFamily objectFamily = ObjectFamily.Apple;

        [Tooltip("Named layout in the scene: how the countable objects are arranged.")]
        public string layoutId = "cluster_small";

        [Tooltip("AudioBank slot for the spoken instruction.")]
        public string instructionSlotId = "ng.count.generic";

        /// <summary>Concept key for the parent practice summary, e.g. "count_5".</summary>
        public string ConceptId { get { return "count_" + targetValue; } }
    }

    // -------------------------------------------------------------------- Shape House
    public enum ShapeKind { Circle = 0, Square = 1, Triangle = 2, Rectangle = 3, Star = 4 }

    public enum ShapePromptType { Direct = 0, Variant = 1, RealObjectCue = 2 }

    public static class Shapes
    {
        public static string SpriteName(ShapeKind s)
        {
            switch (s)
            {
                case ShapeKind.Square: return "prop_sh_shape_square";
                case ShapeKind.Triangle: return "prop_sh_shape_triangle";
                case ShapeKind.Rectangle: return "prop_sh_shape_rect";
                case ShapeKind.Star: return "prop_sh_shape_star";
                default: return "prop_sh_shape_circle";
            }
        }

        public static string LocKey(ShapeKind s)
        {
            switch (s)
            {
                case ShapeKind.Square: return "shape.square";
                case ShapeKind.Triangle: return "shape.triangle";
                case ShapeKind.Rectangle: return "shape.rectangle";
                case ShapeKind.Star: return "shape.star";
                default: return "shape.circle";
            }
        }

        /// <summary>
        /// The single distinguishing feature Felfel points out during a gentle repair. Never a
        /// colour: all five shapes share one material precisely so colour cannot be the cue.
        /// </summary>
        public static string RepairFeatureKey(ShapeKind s)
        {
            switch (s)
            {
                case ShapeKind.Square: return "shape.feature.square";      // four equal sides
                case ShapeKind.Triangle: return "shape.feature.triangle";  // three corners
                case ShapeKind.Rectangle: return "shape.feature.rectangle";// long and short sides
                case ShapeKind.Star: return "shape.feature.star";          // pointed arms
                default: return "shape.feature.circle";                    // no corners at all
            }
        }
    }

    [Serializable]
    public class ShapeRound
    {
        public Band band = Band.Buds;
        public ShapePromptType promptType = ShapePromptType.Direct;

        public ShapeKind targetShape = ShapeKind.Circle;
        public ShapeKind distractorShape = ShapeKind.Square;

        [Tooltip("Outline rather than filled presentation for the Adventurers band.")]
        public bool useOutline;

        [Tooltip("Safe rotation in degrees. Never enough to turn one shape into another.")]
        [Range(-45f, 45f)] public float rotationDegrees;

        [Tooltip("Which socket on the house this answer repairs: window, roof, door.")]
        public string placementSocketId = "window_a";

        public string instructionSlotId = "sh.match.generic";

        public string ConceptId { get { return "shape_" + targetShape.ToString().ToLowerInvariant(); } }
    }

    // ----------------------------------------------------------------------- Star Goal
    [CreateAssetMenu(fileName = "StarGoalConfig", menuName = "Felfel/Star Goal Config", order = 33)]
    public class StarGoalConfig : ScriptableObject
    {
        [Tooltip("Total session length in seconds.")]
        [Range(30f, 90f)] public float sessionSeconds = 52f;

        [Tooltip("Travel time of the first star-ball. The contract floor is 3.0 s.")]
        [Range(2.2f, 6f)] public float startTravelSeconds = 3.4f;

        [Tooltip("Travel time it eases down to. The contract floor is 2.4 s.")]
        [Range(2.2f, 6f)] public float endTravelSeconds = 2.5f;

        [Tooltip("Hard floor. The contract says never below 2.2 s.")]
        [Range(2.2f, 6f)] public float minimumTravelSeconds = 2.3f;

        [Tooltip("A missed ball returns slower by this much, so a struggling child gets more time.")]
        [Range(0f, 1.5f)] public float missSlowdownSeconds = 0.45f;

        [Tooltip("Pause between one ball leaving and the next arriving.")]
        [Range(0.4f, 2.5f)] public float gapSeconds = 1.1f;

        [Tooltip("Never more than this many consecutive spawns from the same side.")]
        [Range(1, 3)] public int maxSameSideRun = 2;

        [Tooltip("Stars added to the sky per successful save.")]
        [Range(1, 3)] public int starsPerSave = 1;

        public float TravelAt(float normalizedProgress)
        {
            float t = Mathf.Clamp01(normalizedProgress);
            float v = Mathf.Lerp(startTravelSeconds, endTravelSeconds, t);
            return Mathf.Max(minimumTravelSeconds, v);
        }
    }

    // ------------------------------------------------------------------ Content banks
    [CreateAssetMenu(fileName = "NumberRoundBank", menuName = "Felfel/Number Round Bank", order = 30)]
    public class NumberRoundBank : ScriptableObject
    {
        public Band band = Band.Buds;
        public List<NumberRound> rounds = new List<NumberRound>();
    }

    [CreateAssetMenu(fileName = "ShapeRoundBank", menuName = "Felfel/Shape Round Bank", order = 31)]
    public class ShapeRoundBank : ScriptableObject
    {
        public Band band = Band.Buds;
        public List<ShapeRound> rounds = new List<ShapeRound>();
    }
}
