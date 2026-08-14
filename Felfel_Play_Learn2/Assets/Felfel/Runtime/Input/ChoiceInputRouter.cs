using System;
using System.Collections.Generic;
using UnityEngine;

namespace Felfel.Input
{
    /// <summary>
    /// Fans several providers into the single IChoiceInput an adventure consumes.
    ///
    /// Touch is a first-class method, never a fallback: it is registered first and is always
    /// ready. The mock provider adds mouse and arrow keys for Editor work; its hints never
    /// appear in child UI. A movement provider, if one is ever added, joins the same list and
    /// needs no change to any adventure.
    /// </summary>
    [DisallowMultipleComponent]
    public class ChoiceInputRouter : MonoBehaviour, IChoiceInput
    {
        public event Action<ChoiceSide> ChoiceMade;

        private readonly List<IChoiceInput> _providers = new List<IChoiceInput>();
        private bool _enabled;

        /// <summary>Blocks repeat answers inside one round while the resolve animation plays.</summary>
        private float _lockUntil;

        [SerializeField] private float retriggerLockSeconds = 0.35f;

        public string ProviderId
        {
            get
            {
                if (_providers.Count == 0) return "none";
                string s = "";
                for (int i = 0; i < _providers.Count; i++)
                    s += (i > 0 ? "+" : "") + _providers[i].ProviderId;
                return s;
            }
        }

        public bool IsReady
        {
            get
            {
                for (int i = 0; i < _providers.Count; i++)
                    if (_providers[i].IsReady) return true;
                return false;
            }
        }

        public bool Enabled
        {
            get { return _enabled; }
            set
            {
                _enabled = value;
                for (int i = 0; i < _providers.Count; i++) _providers[i].Enabled = value;
                if (value) _lockUntil = 0f;
            }
        }

        public void Register(IChoiceInput provider)
        {
            if (provider == null || _providers.Contains(provider)) return;
            _providers.Add(provider);
            provider.Enabled = _enabled;
            provider.ChoiceMade += OnProviderChoice;
        }

        public void Unregister(IChoiceInput provider)
        {
            if (provider == null || !_providers.Remove(provider)) return;
            provider.ChoiceMade -= OnProviderChoice;
        }

        private void OnProviderChoice(ChoiceSide side)
        {
            if (!_enabled || side == ChoiceSide.None) return;
            if (Time.unscaledTime < _lockUntil) return;

            _lockUntil = Time.unscaledTime + retriggerLockSeconds;
            if (ChoiceMade != null) ChoiceMade(side);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _providers.Count; i++)
                _providers[i].ChoiceMade -= OnProviderChoice;
            _providers.Clear();
        }
    }
}
