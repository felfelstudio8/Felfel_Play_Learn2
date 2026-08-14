using System.Collections;
using System.Text;
using UnityEngine;
using Felfel.Core;
using Felfel.Input;
using Felfel.Audio;
using Felfel.Data;
using Felfel.Localization;
using Felfel.Modules.Shared;
using Felfel.Modules.StarGoal;

namespace Felfel.World
{
    /// <summary>
    /// Turns a tap on the Home World into either a district entry or the sunflower Play button.
    /// Kept separate from WorldMapController so the map logic stays free of input plumbing.
    /// </summary>
    [RequireComponent(typeof(WorldMapController))]
    public class MapTapRouter : MonoBehaviour
    {
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Transform playButton;

        private WorldMapController _map;

        private void Awake()
        {
            _map = GetComponent<WorldMapController>();
            if (worldCamera == null) worldCamera = Camera.main;
            if (playButton == null)
            {
                GameObject go = GameObject.Find("PlayButton_Sunflower");
                if (go != null) playButton = go.transform;
            }
        }

        private void Update()
        {
            Vector2 screen;
            if (!TryGetTap(out screen)) return;
            if (worldCamera == null) worldCamera = Camera.main;
            if (worldCamera == null) return;

            Vector3 w = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0f));
            Vector2 p = new Vector2(w.x, w.y);

            Collider2D hit = Physics2D.OverlapPoint(p);
            if (hit == null) return;

            if (playButton != null && hit.transform == playButton)
            {
                Tween.Punch(playButton, 0.14f, 0.26f);
                _map.PlayTodaysAdventure();
                return;
            }

