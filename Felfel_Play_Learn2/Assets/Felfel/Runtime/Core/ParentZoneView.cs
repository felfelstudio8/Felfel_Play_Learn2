using System.Collections;
using UnityEngine;
using Felfel.Audio;
using Felfel.Localization;

namespace Felfel.Core
{
    /// <summary>
    /// The parent zone: press-and-hold on a lock, answer a small sum, then reach settings,
    /// the privacy statement and reset.
    ///
    /// Everything a child must not reach lives behind this and nowhere else. In this build
    /// there is nothing external behind it at all - no purchase, no link, no account - because
    /// none exists in the product. Failing the gate is silent: it closes and returns to play,
    /// with no error sound and no message, because a child will end up here and must not be
    /// told off for it.
    /// </summary>
    public class ParentZoneView : MonoBehaviour
    {
        [Header("Gate")]
        [SerializeField] private ParentGate gate;
        [SerializeField] private BoxCollider2D lockButton;
        [SerializeField] private SpriteRenderer holdRing;
        [SerializeField] private GameObject questionPanel;
        [SerializeField] private ArabicText questionText;
        [SerializeField] private ArabicText[] optionTexts = new ArabicText[3];
        [SerializeField] private BoxCollider2D[] optionButtons = new BoxCollider2D[3];

        [Header("Settings panel")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private ArabicText privacyText;
        [SerializeField] private ArabicText recommendationText;
        [SerializeField] private BoxCollider2D closeButton;
        [SerializeField] private Camera worldCamera;

        private bool _unlocked;
        private bool _holding;

        private void Awake()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (gate == null) gate = GetComponent<ParentGate>();
            if (questionPanel != null) questionPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (gate == null) return;
            gate.Passed += OnHoldComplete;
            gate.HoldProgress += OnHoldProgress;
        }

        private void OnDisable()
        {
            if (gate == null) return;
            gate.Passed -= OnHoldComplete;
            gate.HoldProgress -= OnHoldProgress;
        }

        private void OnHoldProgress(float t)
        {
            if (holdRing == null) return;
            holdRing.gameObject.SetActive(t > 0.01f);
            holdRing.transform.localScale = Vector3.one * (0.6f + 0.5f * t);
            Color c = holdRing.color;
            c.a = t;
            holdRing.color = c;
        }

        /// <summary>The hold cleared. Now show the sum - the second barrier.</summary>
        private void OnHoldComplete()
        {
            if (holdRing != null) holdRing.gameObject.SetActive(false);
            if (questionPanel == null) return;

            questionPanel.SetActive(true);
            if (questionText != null) questionText.SetLiteral(gate.QuestionText);

            for (int i = 0; i < optionTexts.Length && i < gate.Options.Length; i++)
                if (optionTexts[i] != null) optionTexts[i].SetLiteral(Loc.Number(gate.Options[i]));
        }

        private void Update()
        {
            if (worldCamera == null) worldCamera = Camera.main;
            if (worldCamera == null) return;

            HandleHold();
            HandleTaps();
        }

        private void HandleHold()
        {
            if (_unlocked || lockButton == null) return;

            bool pressing = UnityEngine.Input.GetMouseButton(0) ||
                            (UnityEngine.Input.touchCount > 0 &&
                             UnityEngine.Input.GetTouch(0).phase != TouchPhase.Ended &&
                             UnityEngine.Input.GetTouch(0).phase != TouchPhase.Canceled);

            if (!pressing)
            {
                if (_holding) { _holding = false; gate.CancelHold(); }
                return;
            }

            Vector2 p = PointerWorld();
            bool onLock = lockButton.bounds.Contains(new Vector3(p.x, p.y, lockButton.bounds.center.z));

            if (onLock && !_holding) { _holding = true; gate.BeginHold(); }
            else if (!onLock && _holding) { _holding = false; gate.CancelHold(); }
        }

        private void HandleTaps()
        {
            Vector2 screen;
            if (!TryGetTap(out screen)) return;
            Vector2 p = PointerWorld(screen);

            if (questionPanel != null && questionPanel.activeSelf)
            {
                for (int i = 0; i < optionButtons.Length; i++)
                {
                    if (optionButtons[i] == null) continue;
                    if (!optionButtons[i].bounds.Contains(new Vector3(p.x, p.y, optionButtons[i].bounds.center.z))) continue;

                    if (gate.Answer(gate.Options[i])) Unlock();
                    else Close();          // silent: no error, no sound, no message
                    return;
                }
            }

            if (_unlocked && closeButton != null &&
                closeButton.bounds.Contains(new Vector3(p.x, p.y, closeButton.bounds.center.z)))
                Close();
        }

        private void Unlock()
        {
            _unlocked = true;
            if (questionPanel != null) questionPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            if (AudioService.Instance != null) AudioService.Instance.PlaySfx(Sfx.ButtonPress);

            if (privacyText != null) privacyText.LocKey = "parent.privacy";
            if (recommendationText != null)
                recommendationText.SetLiteral(Loc.GetRaw("parent.recommend") + ": " +
                                              Loc.GetRaw(RecommendationLocKey()));
        }

        private static string RecommendationLocKey()
        {
            switch (SaveSystem.Data.recommendedNext)
            {
                case "shapeHouse": return "district.shapehouse";
                case "starGoal": return "district.stargoal";
                default: return "district.numbergarden";
            }
        }

        public void Close()
        {
            _unlocked = false;
            _holding = false;
            if (gate != null) gate.CancelHold();
            if (questionPanel != null) questionPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (holdRing != null) holdRing.gameObject.SetActive(false);
        }

        // ------------------------------------------------------- settings, wired to sliders
        public void SetMusic(float v) { Settings.MusicVolume = v; }
        public void SetSfx(float v) { Settings.SfxVolume = v; }
        public void SetVoice(float v) { Settings.VoiceVolume = v; }
        public void SetHighContrast(bool v) { Settings.HighContrast = v; }

        /// <summary>Reset is behind the gate AND behind its own confirmation.</summary>
        public void RequestReset(bool confirmed)
        {
            if (!confirmed) return;
            SaveSystem.ResetAll();
            Close();
        }

        private Vector2 PointerWorld()
        {
            Vector3 m = UnityEngine.Input.touchCount > 0
                ? (Vector3)UnityEngine.Input.GetTouch(0).position
                : UnityEngine.Input.mousePosition;
            return PointerWorld(new Vector2(m.x, m.y));
        }

        private Vector2 PointerWorld(Vector2 screen)
        {
            Vector3 w = worldCamera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0f));
            return new Vector2(w.x, w.y);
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
