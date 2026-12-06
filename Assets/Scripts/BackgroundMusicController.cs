using UnityEngine;

namespace BottleBattle
{
    public enum Sfx
    {
        Tap,
        Pickup,
        Correct,
        Wrong,
        Win,
        Fail,
        Coin,
        Reveal
    }

    /// <summary>
    /// Keeps one looping music source and the shared game sound effects alive
    /// while the player moves between screens.
    /// </summary>
    public sealed class BackgroundMusicController : MonoBehaviour
    {
        private const string MusicResourcePath = "Audio/Bottle Swap Drift";
        private const string DropSoundResourcePath = "Audio/Bottle Drop";
        private const string MusicVolumeKey = "BottleBattle.MusicVolume";
        private const string MusicMutedKey = "BottleBattle.MusicMuted";
        private const string SoundEffectsVolumeKey = "BottleBattle.SoundEffectsVolume";
        private const float DefaultVolume = 0.23f;
        private const float DefaultSoundEffectsVolume = 0.7f;
        private const float DropSoundStartTime = 0.36f;
        private const float DropSoundDuration = 0.24f;
        private const float MusicFadeInSeconds = 2f;
        private const string SfxResourceFolder = "Audio/Sfx/";

        private static BackgroundMusicController instance;

        private AudioSource musicSource;
        private AudioSource dropSoundSource;
        private AudioClip musicClip;
        private AudioClip dropSoundClip;
        private bool musicStarted;
        private bool dropSoundPending;
        private float dropSoundStopAt = -1f;
        private float musicStartedAt;
        private AudioSource sfxSource;
        private readonly AudioClip[] sfxClips = new AudioClip[System.Enum.GetValues(typeof(Sfx)).Length];
        private readonly float[] sfxLastPlayed = new float[System.Enum.GetValues(typeof(Sfx)).Length];

        public static float Volume => PlayerPrefs.GetFloat(MusicVolumeKey, DefaultVolume);
        public static float SoundEffectsVolume =>
            PlayerPrefs.GetFloat(SoundEffectsVolumeKey, DefaultSoundEffectsVolume);
        public static bool IsMuted => PlayerPrefs.GetInt(MusicMutedKey, 0) == 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureMusicExists()
        {
            if (instance != null)
            {
                return;
            }

            var musicObject = new GameObject("Background Music");
            instance = musicObject.AddComponent<BackgroundMusicController>();
            DontDestroyOnLoad(musicObject);
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            // This IMGUI-only scene does not need a Camera, so it also has no
            // automatically-created AudioListener. AudioSources are silent without one.
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                gameObject.AddComponent<AudioListener>();
            }

            musicClip = Resources.Load<AudioClip>(MusicResourcePath);
            if (musicClip == null)
            {
                Debug.LogWarning($"Background music was not found at Resources/{MusicResourcePath}.");
            }
            else
            {
                musicSource = gameObject.AddComponent<AudioSource>();
                musicSource.clip = musicClip;
                musicSource.loop = true;
                musicSource.playOnAwake = false;
                musicSource.spatialBlend = 0f;
                musicSource.ignoreListenerPause = true;
                ApplySavedSettings();
                musicClip.LoadAudioData();
            }

