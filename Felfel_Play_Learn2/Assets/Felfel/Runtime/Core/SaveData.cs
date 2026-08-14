using System;
using System.Collections.Generic;
using UnityEngine;

namespace Felfel.Core
{
    /// <summary>
    /// Save schema v3 - a strict whitelist.
    ///
    /// Nothing outside these fields is ever written to disk. In particular there is no camera
    /// frame, video, screenshot, pose landmark, motion trajectory, biometric value, child name,
    /// date of birth, or any identifier. There is no networking in this build, so nothing is
    /// transmitted anywhere either. SaveSystem.Sanitize enforces the whitelist on every write.
    /// </summary>
    [Serializable]
    public class SaveDataV3
    {
        public const int CurrentSchemaVersion = 3;

        public int schemaVersion = CurrentSchemaVersion;
        public SettingsData settings = new SettingsData();
        public int gardenGrowthStage;
        public int completedSessions;
        public AdventuresData adventures = new AdventuresData();
        public string recommendedNext = "numberGarden";

        /// <summary>Minutes of continuous play, used only for the gentle rest nudge. Not persisted history.</summary>
        public int lastSessionMinutes;

        /// <summary>True once the first-run teaching moment has played, so it is not repeated.</summary>
        public bool hasSeenFirstRun;
    }

    [Serializable]
    public class SettingsData
    {
        public float musicVol = 0.8f;
        public float sfxVol = 0.8f;
        public float voiceVol = 1.0f;
        public bool highContrast;
        public string languageUi = "ar";
    }

    [Serializable]
    public class AdventuresData
    {
        public AdventureProgress numberGarden = new AdventureProgress();
        public AdventureProgress shapeHouse = new AdventureProgress();
        public StarGoalProgress starGoal = new StarGoalProgress();
    }

    [Serializable]
    public class AdventureProgress
    {
        public string band = "Buds";
        public int independentCorrect;
        public int participations;

        /// <summary>
        /// Per-concept practice counts, e.g. "count_5" or "shape_circle". Unity's JsonUtility
        /// cannot serialize a Dictionary, so this is a parallel key/value pair list.
        /// </summary>
        public List<ConceptSummary> conceptSummaries = new List<ConceptSummary>();

        public ConceptSummary GetOrCreate(string conceptId)
        {
            for (int i = 0; i < conceptSummaries.Count; i++)
                if (conceptSummaries[i].conceptId == conceptId) return conceptSummaries[i];

            ConceptSummary s = new ConceptSummary { conceptId = conceptId };
            conceptSummaries.Add(s);
            return s;
        }
    }

    [Serializable]
    public class ConceptSummary
    {
        public string conceptId;
        public int seen;
        public int independent;   // solved without repair
        public int repaired;      // solved after the gentle repair walkthrough
    }

    [Serializable]
    public class StarGoalProgress
    {
        public int sessions;
        public int starsRestored;
    }

    /// <summary>
    /// The v2 shape the older prototype wrote. No v2 file exists in this repository, so this
    /// exists only so a returning owner's device is not stranded; the migration keeps the two
    /// fields that map cleanly and logs everything it drops.
    /// </summary>
    [Serializable]
    public class SaveDataV2
    {
        public int schemaVersion;
        public string band;
        public int sessionsCompleted;
        public float musicVolume = 0.8f;
        public float sfxVolume = 0.8f;
    }
}
