using System;
using System.Collections.Generic;
using UnityEngine;

namespace Felfel.Audio
{
    /// <summary>
    /// Honesty state of a voice line. This field IS the source of truth for the final report:
    /// the build never claims human Arabic recordings exist when the bank says Missing.
    /// </summary>
    public enum RecordingStatus
    {
        /// <summary>No audio. The animated/pictorial instruction must carry the moment alone.</summary>
        Missing = 0,
        /// <summary>Temporary audio that must not ship as final educational audio.</summary>
        Interim = 1,
        /// <summary>A real human Arabic recording.</summary>
        HumanFinal = 2,
    }

    [Serializable]
    public class VoiceSlot
    {
        public string slotId;

        [TextArea(1, 3)]
        [Tooltip("Arabic script for the line. Instructional copy stays in simplified فصحى.")]
        public string arabicScript;

        [TextArea(1, 2)]
        [Tooltip("Delivery note for the voice artist: pace, warmth, emphasis.")]
        public string deliveryNote;

        [Tooltip("How long the animated instruction should hold when no clip exists, in milliseconds.")]
        public int fallbackDurationMs = 1800;

        public RecordingStatus status = RecordingStatus.Missing;
        public AudioClip clip;

        public bool HasPlayableClip { get { return clip != null && status != RecordingStatus.Missing; } }

        /// <summary>Seconds the caller should wait, whether or not a clip exists.</summary>
        public float PacingSeconds
        {
            get { return HasPlayableClip ? Mathf.Max(0.1f, clip.length) : fallbackDurationMs / 1000f; }
        }
    }

    /// <summary>
    /// Named voice slots for every child-facing prompt and response.
    ///
    /// A missing clip is a supported state, not a bug: the round engine uses PacingSeconds so
    /// the animation still holds for the right beat, and the instruction stays understandable
    /// from Felfel's action and the world reaction alone.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioBank", menuName = "Felfel/Audio Bank", order = 20)]
    public class AudioBank : ScriptableObject
    {
        public List<VoiceSlot> slots = new List<VoiceSlot>();

        private Dictionary<string, VoiceSlot> _index;

        public void BuildIndex()
        {
            _index = new Dictionary<string, VoiceSlot>(slots.Count);
            for (int i = 0; i < slots.Count; i++)
            {
                VoiceSlot s = slots[i];
                if (s == null || string.IsNullOrEmpty(s.slotId)) continue;
                _index[s.slotId] = s;
            }
        }

        public VoiceSlot Get(string slotId)
        {
            if (_index == null) BuildIndex();
            VoiceSlot s;
            return _index.TryGetValue(slotId, out s) ? s : null;
        }

        public bool Has(string slotId)
        {
            if (_index == null) BuildIndex();
            return _index.ContainsKey(slotId);
        }

        /// <summary>Counts by status, for the honest summary in the final report.</summary>
        public void CountByStatus(out int missing, out int interim, out int human)
        {
            missing = interim = human = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                switch (slots[i].status)
                {
                    case RecordingStatus.HumanFinal: human++; break;
                    case RecordingStatus.Interim: interim++; break;
                    default: missing++; break;
                }
            }
        }
    }
}
