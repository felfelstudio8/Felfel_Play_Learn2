using System;
using UnityEngine;

namespace Felfel.Input
{
    /// <summary>
    /// Direct tap on the world-space choice target. This is the primary way the game is played.
    ///
    /// A tap resolves against the target's own collider rather than a screen half, so the child
    /// must actually touch the gate/window/save-pad - the choice is a place in the world, not an
    /// invisible rectangle. Targets register themselves, so the same component works in every
    /// adventure.
    /// </summary>
    [DisallowMultipleComponent]
    public class TouchChoiceInput : MonoBehaviour, IChoiceInput
    {
        public event Action<ChoiceSide> ChoiceMade;

        public string ProviderId { get { return "touch"; } }
        public bool IsReady { get { return true; } }
        public bool Enabled { get; set; }

        [SerializeField] private Camera worldCamera;
        [SerializeField] private LayerMask choiceLayers = default(LayerMask);

        private Collider2D _leftTarget, _rightTarget;

        public void Bind(Collider2D left, Collider2D right)
        {
            _leftTarget = left;
            _rightTarget = right;
        }

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
        }

        private void Update()
        {
            if (!Enabled) return;
            Vector2 screenPoint;
            if (!TryGetTap(out screenPoint)) return;

            if (worldCamera == null) worldCamera = Camera.main;
            if (worldCamera == null) return;

            Vector3 world = worldCamera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, 0f));
            Vector2 p = new Vector2(world.x, world.y);

            ChoiceSide side = Resolve(p);
            if (side != ChoiceSide.None && ChoiceMade != null) ChoiceMade(side);
        }

        private ChoiceSide Resolve(Vector2 worldPoint)
        {
            // Explicit targets win: the child must hit the actual object.
            if (_leftTarget != null && _leftTarget.bounds.Contains(new Vector3(worldPoint.x, worldPoint.y, _leftTarget.bounds.center.z)))
                return ChoiceSide.Left;
            if (_rightTarget != null && _rightTarget.bounds.Contains(new Vector3(worldPoint.x, worldPoint.y, _rightTarget.bounds.center.z)))
                return ChoiceSide.Right;

            Collider2D hit = Physics2D.OverlapPoint(worldPoint, choiceLayers);
            if (hit == null) return ChoiceSide.None;

            ChoiceTargetTag tag = hit.GetComponent<ChoiceTargetTag>();
            return tag != null ? tag.Side : ChoiceSide.None;
        }

        /// <summary>True on the frame a tap or click is released, which is where children expect it.</summary>
        private bool TryGetTap(out Vector2 screenPoint)
        {
            screenPoint = Vector2.zero;

            if (UnityEngine.Input.touchCount > 0)
            {
                for (int i = 0; i < UnityEngine.Input.touchCount; i++)
                {
                    Touch t = UnityEngine.Input.GetTouch(i);
                    if (t.phase == TouchPhase.Ended)
                    {
                        screenPoint = t.position;
                        return true;
                    }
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

    /// <summary>Marks a collider as one side's answer target.</summary>
    public class ChoiceTargetTag : MonoBehaviour
    {
        [SerializeField] private ChoiceSide side = ChoiceSide.None;
        public ChoiceSide Side { get { return side; } set { side = value; } }
    }
}
