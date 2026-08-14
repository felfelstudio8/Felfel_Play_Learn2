using System;
using System.IO;
using UnityEngine;

namespace Felfel.Core
{
    /// <summary>
    /// Local JSON save with an atomic write and a whitelist guard.
    ///
    /// Atomicity: the payload is written to a temp file, flushed, then moved over the real file.
    /// A process kill mid-write therefore leaves either the old complete file or the new complete
    /// file, never a truncated one - which matters on Android, where the OS can stop the app at
    /// any moment.
    ///
    /// There is no network call anywhere in this class. The save never leaves the device.
    /// </summary>
    public static class SaveSystem
    {
        private const string FileName = "felfel_save_v3.json";
        private const string TempName = "felfel_save_v3.tmp";
        private const string BackupName = "felfel_save_v3.bak";

        public static event Action<SaveDataV3> Loaded;
        public static event Action<SaveDataV3> Saved;

        private static SaveDataV3 _data;
        private static bool _dirty;

        public static SaveDataV3 Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        private static string Dir => Application.persistentDataPath;
        private static string Path => System.IO.Path.Combine(Dir, FileName);
        private static string TempPath => System.IO.Path.Combine(Dir, TempName);
        private static string BackupPath => System.IO.Path.Combine(Dir, BackupName);

        public static void Load()
        {
            _data = ReadFromDisk() ?? new SaveDataV3();
            Sanitize(_data);
            if (Loaded != null) Loaded(_data);
        }

        private static SaveDataV3 ReadFromDisk()
        {
            try
            {
                if (!File.Exists(Path))
                {
                    // A crash between the move and the flush can leave only a backup.
                    if (File.Exists(BackupPath))
                    {
                        Debug.LogWarning("[Felfel] Save missing; recovering from backup.");
                        return Parse(File.ReadAllText(BackupPath));
                    }
                    return null;
                }
                return Parse(File.ReadAllText(Path));
            }
            catch (Exception e)
            {
                Debug.LogError("[Felfel] Save read failed, starting fresh: " + e.Message);
                return null;
            }
        }

        private static SaveDataV3 Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;

            // Peek at the version before committing to a shape.
            VersionProbe probe = JsonUtility.FromJson<VersionProbe>(json);
            if (probe == null) return null;

            if (probe.schemaVersion >= SaveDataV3.CurrentSchemaVersion)
                return JsonUtility.FromJson<SaveDataV3>(json);

            return Migrate(json, probe.schemaVersion);
        }

        /// <summary>
        /// Bring an older save forward. Only fields that map cleanly survive; everything else is
        /// dropped with a logged note rather than guessed at.
        /// </summary>
        private static SaveDataV3 Migrate(string json, int fromVersion)
        {
            SaveDataV3 fresh = new SaveDataV3();

            if (fromVersion == 2)
            {
                try
                {
                    SaveDataV2 old = JsonUtility.FromJson<SaveDataV2>(json);
                    if (old != null)
                    {
                        fresh.adventures.numberGarden.band = string.IsNullOrEmpty(old.band) ? "Buds" : old.band;
                        fresh.completedSessions = Mathf.Max(0, old.sessionsCompleted);
                        fresh.settings.musicVol = Mathf.Clamp01(old.musicVolume);
                        fresh.settings.sfxVol = Mathf.Clamp01(old.sfxVolume);
                        Debug.Log("[Felfel] Migrated save v2 -> v3: kept band and session count; " +
                                  "everything else was reset because v2 had no equivalent field.");
                    }
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Felfel] v2 migration failed, starting fresh: " + e.Message);
                }
            }
            else
            {
                Debug.LogWarning("[Felfel] Unknown save version " + fromVersion + "; starting fresh.");
            }

            fresh.schemaVersion = SaveDataV3.CurrentSchemaVersion;
            return fresh;
        }

        /// <summary>
        /// The whitelist guard. Clamps every field to a sane range so a corrupted or
        /// hand-edited file cannot put the game into an impossible state.
        /// </summary>
        public static void Sanitize(SaveDataV3 d)
        {
            if (d == null) return;
            d.schemaVersion = SaveDataV3.CurrentSchemaVersion;

            if (d.settings == null) d.settings = new SettingsData();
            d.settings.musicVol = Mathf.Clamp01(d.settings.musicVol);
            d.settings.sfxVol = Mathf.Clamp01(d.settings.sfxVol);
            d.settings.voiceVol = Mathf.Clamp01(d.settings.voiceVol);
            if (d.settings.languageUi != "ar" && d.settings.languageUi != "en") d.settings.languageUi = "ar";

            d.gardenGrowthStage = Mathf.Clamp(d.gardenGrowthStage, 0, GrowthStageCount - 1);
            d.completedSessions = Mathf.Max(0, d.completedSessions);
            d.lastSessionMinutes = Mathf.Clamp(d.lastSessionMinutes, 0, 24 * 60);

            if (d.adventures == null) d.adventures = new AdventuresData();
            SanitizeAdventure(d.adventures.numberGarden);
            SanitizeAdventure(d.adventures.shapeHouse);
            if (d.adventures.starGoal == null) d.adventures.starGoal = new StarGoalProgress();
            d.adventures.starGoal.sessions = Mathf.Max(0, d.adventures.starGoal.sessions);
            d.adventures.starGoal.starsRestored = Mathf.Max(0, d.adventures.starGoal.starsRestored);

            if (d.recommendedNext != "numberGarden" && d.recommendedNext != "shapeHouse" &&
                d.recommendedNext != "starGoal")
                d.recommendedNext = "numberGarden";
        }

        public const int GrowthStageCount = 6;

        private static void SanitizeAdventure(AdventureProgress a)
        {
            if (a == null) return;
            if (a.band != "Buds" && a.band != "Explorers" && a.band != "Adventurers") a.band = "Buds";
            a.independentCorrect = Mathf.Max(0, a.independentCorrect);
            a.participations = Mathf.Max(0, a.participations);
            if (a.conceptSummaries == null) return;
            for (int i = 0; i < a.conceptSummaries.Count; i++)
            {
                ConceptSummary c = a.conceptSummaries[i];
                if (c == null) continue;
                c.seen = Mathf.Max(0, c.seen);
                c.independent = Mathf.Max(0, c.independent);
                c.repaired = Mathf.Max(0, c.repaired);
            }
        }

        /// <summary>Mark the save dirty; the flush happens at a safe moment (see Flush).</summary>
        public static void MarkDirty() { _dirty = true; }

        public static void Save(bool force = false)
        {
            if (!force && !_dirty) return;
            if (_data == null) return;

            Sanitize(_data);
            try
            {
                string json = JsonUtility.ToJson(_data, true);

                // temp -> flush -> replace, so a kill never leaves a half-written save.
                File.WriteAllText(TempPath, json);

                if (File.Exists(Path))
                {
                    if (File.Exists(BackupPath)) File.Delete(BackupPath);
                    File.Move(Path, BackupPath);
                }
                File.Move(TempPath, Path);

                _dirty = false;
                if (Saved != null) Saved(_data);
            }
            catch (Exception e)
            {
                Debug.LogError("[Felfel] Save write failed: " + e.Message);
            }
        }

        /// <summary>Wipe local progress. Only reachable from behind the parent gate.</summary>
        public static void ResetAll()
        {
            _data = new SaveDataV3();
            _dirty = true;
            Save(true);
            if (Loaded != null) Loaded(_data);
        }

        [Serializable]
        private class VersionProbe { public int schemaVersion; }
    }
}
