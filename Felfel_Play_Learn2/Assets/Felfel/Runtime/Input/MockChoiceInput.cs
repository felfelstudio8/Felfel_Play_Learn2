using System;
using UnityEngine;

namespace Felfel.Input
{
    /// <summary>
    /// Keyboard answering for Editor and desktop work: left/right arrows, or A/D.
    ///
    /// This exists so the whole slice can be played without a touchscreen. It deliberately draws
    /// NOTHING - no on-screen key hints, no "mock mode" banner, no developer label. The product
    /// contract bans technical UI from any child-facing screen, and this component is the most
    /// likely place for such a label to creep in, so the ban is enforced here by having no view
    /// at all.
    /// </summary>
    [DisallowMultipleComponent]
    public class MockChoiceInput : MonoBehaviour, IChoiceInput
    {
        public event Action<ChoiceSide> ChoiceMade;

        public string ProviderId { get { return "mock-keyboard"; } }
        public bool IsReady { get { return true; } }
        public bool Enabled { get; set; }

        private void Update()
        {
            if (!Enabled) return;

            if (UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow) || UnityEngine.Input.GetKeyDown(KeyCode.A))
                Raise(ChoiceSide.Left);
            else if (UnityEngine.Input.GetKeyDown(KeyCode.RightArrow) || UnityEngine.Input.GetKeyDown(KeyCode.D))
                Raise(ChoiceSide.Right);
        }

        private void Raise(ChoiceSide side)
        {
            if (ChoiceMade != null) ChoiceMade(side);
        }
    }
}
