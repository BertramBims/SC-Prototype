using System;
using UnityEngine;

namespace StillCursed.Stealth
{
    /// <summary>
    /// The one place every sound in the game goes through. Anything can Emit; anything can listen.
    /// Emitters don't know who's listening, and guards don't know who made the sound.
    /// </summary>
    public static class NoiseEvents
    {
        public static event Action<NoiseEvent> NoiseMade;

        public static void Emit(NoiseEvent noise)
        {
            if (noise.Radius <= 0f)
            {
                return;
            }

            NoiseMade?.Invoke(noise);
        }

        // Static events keep their subscribers between Play sessions when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            NoiseMade = null;
        }
    }
}