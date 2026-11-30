using UnityEngine;

namespace StillCursed.Audio
{
    /// <summary>
    /// One game sound as data: which clips it can use, how loud, how much the pitch varies and how far
    /// it carries. Swap or tune a sound by editing the asset; no code or scene changes.
    /// Create: right-click -> Create -> Still Cursed -> Audio -> Sound Cue.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundCue", menuName = "Still Cursed/Audio/Sound Cue")]
    public sealed class SoundCue : ScriptableObject
    {
        [Tooltip("One is picked at random each time.")]
        [SerializeField] private AudioClip[] clips;
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField, Range(0.5f, 2f)] private float minPitch = 0.95f;
        [SerializeField, Range(0.5f, 2f)] private float maxPitch = 1.05f;

        [Header("Distance (world sounds)")]
        [Tooltip("Off = same volume everywhere.")]
        [SerializeField] private bool isPositional = true;
        [Tooltip("Full volume within this distance.")]
        [SerializeField, Min(0.1f)] private float minDistance = 4f;
        [Tooltip("Silent beyond this distance.")]
        [SerializeField, Min(1f)] private float maxDistance = 28f;

        /// <summary>Play once on the given source. A source's pitch is shared, so give unrelated sounds their own.</summary>
        public void PlayOn(AudioSource source, float volumeScale = 1f)
        {
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            AudioClip clip = clips[Random.Range(0, clips.Length)];
            if (clip == null)
            {
                return;
            }

            source.spatialBlend = isPositional ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.pitch = Random.Range(minPitch, maxPitch);
            source.PlayOneShot(clip, volume * volumeScale);
        }

        /// <summary>A ready-to-use source on the host, so sound components need no scene setup.</summary>
        public static AudioSource CreateSource(GameObject host)
        {
            AudioSource source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0f;
            return source;
        }
    }
}
