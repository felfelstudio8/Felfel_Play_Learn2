using System.Collections.Generic;
using UnityEngine;
using Felfel.Core;
using Felfel.Data;

namespace Felfel.World
{
    /// <summary>
    /// "Today's Little Adventure" (مغامرة اليوم الصغيرة) - an optional calm path of about five to
    /// seven minutes, assembled from short pieces of the three adventures.
    ///
    /// Two contract rules shape this:
    ///
    ///   1. It NEVER blocks free choice. Picking a specific district stays equally available and
    ///      equally prominent; this is one option among four, not a funnel.
    ///   2. It is calm, not a gauntlet. Segments are shorter than a full session, the energetic
    ///      Star Goal break sits in the middle rather than at the end, and the whole path ends on
    ///      the quieter of the two two-choice adventures.
    ///
    /// The plan is a plain queue held for the duration of the path. Each module asks
    /// <see cref="Advance"/> when its segment finishes; if a segment remains, the flow continues
    /// there, otherwise the recap runs once for the whole path.
    /// </summary>
    public static class TodaysAdventure
    {
        public class Segment
        {
            public AdventureId Adventure;
            /// <summary>Rounds for a two-choice segment. Ignored by Star Goal.</summary>
            public int Rounds;
            /// <summary>Session length for Star Goal. Ignored by the two-choice adventures.</summary>
            public float Seconds;
        }

        private static readonly List<Segment> Plan = new List<Segment>();
        private static int _index = -1;

        /// <summary>True while a Today's path is running.</summary>
        public static bool IsActive { get { return _index >= 0 && _index < Plan.Count; } }

        public static Segment Current
        {
            get { return IsActive ? Plan[_index] : null; }
        }

        public static int SegmentNumber { get { return _index + 1; } }
        public static int SegmentCount { get { return Plan.Count; } }

        /// <summary>
        /// Build today's path. Starts with whichever adventure has had the least practice, so the
        /// path quietly balances without ever telling the child they are behind.
        /// </summary>
        public static void Begin()
        {
            Plan.Clear();

            AdventureId opener = Recommended();
            AdventureId closer = opener == AdventureId.NumberGarden
                ? AdventureId.ShapeHouse
                : AdventureId.NumberGarden;

            // ~2 min + ~50 s + ~2 min, plus transitions and the recap: five to seven minutes.
            Plan.Add(new Segment { Adventure = opener, Rounds = 4 });
            Plan.Add(new Segment { Adventure = AdventureId.StarGoal, Seconds = 45f });
            Plan.Add(new Segment { Adventure = closer, Rounds = 4 });

            _index = 0;
        }

        private static AdventureId Recommended()
        {
            switch (SaveSystem.Data.recommendedNext)
            {
                case "shapeHouse": return AdventureId.ShapeHouse;
                case "starGoal": return AdventureId.NumberGarden;  // the break belongs mid-path
                default: return AdventureId.NumberGarden;
            }
        }

        /// <summary>
        /// Move to the next segment. Returns the scene to load, or null when the path is done
        /// and the caller should run the recap.
        /// </summary>
        public static string Advance()
        {
            if (!IsActive) return null;

            _index++;
            if (!IsActive) { Clear(); return null; }

            switch (Plan[_index].Adventure)
            {
                case AdventureId.ShapeHouse: return SceneNames.ShapeHouse;
                case AdventureId.StarGoal: return SceneNames.StarGoal;
                default: return SceneNames.NumberGarden;
            }
        }

        /// <summary>The scene for the first segment, used by the sunflower button.</summary>
        public static string CurrentScene()
        {
            if (!IsActive) return SceneNames.HomeWorld;
            switch (Plan[_index].Adventure)
            {
                case AdventureId.ShapeHouse: return SceneNames.ShapeHouse;
                case AdventureId.StarGoal: return SceneNames.StarGoal;
                default: return SceneNames.NumberGarden;
            }
        }

        /// <summary>Rounds for the current segment, or the module's own default when free-playing.</summary>
        public static int RoundsFor(AdventureId id, int defaultRounds)
        {
            Segment s = Current;
            if (s == null || s.Adventure != id || s.Rounds <= 0) return defaultRounds;
            return s.Rounds;
        }

        public static float SecondsFor(AdventureId id, float defaultSeconds)
        {
            Segment s = Current;
            if (s == null || s.Adventure != id || s.Seconds <= 0f) return defaultSeconds;
            return s.Seconds;
        }

        /// <summary>Abandon the path - the child went Home mid-way, which is always allowed.</summary>
        public static void Clear()
        {
            Plan.Clear();
            _index = -1;
        }
    }
}