            dropSoundClip = Resources.Load<AudioClip>(DropSoundResourcePath);
            if (dropSoundClip == null)
            {
                Debug.LogWarning($"Drop sound was not found at Resources/{DropSoundResourcePath}.");
            }
            else
            {
                dropSoundSource = gameObject.AddComponent<AudioSource>();
                dropSoundSource.clip = dropSoundClip;
                dropSoundSource.loop = false;
                dropSoundSource.playOnAwake = false;
                dropSoundSource.spatialBlend = 0f;
                dropSoundSource.volume = SoundEffectsVolume;
                dropSoundClip.LoadAudioData();
            }

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = SoundEffectsVolume;
            foreach (Sfx sound in System.Enum.GetValues(typeof(Sfx)))
            {
                AudioClip clip = Resources.Load<AudioClip>(SfxResourceFolder + sound);
                if (clip == null)
                {
                    Debug.LogWarning($"Sound effect was not found at Resources/{SfxResourceFolder}{sound}.");
                    continue;
                }

                clip.LoadAudioData();
                sfxClips[(int)sound] = clip;
                sfxLastPlayed[(int)sound] = -1f;
            }

            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        private void Update()
        {
            if (!musicStarted && musicSource != null && musicClip.loadState == AudioDataLoadState.Loaded)
            {
                musicSource.volume = 0f;
                musicSource.Play();
                musicStarted = true;
                musicStartedAt = Time.unscaledTime;
            }

            // Ease the music in instead of starting at full level.
            if (musicStarted && musicSource != null && Time.unscaledTime - musicStartedAt <= MusicFadeInSeconds + 0.1f)
            {
                musicSource.volume = Volume * Mathf.Clamp01((Time.unscaledTime - musicStartedAt) / MusicFadeInSeconds);
            }

            if (dropSoundPending && dropSoundClip != null && dropSoundClip.loadState == AudioDataLoadState.Loaded)
            {
                StartDropSound();
            }

            if (dropSoundStopAt >= 0f && Time.unscaledTime >= dropSoundStopAt)
            {
                dropSoundSource?.Stop();
                dropSoundStopAt = -1f;
            }
        }

        /// <summary>Plays a short one-shot effect at the sound-effects volume.</summary>
        public static void Play(Sfx sound, float volumeScale = 1f)
        {
            if (instance?.sfxSource == null)
            {
                return;
            }

            int index = (int)sound;
            AudioClip clip = instance.sfxClips[index];
            if (clip == null)
            {
                return;
            }

            // Skip exact repeats in the same moment (IMGUI can report a click more than once).
            if (Time.unscaledTime - instance.sfxLastPlayed[index] < 0.04f)
            {
                return;
            }

            instance.sfxLastPlayed[index] = Time.unscaledTime;
            instance.sfxSource.PlayOneShot(clip, volumeScale);
        }

        public static void PlayDropSound()
        {
            if (instance?.dropSoundSource == null)
            {
                return;
            }

            if (instance.dropSoundClip.loadState != AudioDataLoadState.Loaded)
            {
                instance.dropSoundPending = true;
                instance.dropSoundClip.LoadAudioData();
                return;
            }

            instance.StartDropSound();
        }

        private void StartDropSound()
        {
            dropSoundPending = false;
            dropSoundSource.Stop();
            dropSoundSource.time = DropSoundStartTime;
            dropSoundSource.Play();
            dropSoundStopAt = Time.unscaledTime + DropSoundDuration;
        }

        public static void SetVolume(float volume)
        {
            float clampedVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(MusicVolumeKey, clampedVolume);
            PlayerPrefs.Save();

            if (instance?.musicSource != null && instance.musicStarted)
            {
                instance.musicSource.volume = clampedVolume;
            }
        }

        public static void SetMuted(bool muted)
        {
            PlayerPrefs.SetInt(MusicMutedKey, muted ? 1 : 0);
            PlayerPrefs.Save();

            // Mute silences everything (music and effects) without touching the saved volumes.
            AudioListener.volume = muted ? 0f : 1f;
        }

        public static void SetSoundEffectsVolume(float volume)
        {
            float clampedVolume = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(SoundEffectsVolumeKey, clampedVolume);
            PlayerPrefs.Save();

            if (instance?.dropSoundSource != null)
            {
                instance.dropSoundSource.volume = clampedVolume;
            }

            if (instance?.sfxSource != null)
            {
                instance.sfxSource.volume = clampedVolume;
            }
        }

        private void ApplySavedSettings()
        {
            musicSource.volume = Volume;
            musicSource.mute = false;
        }
    }
}
