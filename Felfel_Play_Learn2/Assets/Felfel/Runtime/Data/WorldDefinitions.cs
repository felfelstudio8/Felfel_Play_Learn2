using System;
using System.Collections.Generic;
using UnityEngine;
using Felfel.Audio;

namespace Felfel.Data
{
    /// <summary>One of the six authored Wonder Seed stages.</summary>
    [Serializable]
    public class GrowthStage
    {
        [Tooltip("Sprite name in the approved library, e.g. seed_stage_3.")]
        public string spriteName = "seed_stage_1";

        [Tooltip("Short line describing what changed, shown in the recap frame.")]
        public string descriptionLocKey = "growth.stage1";

        [Tooltip("Extra world life this stage switches on: lanterns, fireflies, a bridge.")]
        public string worldFlag = "";
    }

    [Serializable]
    public class DistrictDefinition
    {
        public AdventureId id = AdventureId.NumberGarden;
        public string nameLocKey = "district.numbergarden";

        [Tooltip("Sprite name of the map marker in the approved library.")]
        public string markerSpriteName = "map_district_numbergarden";

        [Tooltip("Position on the map, in world units relative to the map root.")]
        public Vector2 mapPosition;

        [Tooltip("Scene to load. Empty for districts that are alive but not yet enterable.")]
        public string sceneName = "";

        /// <summary>
        /// False for Sound Forest and Lantern Lake. They stay animated and inviting; tapping
        /// them plays a small "still sleeping" flourish rather than showing a Coming Soon
        /// button or a dead-end message, which the product contract forbids.
        /// </summary>
        public bool isPlayable = true;

        [Tooltip("AudioBank slot for the gentle line when a child taps a not-yet-open district.")]
        public string sleepingSlotId = "map.district.sleeping";
    }

    /// <summary>
    /// The whole map, including the two future districts, from day one. Building the data model
    /// for five now means adding Sound Forest later is content, not a refactor.
    /// </summary>
    [CreateAssetMenu(fileName = "WorldMapDefinition", menuName = "Felfel/World Map Definition", order = 40)]
    public class WorldMapDefinition : ScriptableObject
    {
        public List<DistrictDefinition> districts = new List<DistrictDefinition>();
        public List<GrowthStage> growthStages = new List<GrowthStage>();

        public DistrictDefinition Get(AdventureId id)
        {
            for (int i = 0; i < districts.Count; i++)
                if (districts[i] != null && districts[i].id == id) return districts[i];
            return null;
        }

        public GrowthStage StageAt(int index)
        {
            if (growthStages.Count == 0) return null;
            return growthStages[Mathf.Clamp(index, 0, growthStages.Count - 1)];
        }
    }

    /// <summary>
    /// Everything one adventure needs: names, scene, bands, round count, audio and reward.
    /// A new adventure is a new asset plus a scene, not new flow code.
    /// </summary>
    [CreateAssetMenu(fileName = "AdventureDefinition", menuName = "Felfel/Adventure Definition", order = 41)]
    public class AdventureDefinition : ScriptableObject
    {
        public AdventureId id = AdventureId.NumberGarden;

        public string displayNameArKey = "district.numbergarden";
        public string displayNameEnKey = "district.numbergarden";

        public string sceneName = "10_NumberGarden";

        [Tooltip("Rounds per session. The contract is eight, roughly two to four minutes.")]
        [Range(4, 12)] public int roundsPerSession = 8;

        public NumberRoundBank[] numberBanks = new NumberRoundBank[0];
        public ShapeRoundBank[] shapeBanks = new ShapeRoundBank[0];
        public StarGoalConfig starGoalConfig;

        public AudioBank audioBank;
        public AudioClip musicLoop;

        [Tooltip("Backdrop sprite name in the approved library.")]
        public string backdropSpriteName = "bg_numbergarden";

        [Tooltip("Growth reward granted on completion. Every completed session grows the garden.")]
        public string growthRewardId = "session";

        public NumberRoundBank NumberBankFor(Band b)
        {
            for (int i = 0; i < numberBanks.Length; i++)
                if (numberBanks[i] != null && numberBanks[i].band == b) return numberBanks[i];
            return numberBanks.Length > 0 ? numberBanks[0] : null;
        }

        public ShapeRoundBank ShapeBankFor(Band b)
        {
            for (int i = 0; i < shapeBanks.Length; i++)
                if (shapeBanks[i] != null && shapeBanks[i].band == b) return shapeBanks[i];
            return shapeBanks.Length > 0 ? shapeBanks[0] : null;
        }
    }
}
