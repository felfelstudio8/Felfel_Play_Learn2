using UnityEngine;
using Felfel.Core;
using Felfel.Data;

namespace Felfel.World
{
    /// <summary>
    /// Turns finished sessions into garden growth and a band recommendation.
    ///
    /// Two rules from the product contract are enforced here:
    ///
    ///   1. EVERY completed session grows the garden, regardless of accuracy. Growth is the
    ///      reason to return, and it must never be something a child can fail to earn.
    ///   2. Only INDEPENDENT correct answers move the band recommendation. Repaired answers
    ///      count as participation. This keeps the recommendation meaningful without ever
    ///      showing the child a score.
    ///
    /// There is no currency, no chance reward, no daily-login bonus and no streak anywhere in
    /// this file, and no way to add one without changing this comment.
    /// </summary>
    public static class Progression
    {
        /// <summary>Independent-correct ratio needed before suggesting the next band up.</summary>
        private const float PromoteRatio = 0.8f;

        /// <summary>Ratio below which a gentler band is suggested. Deliberately forgiving.</summary>
        private const float EaseRatio = 0.35f;

        /// <summary>Minimum rounds seen in a band before any recommendation changes.</summary>
        private const int MinimumSample = 16;

        /// <summary>
        /// Record a finished session. Returns the growth stage after the session so the caller
        /// can show the change.
        /// </summary>
        public static int CompleteSession(AdventureId id, int roundsCompleted, int independentCorrect)
        {
            SaveDataV3 d = SaveSystem.Data;
            d.completedSessions++;

            AdventureProgress p = ProgressFor(id);
            if (p != null)
            {
                p.participations += roundsCompleted;
                p.independentCorrect += independentCorrect;
                UpdateBand(p);
            }

            // One growth action per completed session, independent of score.
            if (d.gardenGrowthStage < SaveSystem.GrowthStageCount - 1) d.gardenGrowthStage++;

            UpdateRecommendation(d);

            SaveSystem.MarkDirty();
            SaveSystem.Save(true);
            return d.gardenGrowthStage;
        }

        public static AdventureProgress ProgressFor(AdventureId id)
        {
            AdventuresData a = SaveSystem.Data.adventures;
            switch (id)
            {
                case AdventureId.ShapeHouse: return a.shapeHouse;
                case AdventureId.NumberGarden: return a.numberGarden;
                default: return null;    // Star Goal has no band; it is participation only
            }
        }

        public static Band BandFor(AdventureId id)
        {
            AdventureProgress p = ProgressFor(id);
            return p == null ? Band.Buds : BandNames.FromSaveKey(p.band);
        }

        /// <summary>
        /// Move the band at most one step, and only with enough evidence. A child should never
        /// be bounced between bands by one good or one distracted session.
        /// </summary>
        private static void UpdateBand(AdventureProgress p)
        {
            if (p.participations < MinimumSample) return;

            float ratio = p.participations > 0 ? p.independentCorrect / (float)p.participations : 0f;
            Band current = BandNames.FromSaveKey(p.band);

            if (ratio >= PromoteRatio && current < Band.Adventurers)
            {
                p.band = BandNames.SaveKey(current + 1);
                ResetSample(p);
            }
            else if (ratio <= EaseRatio && current > Band.Buds)
            {
                p.band = BandNames.SaveKey(current - 1);
                ResetSample(p);
            }
        }

        /// <summary>
        /// After a band change the old ratio no longer describes the new difficulty, so the
        /// sample restarts. Concept summaries are kept - they are the parent's practice record.
        /// </summary>
        private static void ResetSample(AdventureProgress p)
        {
            p.participations = 0;
            p.independentCorrect = 0;
        }

        /// <summary>
        /// Suggest whichever playable adventure has had the least practice. Shown to the parent
        /// as text plus an icon, never as a grade, and it never blocks the child's free choice.
        /// </summary>
        private static void UpdateRecommendation(SaveDataV3 d)
        {
            int ng = d.adventures.numberGarden.participations;
            int sh = d.adventures.shapeHouse.participations;
            int sg = d.adventures.starGoal.sessions * 8;   // rough parity with a round count

            if (ng <= sh && ng <= sg) d.recommendedNext = "numberGarden";
            else if (sh <= ng && sh <= sg) d.recommendedNext = "shapeHouse";
            else d.recommendedNext = "starGoal";
        }

        public static void CompleteStarGoalSession(int starsRestored)
        {
            SaveDataV3 d = SaveSystem.Data;
            d.adventures.starGoal.sessions++;
            d.adventures.starGoal.starsRestored += Mathf.Max(0, starsRestored);
            d.completedSessions++;

            if (d.gardenGrowthStage < SaveSystem.GrowthStageCount - 1) d.gardenGrowthStage++;
            UpdateRecommendation(d);

            SaveSystem.MarkDirty();
            SaveSystem.Save(true);
        }
    }
}
