using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Felfel.Core
{
    public static class SceneNames
    {
        public const string Boot = "00_Boot";
        public const string HomeWorld = "01_HomeWorld";
        public const string NumberGarden = "10_NumberGarden";
        public const string ShapeHouse = "11_ShapeHouse";
        public const string StarGoal = "12_StarGoal";
        public const string Results = "20_Results";
    }

    /// <summary>
    /// Scene transitions with a soft fade. Every scene change goes through here so no adventure
    /// ever hard-cuts, and so every in-flight tween is cancelled before the objects it targets
    /// are destroyed.
    /// </summary>
    [DisallowMultipleComponent]
    public class SceneFlow : MonoBehaviour
    {
        public static SceneFlow Instance { get; private set; }

        [SerializeField] private CanvasGroup fadeOverlay;
        [SerializeField] private float fadeSeconds = 0.45f;

        public bool IsTransitioning { get; private set; }

        /// <summary>Data handed to the Results scene, so it needs no singleton of its own.</summary>
        public static SessionResult PendingResult;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            UnityEngine.Object.DontDestroyOnLoad(gameObject);
            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 0f;
                fadeOverlay.blocksRaycasts = false;
            }
        }

        public void Go(string sceneName, Action onLoaded = null)
        {
            if (IsTransitioning) return;
            StartCoroutine(Transition(sceneName, onLoaded));
        }

        private IEnumerator Transition(string sceneName, Action onLoaded)
        {
            IsTransitioning = true;

            if (fadeOverlay != null)
            {
                fadeOverlay.blocksRaycasts = true;
                yield return FadeTo(1f);
            }

            // Nothing may keep animating an object that is about to be destroyed.
            Tween.CancelAll();
            SaveSystem.Save();

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            if (op != null)
            {
                while (!op.isDone) yield return null;
            }
            else
            {
                SceneManager.LoadScene(sceneName);
                yield return null;
            }

            if (onLoaded != null) onLoaded();

            if (fadeOverlay != null)
            {
                yield return FadeTo(0f);
                fadeOverlay.blocksRaycasts = false;
            }

            IsTransitioning = false;
        }

        private IEnumerator FadeTo(float target)
        {
            if (fadeOverlay == null) yield break;
            float from = fadeOverlay.alpha;
            float t = 0f;
            while (t < fadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Lerp(from, target, Mathf.Clamp01(t / fadeSeconds));
                yield return null;
            }
            fadeOverlay.alpha = target;
        }
    }

    /// <summary>What one finished session produced, for the recap frame.</summary>
    [Serializable]
    public class SessionResult
    {
        public string adventureSaveKey = "numberGarden";
        public string adventureNameLocKey = "district.numbergarden";
        public int roundsCompleted;
        public int independentCorrect;
        public int starsRestored;
        public int growthStageBefore;
        public int growthStageAfter;

        /// <summary>Concept keys practised this session, for the picture-frame recap.</summary>
        public string[] practisedConceptIds = new string[0];
    }
}
