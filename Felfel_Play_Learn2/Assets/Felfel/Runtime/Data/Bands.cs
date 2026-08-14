using System;
using UnityEngine;

namespace Felfel.Data
{
    /// <summary>
    /// Difficulty bands. Named for the child, never for a grade: a child is a Bud, an Explorer
    /// or an Adventurer. There is no level number, no score and no rank anywhere in the UI.
    /// </summary>
    public enum Band { Buds = 0, Explorers = 1, Adventurers = 2 }

    public static class BandNames
    {
        public static string LocKey(Band b)
        {
            switch (b)
            {
                case Band.Explorers: return "band.explorers";
                case Band.Adventurers: return "band.adventurers";
                default: return "band.buds";
            }
        }

        public static string SaveKey(Band b)
        {
            switch (b)
            {
                case Band.Explorers: return "Explorers";
                case Band.Adventurers: return "Adventurers";
                default: return "Buds";
            }
        }

        public static Band FromSaveKey(string s)
        {
            if (s == "Explorers") return Band.Explorers;
            if (s == "Adventurers") return Band.Adventurers;
            return Band.Buds;
        }

        /// <summary>Sprite name in the approved library for this band's icon.</summary>
        public static string IconSprite(Band b)
        {
            switch (b)
            {
                case Band.Explorers: return "ui_icon_band_explorers";
                case Band.Adventurers: return "ui_icon_band_adventurers";
                default: return "ui_icon_band_buds";
            }
        }
    }

    public enum AdventureId { NumberGarden = 0, ShapeHouse = 1, StarGoal = 2, SoundForest = 3, LanternLake = 4 }

    public static class AdventureIds
    {
        public static string SaveKey(AdventureId id)
        {
            switch (id)
            {
                case AdventureId.ShapeHouse: return "shapeHouse";
                case AdventureId.StarGoal: return "starGoal";
                case AdventureId.SoundForest: return "soundForest";
                case AdventureId.LanternLake: return "lanternLake";
                default: return "numberGarden";
            }
        }

        /// <summary>Districts that are playable in this release. The other two are alive but not enterable.</summary>
        public static bool IsPlayable(AdventureId id)
        {
            return id == AdventureId.NumberGarden || id == AdventureId.ShapeHouse || id == AdventureId.StarGoal;
        }
    }
}