            DistrictMarker marker = hit.GetComponent<DistrictMarker>();
            if (marker != null) marker.Tap();
        }

        private static bool TryGetTap(out Vector2 screenPoint)
        {
            screenPoint = Vector2.zero;
            if (UnityEngine.Input.touchCount > 0)
            {
                for (int i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    Touch t = UnityEngine.Input.GetTouch(i);
                    if (t.phase == TouchPhase.Ended) { screenPoint = t.position; return true; }
                }
                return false;
            }
            if (UnityEngine.Input.GetMouseButtonUp(0))
            {
                Vector3 m = UnityEngine.Input.mousePosition;
                screenPoint = new Vector2(m.x, m.y);
                return true;
            }
            return false;
        }
    }

    /// <summary>Starts the Star Goal session and records its participation-based result.</summary>
    [RequireComponent(typeof(StarGoalController))]
    public class StarGoalSessionRunner : MonoBehaviour
    {
        private StarGoalController _controller;

        private void Start()
        {
            _controller = GetComponent<StarGoalController>();
            _controller.SessionFinished += OnFinished;

            ChoiceInputRouter router = FindObjectOfType<ChoiceInputRouter>();
            if (router != null)
            {
                TouchChoiceInput touch = router.GetComponent<TouchChoiceInput>();
                MockChoiceInput mock = router.GetComponent<MockChoiceInput>();
                if (touch != null) router.Register(touch);
                if (mock != null) router.Register(mock);
            }

            if (AudioService.Instance != null) AudioService.Instance.PlayVoice("sg.start");
            if (RestNudge.Instance != null) RestNudge.Instance.BeginPlay();
            _controller.BeginSession(TodaysAdventure.SecondsFor(AdventureId.StarGoal, 0f));
        }

        private void OnFinished(int starsRestored)
        {
            int before = SaveSystem.Data.gardenGrowthStage;
            Progression.CompleteStarGoalSession(starsRestored);

            SceneFlow.PendingResult = new SessionResult
            {
                adventureSaveKey = "starGoal",
                adventureNameLocKey = "district.stargoal",
                roundsCompleted = _controller.BallsFaced,
                independentCorrect = 0,      // Star Goal is participation-based by contract
                starsRestored = starsRestored,
                growthStageBefore = before,
                growthStageAfter = SaveSystem.Data.gardenGrowthStage,
            };

            if (RestNudge.Instance != null) RestNudge.Instance.EndPlay();
            string next = TodaysAdventure.IsActive ? TodaysAdventure.Advance() : null;
            string target = string.IsNullOrEmpty(next) ? SceneNames.Results : next;
            if (SceneFlow.Instance != null) SceneFlow.Instance.Go(target);
        }

        private void OnDestroy()
        {
            if (_controller != null) _controller.SessionFinished -= OnFinished;
        }
    }

    /// <summary>
    /// The 3-5 second recap. Felfel holds up a small picture frame showing what was practised
    /// and how the garden changed, then two large buttons: play again, or home.
    ///
    /// Deliberately absent: any score, percentage, star rating, "you got 6 of 8", or comparison
    /// with a previous session. The recap describes what happened, never how well.
    /// </summary>
    public class ResultsController : MonoBehaviour
    {
        [SerializeField] private CharacterRig felfel;
        [SerializeField] private Transform frame;
        [SerializeField] private ArabicText recapText;
        [SerializeField] private WonderSeed seed;
        [SerializeField] private BoxCollider2D replayButton;
        [SerializeField] private BoxCollider2D homeButton;
        [SerializeField] private Camera worldCamera;

        private SessionResult _result;
        private bool _interactive;

        private void Start()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            _result = SceneFlow.PendingResult ?? new SessionResult();
            StartCoroutine(PlayRecap());
        }

        private IEnumerator PlayRecap()
        {
            if (seed != null) seed.ShowStage(_result.growthStageBefore, false);

            if (frame != null)
            {
                Vector3 s = frame.localScale;
                frame.localScale = s * 0.2f;
                Tween.Scale(frame, s, 0.55f, EaseType.OutBack);
            }
            if (felfel != null) felfel.SetPose("hold_frame");
            if (recapText != null) recapText.SetLiteral(BuildRecapLine());

            if (AudioService.Instance != null) AudioService.Instance.PlayVoice("recap.summary");
            yield return new WaitForSeconds(1.4f);

            // The garden grows, always - this is the reason to come back, and it cannot be missed.
            if (seed != null && _result.growthStageAfter != _result.growthStageBefore)
                yield return seed.GrowTo(_result.growthStageAfter);

            if (felfel != null) yield return felfel.Celebrate(0.9f);
            _interactive = true;
        }

        /// <summary>
        /// "Today we practised ..." plus what changed in the garden. Numbers use Arabic-Indic
        /// digits; nothing here is a score.
        /// </summary>
        private string BuildRecapLine()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Loc.GetRaw("recap.practised"));

            if (_result.practisedConceptIds != null && _result.practisedConceptIds.Length > 0)
            {
                sb.Append(" ");
                sb.Append(Loc.GetRaw(_result.adventureNameLocKey));
            }
            else if (_result.starsRestored > 0)
            {
                sb.Append(" ");
                sb.Append(Loc.GetRaw("district.stargoal"));
            }

            sb.Append("\n");
            sb.Append(Loc.GetRaw("recap.garden_grew"));
            return sb.ToString();
        }

        private void Update()
        {
            if (!_interactive) return;

            Vector2 screen;
            if (!TryGetTap(out screen)) return;
            if (worldCamera == null) worldCamera = Camera.main;
            if (worldCamera == null) return;

            Vector3 w = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0f));
            Vector3 p = new Vector3(w.x, w.y, 0f);

            if (replayButton != null && replayButton.bounds.Contains(new Vector3(p.x, p.y, replayButton.bounds.center.z)))
            {
                _interactive = false;
                if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.ButtonPress);
                Tween.Punch(replayButton.transform, 0.14f, 0.24f);
                string scene = SceneForResult();
                if (SceneFlow.Instance != null) SceneFlow.Instance.Go(scene);
                return;
            }

            if (homeButton != null && homeButton.bounds.Contains(new Vector3(p.x, p.y, homeButton.bounds.center.z)))
            {
                _interactive = false;
                if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.ButtonPress);
                Tween.Punch(homeButton.transform, 0.14f, 0.24f);
                TodaysAdventure.Clear();
                if (SceneFlow.Instance != null) SceneFlow.Instance.Go(SceneNames.HomeWorld);
            }
        }

        private string SceneForResult()
        {
            switch (_result.adventureSaveKey)
            {
                case "shapeHouse": return SceneNames.ShapeHouse;
                case "starGoal": return SceneNames.StarGoal;
                default: return SceneNames.NumberGarden;
            }
        }

        private static bool TryGetTap(out Vector2 screenPoint)
        {
            screenPoint = Vector2.zero;
            if (UnityEngine.Input.touchCount > 0)
            {
                for (int i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    Touch t = UnityEngine.Input.GetTouch(i);
                    if (t.phase == TouchPhase.Ended) { screenPoint = t.position; return true; }
                }
                return false;
            }
            if (UnityEngine.Input.GetMouseButtonUp(0))
            {
                Vector3 m = UnityEngine.Input.mousePosition;
                screenPoint = new Vector2(m.x, m.y);
                return true;
            }
            return false;
        }
    }
}
