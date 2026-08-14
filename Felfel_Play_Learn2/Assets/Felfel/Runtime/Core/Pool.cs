using System.Collections.Generic;
using UnityEngine;

namespace Felfel.Core
{
    /// <summary>
    /// Component pool. Rounds reuse ladybugs, stars, petals and choice targets instead of
    /// calling Instantiate/Destroy, which is what keeps the per-round allocation count at zero
    /// and the frame time flat on a mid-range Android device.
    /// </summary>
    public class Pool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Stack<T> _idle;
        private readonly List<T> _live = new List<T>();

        public Pool(T prefab, Transform parent, int prewarm = 0)
        {
            _prefab = prefab;
            _parent = parent;
            _idle = new Stack<T>(Mathf.Max(4, prewarm));
            for (int i = 0; i < prewarm; i++)
            {
                T inst = Create();
                inst.gameObject.SetActive(false);
                _idle.Push(inst);
            }
        }

        public IReadOnlyList<T> Live { get { return _live; } }

        private T Create()
        {
            T inst = Object.Instantiate(_prefab, _parent);
            return inst;
        }

        public T Get()
        {
            T inst = _idle.Count > 0 ? _idle.Pop() : Create();
            inst.gameObject.SetActive(true);
            _live.Add(inst);
            return inst;
        }

        public void Release(T inst)
        {
            if (inst == null) return;
            if (!_live.Remove(inst)) return;
            inst.gameObject.SetActive(false);
            inst.transform.SetParent(_parent, false);
            _idle.Push(inst);
        }

        /// <summary>Return everything to the pool. Called between rounds.</summary>
        public void ReleaseAll()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                T inst = _live[i];
                if (inst == null) continue;
                inst.gameObject.SetActive(false);
                inst.transform.SetParent(_parent, false);
                _idle.Push(inst);
            }
            _live.Clear();
        }
    }
}
