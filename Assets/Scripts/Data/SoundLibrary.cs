using UnityEngine;

namespace BlockOut.Data
{
    /// <summary>
    /// Which audio clip plays for each game event. Swap clips here in the Inspector to change
    /// the game's sounds without touching code. An empty slot simply plays nothing.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "Block Out/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        [Header("Music (loops in every scene)")]
        public AudioClip music;
        [Range(0f, 1f)] public float musicVolume = 0.35f;

        [Header("Sound effects")]
        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Tooltip("Any UI button.")] public AudioClip buttonClick;
        [Tooltip("An animal is picked up with the mouse.")] public AudioClip select;
        [Tooltip("An animal steps one cell.")] public AudioClip move;
        [Tooltip("A move into a wall, rock, other animal or wrong gate.")] public AudioClip blocked;
        [Tooltip("An animal leaves through its gate.")] public AudioClip exit;
        public AudioClip levelComplete;
        public AudioClip levelFailed;

        [Tooltip("Random pitch change for move / select sounds so repeats don't sound identical.")]
        [Range(0f, 0.3f)] public float pitchVariation = 0.08f;
    }
}
