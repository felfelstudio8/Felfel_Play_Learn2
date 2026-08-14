using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using Felfel.Core;

namespace Felfel.Audio
{
    public enum Sfx
    {
        ButtonPress, GateOpen, ShapeSnap, StarSave, CountTick, GardenGrow, Celebrate, SoftNudge
    }

    /// <summary>
    /// One place for music, SFX and voice. Volumes route through an AudioMixer so the parent
    /// sliders apply live.
    ///
    /// Banned by the product contract and therefore absent by construction: harsh buzzers,
    /// alarms, and any "wrong answer" sting. There is no incorrect-answer sound in the Sfx enum,
    /// so no scene can accidentally play one.
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioService : MonoBehaviour
    {
        public static AudioService Instance { get; private set; }

        [Header("Mixer")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup voiceGroup;

        [Header("Sources")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Content")]
        [SerializeField] private AudioBank bank;
        [SerializeField] private List<SfxEntry> sfxClips = new List<SfxEntry>();

        [System.Serializable]
        public class SfxEntry { public Sfx id; public AudioClip clip; }

        public AudioBank Bank { get { return bank; } }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (bank != null) bank.BuildIndex();
        }

        private void OnEnable() { Settings.Changed += ApplyVolumes; ApplyVolumes(); }
        private void OnDisable() { Settings.Changed -= ApplyVolumes; }

        /// <summary>
        /// Slider 0..1 to mixer decibels. Linear sliders sound wrong to the ear, so this maps
        /// through log10; 0 is routed to silence rather than -infinity arithmetic.
        /// </summary>
        private static float ToDecibels(float linear01)
        {
            if (linear01 <= 0.0001f) return -80f;
            return Mathf.Log10(Mathf.Clamp01(linear01)) * 20f;
        }

        public void ApplyVolumes()
        {
            if (mixer == null) return;
            SettingsData s = SaveSystem.Data.settings;
            mixer.SetFloat("MusicVolume", ToDecibels(s.musicVol));
            mixer.SetFloat("SfxVolume", ToDecibels(s.sfxVol));
            mixer.SetFloat("VoiceVolume", ToDecibels(s.voiceVol));
        }

        // ------------------------------------------------------------------ music
        public void PlayMusic(AudioClip loop, float fadeSeconds = 1.2f)
        {
            if (musicSource == null) return;
            if (musicSource.clip == loop && musicSource.isPlaying) return;

            if (loop == null) { FadeOutMusic(fadeSeconds); return; }

            float target = 1f;
            if (!musicSource.isPlaying)
            {
                musicSource.clip = loop;
                musicSource.loop = true;
                musicSource.volume = 0f;
                musicSource.Play();
                Tween.Play(fadeSeconds, t => { if (musicSource != null) musicSource.volume = t * target; });
            }
            else
            {
                float from = musicSource.volume;
                Tween.Play(fadeSeconds * 0.5f, t =>
                {
                    if (musicSource != null) musicSource.volume = Mathf.LerpUnclamped(from, 0f, t);
                }, EaseType.OutQuad, 0f, () =>
                {
                    if (musicSource == null) return;
                    musicSource.clip = loop;
                    musicSource.Play();
                    Tween.Play(fadeSeconds * 0.5f, t2 => { if (musicSource != null) musicSource.volume = t2 * target; });
                });
            }
        }

        public void FadeOutMusic(float seconds = 0.8f)
        {
            if (musicSource == null || !musicSource.isPlaying) return;
            float from = musicSource.volume;
            Tween.Play(seconds, t =>
            {
                if (musicSource != null) musicSource.volume = Mathf.LerpUnclamped(from, 0f, t);
            }, EaseType.OutQuad, 0f, () => { if (musicSource != null) musicSource.Stop(); });
        }

        // -------------------------------------------------------------------- sfx
        public void PlaySfx(Sfx id, float volumeScale = 1f)
        {
            if (sfxSource == null) return;
            for (int i = 0; i < sfxClips.Count; i++)
            {
                if (sfxClips[i] != null && sfxClips[i].id == id && sfxClips[i].clip != null)
                {
                    sfxSource.PlayOneShot(sfxClips[i].clip, volumeScale);
                    return;
                }
            }
            // No clip authored yet. Silence is the correct behaviour - never substitute a
            // different sound, and never log an error into a child-facing session.
        }

        // ------------------------------------------------------------------ voice
        /// <summary>
        /// Play a voice slot if a real clip exists, and return how long the caller should hold
        /// this beat either way. That is what keeps pacing identical whether or not the line has
        /// been recorded yet.
        /// </summary>
        public float PlayVoice(string slotId)
        {
            if (bank == null || string.IsNullOrEmpty(slotId)) return 0f;
            VoiceSlot slot = bank.Get(slotId);
            if (slot == null)
            {
                Debug.LogWarning("[Felfel] Voice slot not found: " + slotId);
                return 1.4f;
            }

            if (slot.HasPlayableClip && voiceSource != null)
            {
                voiceSource.Stop();
                voiceSource.clip = slot.clip;
                voiceSource.Play();
            }
            return slot.PacingSeconds;
        }

        public void StopVoice()
        {
            if (voiceSource != null) voiceSource.Stop();
        }
    }
}
