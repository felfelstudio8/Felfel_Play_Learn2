using System;
using UnityEngine;

namespace Felfel.Core
{
    /// <summary>
    /// Settings live in the save file; this is the change notification layer so a volume slider
    /// applies live rather than on the next scene load.
    /// </summary>
    public static class Settings
    {
        public static event Action Changed;

        public static float MusicVolume
        {
            get { return SaveSystem.Data.settings.musicVol; }
            set { SaveSystem.Data.settings.musicVol = Mathf.Clamp01(value); Commit(); }
        }

        public static float SfxVolume
        {
            get { return SaveSystem.Data.settings.sfxVol; }
            set { SaveSystem.Data.settings.sfxVol = Mathf.Clamp01(value); Commit(); }
        }

        public static float VoiceVolume
        {
            get { return SaveSystem.Data.settings.voiceVol; }
            set { SaveSystem.Data.settings.voiceVol = Mathf.Clamp01(value); Commit(); }
        }

        /// <summary>
        /// Swaps choice-relevant art to the high-contrast variant set and raises target
        /// separation. Never used to encode correctness - only legibility.
        /// </summary>
        public static bool HighContrast
        {
            get { return SaveSystem.Data.settings.highContrast; }
            set { SaveSystem.Data.settings.highContrast = value; Commit(); }
        }

        private static void Commit()
        {
            SaveSystem.MarkDirty();
            SaveSystem.Save();
            if (Changed != null) Changed();
        }
    }
}
