using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Felfel.Core;
using Felfel.Audio;
using Felfel.Data;
using Felfel.Modules.Shared;

namespace Felfel.World
{
    /// <summary>
    /// The Home World: one connected illustrated landscape with five districts as real places.
    ///
    /// What this is not, by contract: a menu, a list of labels, a grid of tiles, or a screen
    /// with a "Coming Soon" button. Sound Forest and Lantern Lake are visible, animated and
    /// inviting; tapping them plays a small "still sleeping" flourish rather than a dead end.
    /// </summary>
    public class WorldMapController : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private WorldMapDefinition map;
        [SerializeField] private AdventureDefinition[] adventures = new AdventureDefinition[0];

        [Header("Scene")]
        [SerializeField] private CharacterRig felfel;
        [SerializeField] private CharacterRig nawwara;
        [SerializeField] private Transform districtRoot;
        [SerializeField] private WonderSeed wonderSeed;
        [SerializeField] private Transform playButton;
        [SerializeField] private Transform felfelStartPoint;

        [Header("Parallax layers, far to near")]
        [SerializeField] private ParallaxLayer[] parallaxLayers = new ParallaxLayer[0];

        private readonly List<DistrictMarker> _markers = new List<DistrictMarker>();

        private void Start()
        {
            if (wonderSeed != null) wonderSeed.ShowStage(SaveSystem.Data.gardenGrowthStage, false);
            CollectMarkers();

            if (!SaveSystem.Data.hasSeenFirstRun) StartCoroutine(FirstRunTeaching());
        }

        private void CollectMarkers()
        {
            _markers.Clear();
            if (districtRoot == null) return;
            DistrictMarker[] found = districtRoot.GetComponentsInChildren<DistrictMarker>(true);
            for (int i = 0; i < found.Length; i++)
            {
                _markers.Add(found[i]);
                found[i].Tapped += OnDistrictTapped;
            }
        }

        /// <summary>
        /// The first-run teaching moment. No text tutorial, no arrow, no modal: Felfel waves,
        /// walks to the sunflower Play button, and pats it twice. A four-year-old understands
        /// this without a word being read to them.
        /// </summary>
        private IEnumerator FirstRunTeaching()
        {
            if (felfel == null || playButton == null) yield break;

            if (felfelStartPoint != null) felfel.transform.position = felfelStartPoint.position;

            yield return new WaitForSeconds(0.6f);
            yield return felfel.PlayPose("wave", 1.1f);

            yield return felfel.WalkTo(playButton.localPosition.x - 1.1f);
            yield return new WaitForSeconds(0.25f);

            for (int i = 0; i < 2; i++)
            {
                yield return felfel.PlayPose("point", 0.28f);
                Tween.Punch(playButton, 0.16f, 0.32f);
                if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.SoftNudge);
                yield return new WaitForSeconds(0.34f);
            }

            SaveSystem.Data.hasSeenFirstRun = true;
            SaveSystem.MarkDirty();
            SaveSystem.Save();
        }

        private void OnDistrictTapped(DistrictMarker marker)
        {
            DistrictDefinition def = map != null ? map.Get(marker.Id) : null;
            if (def == null) return;

            if (!def.isPlayable || string.IsNullOrEmpty(def.sceneName))
            {
                StartCoroutine(SleepingDistrict(marker, def));
                return;
            }

            if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.ButtonPress);
            if (SceneFlow.Instance != null) SceneFlow.Instance.Go(def.sceneName);
        }

        /// <summary>
        /// A district that is not open yet. It stirs, glows, and settles again - the place is
        /// asleep, not locked. No message, no button, no dead end.
        /// </summary>
        private IEnumerator SleepingDistrict(DistrictMarker marker, DistrictDefinition def)
        {
            Tween.Punch(marker.transform, 0.09f, 0.6f);
            if (AudioService.Instance != null) AudioService.Instance.PlayVoice(def.sleepingSlotId);
            marker.PlayStirring();

            if (nawwara != null)
            {
                nawwara.SetPose("tilt");
                yield return new WaitForSeconds(0.9f);
                nawwara.SetPose("float");
            }
            yield return new WaitForSeconds(0.4f);
        }

        /// <summary>Called by the big sunflower button: today's adventure, chosen for the child.</summary>
        public void PlayTodaysAdventure()
        {
            string next = SaveSystem.Data.recommendedNext;
            AdventureId id = AdventureId.NumberGarden;
            if (next == "shapeHouse") id = AdventureId.ShapeHouse;
            else if (next == "starGoal") id = AdventureId.StarGoal;

            DistrictDefinition def = map != null ? map.Get(id) : null;
            if (def == null || string.IsNullOrEmpty(def.sceneName)) return;

            if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.ButtonPress);
            if (SceneFlow.Instance != null) SceneFlow.Instance.Go(def.sceneName);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _markers.Count; i++)
                if (_markers[i] != null) _markers[i].Tapped -= OnDistrictTapped;
        }
    }
}
