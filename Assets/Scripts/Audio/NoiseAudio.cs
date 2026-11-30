using StillCursed.Stealth;
using UnityEngine;

namespace StillCursed.Audio
{
    /// <summary>
    /// Makes world noises audible where they happen. It listens to the noise system, so anything that
    /// emits a distraction (a missed bolt today, thrown objects later) gets the sound for free.
    /// </summary>
    public sealed class NoiseAudio : MonoBehaviour
    {
        [SerializeField] private SoundCue distraction;
        [Tooltip("How many of these can overlap before the oldest is reused.")]
        [SerializeField, Range(1, 8)] private int voices = 4;

        private AudioSource[] sources;
        private int nextSource;

        private void Awake()
        {
            // Sources live on their own objects so each can sit at a different noise.
            sources = new AudioSource[voices];
            for (int i = 0; i < voices; i++)
            {
                GameObject voice = new GameObject($"NoiseVoice {i}");
                voice.transform.SetParent(transform, false);
                sources[i] = SoundCue.CreateSource(voice);
            }
        }

        private void OnEnable()
        {
            NoiseEvents.NoiseMade += HandleNoise;
        }

        private void OnDisable()
        {
            NoiseEvents.NoiseMade -= HandleNoise;
        }

        private void HandleNoise(NoiseEvent noise)
        {
            if (noise.Kind != NoiseKind.Distraction || distraction == null)
            {
                return;
            }

            AudioSource source = sources[nextSource];
            nextSource = (nextSource + 1) % sources.Length;

            source.transform.position = noise.Position;
            distraction.PlayOn(source);
        }
    }
}
