using System;
using UnityEngine;
using Felfel.Localization;

namespace Felfel.Core
{
    /// <summary>
    /// Press-and-hold, then a small randomized sum. Protects settings, privacy text and reset.
    ///
    /// Design notes that matter more than the code:
    ///  - The hold is the first barrier because a four-year-old will not sustain a deliberate
    ///    2.5 s press by accident.
    ///  - The arithmetic is presented in Arabic-Indic digits as written words plus numerals, and
    ///    the answer is chosen from options, so a parent is never typing on a child's device.
    ///  - Failing the gate is silent and returns to play. There is no lockout, no error sound and
    ///    no "wrong" message, because a child will end up here and must not be told off.
    ///  - Nothing external, purchasable, or linkable exists anywhere behind it in this build.
    /// </summary>
    public class ParentGate : MonoBehaviour
    {
        [SerializeField] private float holdSeconds = 2.5f;

        public event Action Passed;
        public event Action Dismissed;

        /// <summary>Fires each frame during the hold with 0..1 progress, to drive a fill ring.</summary>
        public event Action<float> HoldProgress;

        private float _holdTimer;
        private bool _holding;

        private int _answer;
        private int[] _options = new int[3];

        public int QuestionLeft { get; private set; }
        public int QuestionRight { get; private set; }
        public int[] Options { get { return _options; } }

        /// <summary>The question rendered with Arabic-Indic digits, e.g. "٣ + ٤".</summary>
        public string QuestionText
        {
            get { return Loc.Number(QuestionLeft) + " + " + Loc.Number(QuestionRight); }
        }

        public void BeginHold()
        {
            _holding = true;
            _holdTimer = 0f;
        }

        public void CancelHold()
        {
            _holding = false;
            _holdTimer = 0f;
            if (HoldProgress != null) HoldProgress(0f);
        }

        private void Update()
        {
            if (!_holding) return;
            _holdTimer += Time.unscaledDeltaTime;
            if (HoldProgress != null) HoldProgress(Mathf.Clamp01(_holdTimer / holdSeconds));

            if (_holdTimer >= holdSeconds)
            {
                _holding = false;
                GenerateQuestion();
                if (Passed != null) Passed();   // hold cleared; the view now shows the sum
            }
        }

        /// <summary>
        /// A sum a literate adult answers instantly and a young child does not. Deliberately
        /// small numbers: this is a speed bump, not a security control.
        /// </summary>
        public void GenerateQuestion()
        {
            QuestionLeft = UnityEngine.Random.Range(3, 10);
            QuestionRight = UnityEngine.Random.Range(3, 10);
            _answer = QuestionLeft + QuestionRight;

            int slot = UnityEngine.Random.Range(0, 3);
            for (int i = 0; i < 3; i++)
            {
                if (i == slot) { _options[i] = _answer; continue; }
                int wrong;
                int guard = 0;
                do
                {
                    wrong = _answer + UnityEngine.Random.Range(-4, 5);
                    guard++;
                } while ((wrong == _answer || wrong < 2 || Contains(_options, wrong, i)) && guard < 20);
                _options[i] = wrong;
            }
        }

        private static bool Contains(int[] arr, int v, int upTo)
        {
            for (int i = 0; i < upTo; i++) if (arr[i] == v) return true;
            return false;
        }

        /// <summary>Returns true when the chosen option is the answer. A miss simply dismisses.</summary>
        public bool Answer(int chosen)
        {
            if (chosen == _answer) return true;
            if (Dismissed != null) Dismissed();
            return false;
        }
    }
}
