using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace LoseJack.Audio
{
    public enum VolumeChannel { Master, Bgm, Sfx }

    /// <summary>Sounds shared by every screen's buttons.</summary>
    public enum UISound { Hover, Click, Back }

    /// <summary>
    /// Plays music and sound effects, and keeps the Master / BGM / SFX volumes (saved between sessions).
    /// One instance lives across scenes. It is created on startup from the prefab at Resources/SoundManager,
    /// so every scene has it without placing it.
    /// In WebGL, music waits for the first click or key press (browsers block audio until then).
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        private const float Semitone = 1.0594631f; // 2^(1/12)

        public static SoundManager Instance { get; private set; }

        [Header("Volumes on first launch (before anything is saved)")]
        [SerializeField, Range(0f, 1f)] private float defaultMaster = 1f;
        [SerializeField, Range(0f, 1f)] private float defaultBgm = 0.7f;
        [SerializeField, Range(0f, 1f)] private float defaultSfx = 1f;

        [Header("Music")]
        [Tooltip("Seconds the old track fades out, and the new one fades in.")]
        [SerializeField, Min(0f)] private float musicFade = 0.5f;

        [Header("Sound effects")]
        [Tooltip("How many sound effects can play at once. When all are busy, the next one cuts the oldest.")]
        [SerializeField, Min(1)] private int sfxVoices = 8;

        [Tooltip("Semitones the pitch rises per pitch step (the cascade climb).")]
        [SerializeField] private float semitonesPerStep = 1f;

        [Header("UI")]
        [SerializeField] private Sound uiHover;
        [SerializeField] private Sound uiClick;
        [SerializeField] private Sound uiBack;

        /// <summary>Raised when a volume changes, with the new value (0-1).</summary>
        public event Action<VolumeChannel, float> VolumeChanged;

        private readonly float[] volumes = new float[3];
        private AudioSource music;
        private Sound track;
        private Sound waitingTrack;
        private float musicLevel; // fade, 0-1
        private Tween fade;
        private AudioSource[] voices;
        private int nextVoice;
        private bool unlocked;
        private IDisposable unlockListener;
        private float saveAt = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CreateOnStartup()
        {
            var prefab = Resources.Load<SoundManager>("SoundManager");
            if (prefab) Instantiate(prefab).name = prefab.name;
            else Debug.LogError("SoundManager: no prefab at Resources/SoundManager, so there is no sound.");
        }

        /// <summary>Plays a shared UI sound. Safe to call when there is no SoundManager.</summary>
        public static void PlayUi(UISound sound)
        {
            if (!Instance) return;
            Instance.PlaySfx(sound switch
            {
                UISound.Hover => Instance.uiHover,
                UISound.Click => Instance.uiClick,
                _ => Instance.uiBack,
            });
        }

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.playOnAwake = false;
            voices = new AudioSource[sfxVoices];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }

            volumes[(int)VolumeChannel.Master] = PlayerPrefs.GetFloat(Key(VolumeChannel.Master), defaultMaster);
            volumes[(int)VolumeChannel.Bgm] = PlayerPrefs.GetFloat(Key(VolumeChannel.Bgm), defaultBgm);
            volumes[(int)VolumeChannel.Sfx] = PlayerPrefs.GetFloat(Key(VolumeChannel.Sfx), defaultSfx);
            ApplyVolumes();

            unlocked = Application.platform != RuntimePlatform.WebGLPlayer;
            if (!unlocked) unlockListener = InputSystem.onAnyButtonPress.CallOnce(_ => Unlock());
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            fade.Stop();
            unlockListener?.Dispose();
            if (saveAt >= 0f) PlayerPrefs.Save();
        }

        private void Update()
        {
            // Saved a moment after the last change, not on every step of a slider drag.
            if (saveAt >= 0f && Time.unscaledTime >= saveAt)
            {
                saveAt = -1f;
                PlayerPrefs.Save();
            }
        }

        public float GetVolume(VolumeChannel channel) => volumes[(int)channel];

        /// <param name="save">False: change it for now only (e.g. while a settings slider is dragged); it isn't saved for the next session.</param>
        public void SetVolume(VolumeChannel channel, float value, bool save = true)
        {
            value = Mathf.Clamp01(value);
            volumes[(int)channel] = value;
            if (save)
            {
                PlayerPrefs.SetFloat(Key(channel), value);
                saveAt = Time.unscaledTime + 0.5f;
            }
            ApplyVolumes();
            VolumeChanged?.Invoke(channel, value);
        }

        /// <summary>Fades to this track and loops it. Does nothing if it's already playing.</summary>
        public void PlayMusic(Sound sound)
        {
            if (!unlocked)
            {
                waitingTrack = sound;
                return;
            }
            if (sound == track && music.isPlaying) return;
            FadeTo(sound);
        }

        /// <summary>Fades the music out.</summary>
        public void StopMusic()
        {
            waitingTrack = null;
            if (unlocked) FadeTo(null);
        }

        /// <summary>Plays a sound effect. Each pitch step raises the pitch (semitonesPerStep each), for cascades.</summary>
        public void PlaySfx(Sound sound, int pitchStep = 0)
        {
            if (!sound || !sound.clip) return;
            AudioSource voice = FreeVoice();
            voice.Stop();
            voice.clip = sound.clip;
            voice.time = StartOffset(sound);
            voice.volume = sound.volume * volumes[(int)VolumeChannel.Sfx];
            float random = 1f + UnityEngine.Random.Range(-sound.pitchVariation, sound.pitchVariation);
            voice.pitch = sound.pitch * random * Mathf.Pow(Semitone, pitchStep * semitonesPerStep);
            voice.Play();
        }

        private void Unlock()
        {
            unlocked = true;
            unlockListener = null;
            if (waitingTrack) PlayMusic(waitingTrack);
            waitingTrack = null;
        }

        // Fades the current track out (if any), then starts the next one (null: stay silent).
        private void FadeTo(Sound next)
        {
            fade.Stop();
            if (music.isPlaying && musicFade > 0f && musicLevel > 0f)
                fade = Tween.Custom(this, musicLevel, 0f, musicFade * musicLevel, (m, v) => m.SetMusicLevel(v), useUnscaledTime: true)
                    .OnComplete(this, m => m.StartTrack(next));
            else
                StartTrack(next);
        }

        private void StartTrack(Sound next)
        {
            track = next;
            music.Stop();
            if (!next || !next.clip) return;

            music.clip = next.clip;
            music.time = StartOffset(next);
            music.pitch = next.pitch;
            music.Play();
            if (musicFade > 0f)
            {
                SetMusicLevel(0f);
                fade = Tween.Custom(this, 0f, 1f, musicFade, (m, v) => m.SetMusicLevel(v), useUnscaledTime: true);
            }
            else SetMusicLevel(1f);
        }

        private void SetMusicLevel(float level)
        {
            musicLevel = level;
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            AudioListener.volume = volumes[(int)VolumeChannel.Master];
            music.volume = (track ? track.volume : 1f) * volumes[(int)VolumeChannel.Bgm] * musicLevel;
        }

        private AudioSource FreeVoice()
        {
            foreach (AudioSource v in voices)
                if (!v.isPlaying) return v;
            AudioSource oldest = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            return oldest;
        }

        private static float StartOffset(Sound sound) =>
            sound.startTime > 0f ? Mathf.Clamp(sound.startTime, 0f, Mathf.Max(0f, sound.clip.length - 0.001f)) : 0f;

        private static string Key(VolumeChannel channel) => "LoseJack.Volume." + channel;
    }
}
