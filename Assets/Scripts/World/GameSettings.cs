using UnityEngine;

namespace StillCursed.World
{
    /// <summary>Choices made in the main menu that the level reads. Kept while scenes change.</summary>
    public static class GameSettings
    {
        /// <summary>Play the level at night. Only changes how it looks.</summary>
        public static bool IsNight { get; set; }

        // Static values survive between Play sessions when domain reload is off.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsNight = false;
        }
    }
}
