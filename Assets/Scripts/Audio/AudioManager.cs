using BlockOut.Data;
using BlockOut.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlockOut.Audio
{
    public enum Sfx { ButtonClick, Select, Move, Blocked, Exit, LevelComplete, LevelFailed }

    /// <summary>
    /// Plays the music and sound effects listed in a SoundLibrary. One instance lives across scene
    /// changes (put one in every scene; extra copies remove themselves), so the music never restarts
    /// between the menu and the game. Hooks itself to the gameplay of each loaded scene.
    /// Mute and the player's music / effect volumes are saved with PlayerPrefs.
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioManager : MonoBehaviour
    {
        [SerializeField] private SoundLibrary sounds;

        private const string MutedKey = "BlockOut.Muted";
        private const string MusicVolumeKey = "BlockOut.MusicVolume";
        private const string SfxVolumeKey = "BlockOut.SfxVolume";

        public static AudioManager Instance { get; private set; }
        public static bool Muted => PlayerPrefs.GetInt(MutedKey, 0) == 1;

        /// <summary>Player's music volume, 0..1 (multiplies the SoundLibrary's music volume).</summary>
        public static float MusicVolume => PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
        /// <summary>Player's sound-effect volume, 0..1 (multiplies the SoundLibrary's sfx volume).</summary>
        public static float SfxVolume => PlayerPrefs.GetFloat(SfxVolumeKey, 1f);

        public static void SetMusicVolume(float value)
        {
            PlayerPrefs.SetFloat(MusicVolumeKey, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            if (Instance != null) Instance.ApplyVolumes();
        }

        public static void SetSfxVolume(float value)
        {
            PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(value));
            PlayerPrefs.Save();
        }

        /// <summary>Last sound effect started and how many have started (for debugging and tests).</summary>
        public Sfx LastPlayed { get; private set; }
        public int PlayCount { get; private set; }

        private AudioSource musicSource, sfxSource;
        private GameplayController gameplay;
        private MouseInputController mouseInput;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            ApplyMute();
            PlayMusic();
            SceneManager.sceneLoaded += OnSceneLoaded;
            HookScene();
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Unhook();
            Instance = null;
        }

        // ---------- Public API ----------

        /// <summary>Plays a sound effect if an AudioManager exists; safe to call from anywhere.</summary>
        public static void Play(Sfx sfx)
        {
            if (Instance != null) Instance.PlaySfx(sfx);
        }

        public static void SetMuted(bool muted)
        {
            PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
            PlayerPrefs.Save();
            if (Instance != null) Instance.ApplyMute();
        }

        public void PlaySfx(Sfx sfx)
        {
            if (sounds == null) return;
            var clip = ClipFor(sfx);
            if (clip == null) return;
            LastPlayed = sfx;
            PlayCount++;
            bool vary = sfx == Sfx.Move || sfx == Sfx.Select || sfx == Sfx.Blocked;
            sfxSource.pitch = vary ? 1f + Random.Range(-sounds.pitchVariation, sounds.pitchVariation) : 1f;
            sfxSource.PlayOneShot(clip, sounds.sfxVolume * SfxVolume);
        }

        private AudioClip ClipFor(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.ButtonClick: return sounds.buttonClick;
                case Sfx.Select: return sounds.select;
                case Sfx.Move: return sounds.move;
                case Sfx.Blocked: return sounds.blocked;
                case Sfx.Exit: return sounds.exit;
                case Sfx.LevelComplete: return sounds.levelComplete;
                case Sfx.LevelFailed: return sounds.levelFailed;
                default: return null;
            }
        }

        private void PlayMusic()
        {
            if (sounds == null || sounds.music == null) return;
            musicSource.clip = sounds.music;
            ApplyVolumes();
            musicSource.Play();
        }

        private void ApplyVolumes()
        {
            if (sounds != null && musicSource != null) musicSource.volume = sounds.musicVolume * MusicVolume;
        }

        private void ApplyMute()
        {
            bool muted = Muted;
            if (musicSource != null) musicSource.mute = muted;
            if (sfxSource != null) sfxSource.mute = muted;
        }

        // ---------- Gameplay hooks ----------

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => HookScene();

        private void HookScene()
        {
            Unhook();
            gameplay = FindAnyObjectByType<GameplayController>();
            mouseInput = FindAnyObjectByType<MouseInputController>();
            if (gameplay != null)
            {
                gameplay.AnimalMoved += OnAnimalMoved;
                gameplay.MoveBlocked += OnMoveBlocked;
                gameplay.LevelCompleted += OnLevelCompleted;
                gameplay.LevelFailed += OnLevelFailed;
            }
            if (mouseInput != null) mouseInput.AnimalSelected += OnAnimalSelected;
        }

        private void Unhook()
        {
            if (gameplay != null)
            {
                gameplay.AnimalMoved -= OnAnimalMoved;
                gameplay.MoveBlocked -= OnMoveBlocked;
                gameplay.LevelCompleted -= OnLevelCompleted;
                gameplay.LevelFailed -= OnLevelFailed;
            }
            if (mouseInput != null) mouseInput.AnimalSelected -= OnAnimalSelected;
            gameplay = null;
            mouseInput = null;
        }

        private void OnAnimalMoved(AnimalPiece piece, SlideResult result) => PlaySfx(result.Exited ? Sfx.Exit : Sfx.Move);
        private void OnMoveBlocked(AnimalPiece piece, MoveDirection direction) => PlaySfx(Sfx.Blocked);
        private void OnAnimalSelected(AnimalPiece piece) => PlaySfx(Sfx.Select);
        private void OnLevelCompleted() => PlaySfx(Sfx.LevelComplete);
        private void OnLevelFailed(string reason) => PlaySfx(Sfx.LevelFailed);
    }
}
