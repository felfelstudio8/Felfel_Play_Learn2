using System.Collections;
using UnityEngine;
using Felfel.Localization;
using Felfel.Data;

namespace Felfel.Core
{
    /// <summary>
    /// The only always-loaded object. Sets device policy, loads the save, wires localization,
    /// warms the pools, and hands off to the Home World.
    ///
    /// Deliberately absent: any network call, analytics init, remote config fetch, ad SDK,
    /// crash reporter, account check or cloud sync. The product contract bans all of them, and
    /// bootstrap is where such things normally get added, so their absence is the point.
    /// </summary>
    [DisallowMultipleComponent]
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private LocalizationTable localization;
        [SerializeField] private WorldMapDefinition worldMap;
        [SerializeField] private float minimumSplashSeconds = 0.6f;

        public static WorldMapDefinition WorldMap { get; private set; }

        private void Awake()
        {
            UnityEngine.Object.DontDestroyOnLoad(gameObject);

            ApplyDevicePolicy();

            SaveSystem.Load();
            Loc.SetTable(localization);
            Loc.Language = SaveSystem.Data.settings.languageUi;
            WorldMap = worldMap;

            Tween.Warmup(96);
        }

        private void Start()
        {
            StartCoroutine(GoHome());
        }

        /// <summary>
        /// Landscape only, steady 30 FPS, screen stays awake during a session.
        ///
        /// 30 rather than 60: the target is a stable frame on a mid-range Android device, and a
        /// consistent 30 reads calmer than a 60 that stutters. vSync is disabled so
        /// targetFrameRate is actually honoured on Android.
        /// </summary>
        private void ApplyDevicePolicy()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 30;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private IEnumerator GoHome()
        {
            yield return new WaitForSeconds(minimumSplashSeconds);
            if (SceneFlow.Instance != null) SceneFlow.Instance.Go(SceneNames.HomeWorld);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) SaveSystem.Save(true);
        }

        private void OnApplicationQuit()
        {
            SaveSystem.Save(true);
        }
    }
}
