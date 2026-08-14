using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Felfel.Core;
using Felfel.Input;
using Felfel.Audio;
using Felfel.Data;
using Felfel.World;

namespace Felfel.Modules.Shared
{
    /// <summary>
    /// Drives one adventure session end to end: pick the band's rounds, run the shared engine,
    /// record progression, and hand a SessionResult to the recap scene.
    ///
    /// Number Garden and Shape House both use this class unchanged; only the skin differs. That
    /// is what keeps the two adventures identical in pacing, repair behaviour and fairness.
    /// </summary>
    public class AdventureController : MonoBehaviour
    {
        [SerializeField] private AdventureDefinition definition;
        [SerializeField] private TwoChoiceRound engine;
        [SerializeField] private ChoiceInputRouter input;
        [SerializeField] private TouchChoiceInput touch;
        [SerializeField] private MockChoiceInput mock;

        [Header("Skin (exactly one is assigned per scene)")]
        [SerializeField] private MonoBehaviour skinBehaviour;

        private IRoundSkin _skin;
        private readonly List<string> _practised = new List<string>();

        private void Start()
        {
            _skin = skinBehaviour as IRoundSkin;
            if (_skin == null)
            {
                Debug.LogError("[Felfel] AdventureController has no IRoundSkin assigned.");
                return;
            }

            // Touch first: it is the primary method, not a fallback.
            if (input != null)
            {
                if (touch != null) input.Register(touch);
                if (mock != null) input.Register(mock);
                input.Enabled = false;
            }

            Band band = Progression.BandFor(definition.id);
            AdventureProgress progress = Progression.ProgressFor(definition.id);
            ConceptRecorder.Active = new ConceptRecorder(progress);

            BuildSession(band, TodaysAdventure.RoundsFor(definition.id, definition.roundsPerSession));

            if (AudioService.Instance != null && definition.musicLoop != null)
                AudioService.Instance.PlayMusic(definition.musicLoop);

            engine.Bind(_skin, input);
            engine.RoundFinished += OnRoundFinished;
            engine.SessionFinished += OnSessionFinished;
            if (RestNudge.Instance != null) RestNudge.Instance.BeginPlay();

            // A Today's Little Adventure segment is shorter than a full session.
            engine.BeginSession(TodaysAdventure.RoundsFor(definition.id, definition.roundsPerSession));
        }

        private void BuildSession(Band band, int roundCount)
        {
            NumberGarden.NumberGardenSkin ng = skinBehaviour as NumberGarden.NumberGardenSkin;
            if (ng != null)
            {
                List<NumberRound> rounds = RoundSelector.BuildNumberSession(
                    definition.NumberBankFor(band), roundCount);
                ng.Init(rounds, engine);
                return;
            }

            ShapeHouse.ShapeHouseSkin sh = skinBehaviour as ShapeHouse.ShapeHouseSkin;
            if (sh != null)
            {
                List<ShapeRound> rounds = RoundSelector.BuildShapeSession(
                    definition.ShapeBankFor(band), roundCount);
                sh.Init(rounds, engine);
            }
        }

        private void OnRoundFinished(int roundIndex, bool independent)
        {
            string concept = _skin.CurrentConceptId;
            if (!string.IsNullOrEmpty(concept) && !_practised.Contains(concept)) _practised.Add(concept);
        }

        private void OnSessionFinished()
        {
            int before = SaveSystem.Data.gardenGrowthStage;
            int after = Progression.CompleteSession(definition.id, engine.Participations, engine.IndependentCorrect);

            SceneFlow.PendingResult = new SessionResult
            {
                adventureSaveKey = AdventureIds.SaveKey(definition.id),
                adventureNameLocKey = definition.displayNameArKey,
                roundsCompleted = engine.Participations,
                independentCorrect = engine.IndependentCorrect,
                growthStageBefore = before,
                growthStageAfter = after,
                practisedConceptIds = _practised.ToArray(),
            };

            ConceptRecorder.Active = null;
            if (RestNudge.Instance != null) RestNudge.Instance.EndPlay();

            // Mid-path segments continue straight into the next one; the recap runs once, at
            // the end of the whole path, so a five-minute path is one calm arc not three.
            string next = TodaysAdventure.IsActive ? TodaysAdventure.Advance() : null;
            string target = string.IsNullOrEmpty(next) ? SceneNames.Results : next;
            if (SceneFlow.Instance != null) SceneFlow.Instance.Go(target);
        }

        private void OnDestroy()
        {
            if (engine == null) return;
            engine.RoundFinished -= OnRoundFinished;
            engine.SessionFinished -= OnSessionFinished;
        }
    }
}
