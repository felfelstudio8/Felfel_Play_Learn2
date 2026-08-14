using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Felfel.Core;
using Felfel.Input;
using Felfel.Audio;
using Felfel.Data;

namespace Felfel.Modules.Shared
{
    public enum RoundPhase { Idle, Entrance, Prompt, AwaitChoice, Resolve, Repair, Transition, Complete }

    /// <summary>
    /// What a skin must provide. Number Garden and Shape House each implement this; neither
    /// contains any flow logic, so the two adventures cannot drift apart in feel.
    /// </summary>
    public interface IRoundSkin
    {
        /// <summary>Bring the scene in and place this round's content. Returns when it is settled.</summary>
        IEnumerator PlayEntrance(int roundIndex, int roundCount);

        /// <summary>Felfel acts out the objective. Returns the beat length to hold.</summary>
        IEnumerator PlayPrompt();

        /// <summary>Which side currently holds the correct answer.</summary>
        ChoiceSide CorrectSide { get; }

        /// <summary>Open/close the world targets for touching.</summary>
        void SetChoicesInteractive(bool interactive);

        /// <summary>The world transforms in response to a correct answer.</summary>
        IEnumerator PlayCorrect(ChoiceSide chosen);

        /// <summary>
        /// Demonstrate, highlight each target in turn, then reshuffle sides and offer the same
        /// concept again. No failure effect of any kind.
        /// </summary>
        IEnumerator PlayRepair(ChoiceSide chosen);

        /// <summary>Short outro before the next round.</summary>
        IEnumerator PlayTransition();

        /// <summary>Concept key for the practice summary.</summary>
        string CurrentConceptId { get; }
    }

    /// <summary>
    /// The single round state machine shared by every two-choice adventure:
    /// Entrance -> Prompt -> AwaitChoice -> Resolve(Correct | Repair) -> Transition.
    ///
    /// Two rules are enforced here rather than left to each skin, because they are the rules the
    /// product promise depends on:
    ///
    ///   1. A repaired answer is never recorded as independent. Repair counts toward
    ///      participation only, which is what keeps the band recommendation honest while making
    ///      a wrong answer completely safe for the child.
    ///   2. Input is closed except during AwaitChoice, so a child can never answer a question
    ///      that has not finished being asked, and cannot double-answer during a celebration.
    ///
    /// There is no timer, no life, no streak, and no failure branch. A round ends only when the
    /// child gets it right - after as many gentle repairs as they need.
    /// </summary>
    public class TwoChoiceRound : MonoBehaviour
    {
        public RoundPhase Phase { get; private set; }
        public int RoundIndex { get; private set; }
        public int RoundCount { get; private set; }

        /// <summary>Correct on the first try, with no repair. This is what informs the band.</summary>
        public int IndependentCorrect { get; private set; }

        /// <summary>Rounds finished at all. Every completed round counts, repaired or not.</summary>
        public int Participations { get; private set; }

        public event Action<int, bool> RoundFinished;   // (roundIndex, wasIndependent)
        public event Action SessionFinished;

        [SerializeField] private ChoiceInputRouter input;

        private IRoundSkin _skin;
        private bool _repairedThisRound;
        private ChoiceSide _pendingChoice = ChoiceSide.None;
        private bool _choiceReceived;

        /// <summary>
        /// Side history for the anti-pattern rule: never more than two consecutive correct
        /// answers on the same side. Skins ask this before they place content.
        /// </summary>
        private readonly List<ChoiceSide> _correctSideHistory = new List<ChoiceSide>(16);

        public void Bind(IRoundSkin skin, ChoiceInputRouter router)
        {
            _skin = skin;
            if (router != null) input = router;
        }

        /// <summary>
        /// The side the next round's correct answer must not be, if placing it there would make
        /// three in a row. Returns None when either side is allowed.
        /// </summary>
        public ChoiceSide ForbiddenCorrectSide()
        {
            int n = _correctSideHistory.Count;
            if (n < 2) return ChoiceSide.None;
            ChoiceSide a = _correctSideHistory[n - 1];
            ChoiceSide b = _correctSideHistory[n - 2];
            return (a == b && a != ChoiceSide.None) ? a : ChoiceSide.None;
        }

        public void BeginSession(int roundCount)
        {
            RoundCount = Mathf.Max(1, roundCount);
            RoundIndex = 0;
            IndependentCorrect = 0;
            Participations = 0;
            _correctSideHistory.Clear();
            StartCoroutine(RunSession());
        }

        private IEnumerator RunSession()
        {
            if (input != null) input.ChoiceMade += OnChoice;

            for (RoundIndex = 0; RoundIndex < RoundCount; RoundIndex++)
            {
                yield return RunRound();
            }

            Phase = RoundPhase.Complete;
            if (input != null)
            {
                input.Enabled = false;
                input.ChoiceMade -= OnChoice;
            }
            if (SessionFinished != null) SessionFinished();
        }

        private IEnumerator RunRound()
        {
            _repairedThisRound = false;

            Phase = RoundPhase.Entrance;
            SetInput(false);
            yield return _skin.PlayEntrance(RoundIndex, RoundCount);

            Phase = RoundPhase.Prompt;
            yield return _skin.PlayPrompt();

            // Loop until correct. There is deliberately no exit on a wrong answer.
            while (true)
            {
                Phase = RoundPhase.AwaitChoice;
                _choiceReceived = false;
                _pendingChoice = ChoiceSide.None;
                _skin.SetChoicesInteractive(true);
                SetInput(true);

                while (!_choiceReceived) yield return null;

                SetInput(false);
                _skin.SetChoicesInteractive(false);

                if (_pendingChoice == _skin.CorrectSide)
                {
                    Phase = RoundPhase.Resolve;
                    _correctSideHistory.Add(_skin.CorrectSide);
                    yield return _skin.PlayCorrect(_pendingChoice);
                    break;
                }

                // Not correct: teach, reshuffle, offer again. Nothing is lost, nothing is scored.
                Phase = RoundPhase.Repair;
                _repairedThisRound = true;
                yield return _skin.PlayRepair(_pendingChoice);
            }

            Participations++;
            if (!_repairedThisRound) IndependentCorrect++;
            RecordConcept(_skin.CurrentConceptId, !_repairedThisRound);

            if (RoundFinished != null) RoundFinished(RoundIndex, !_repairedThisRound);

            Phase = RoundPhase.Transition;
            yield return _skin.PlayTransition();
        }

        private void RecordConcept(string conceptId, bool independent)
        {
            if (string.IsNullOrEmpty(conceptId)) return;
            ConceptRecorder recorder = ConceptRecorder.Active;
            if (recorder != null) recorder.Record(conceptId, independent);
        }

        private void SetInput(bool enabled)
        {
            if (input != null) input.Enabled = enabled;
        }

        private void OnChoice(ChoiceSide side)
        {
            if (Phase != RoundPhase.AwaitChoice || _choiceReceived) return;
            _pendingChoice = side;
            _choiceReceived = true;
        }

        private void OnDisable()
        {
            if (input != null) input.ChoiceMade -= OnChoice;
        }
    }

    /// <summary>
    /// Routes concept results into the save file's practice summary for the current adventure.
    /// Set by whichever module controller is running.
    /// </summary>
    public class ConceptRecorder
    {
        public static ConceptRecorder Active;

        private readonly AdventureProgress _progress;

        public ConceptRecorder(AdventureProgress progress) { _progress = progress; }

        public void Record(string conceptId, bool independent)
        {
            if (_progress == null) return;
            ConceptSummary s = _progress.GetOrCreate(conceptId);
            s.seen++;
            if (independent) s.independent++; else s.repaired++;
            SaveSystem.MarkDirty();
        }
    }
}
