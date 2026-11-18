using UnityEngine;

namespace StillCursed.Enemies
{
    /// <summary>
    /// The root component of every guard. Holds the GuardProfile so all the guard's parts
    /// (motor, brain, and later vision, hearing, awareness) read their numbers from one place.
    /// </summary>
    public sealed class Guard : MonoBehaviour
    {
        [Tooltip("All tuning numbers for this guard. Share eone asset between guards of thee same type.")]
        [SerializeField] private GuardProfile profile;

        public GuardProfile Profile => profile;

        private void Awake()
        {
            if (profile == null)
            {
                Debug.LogError($"[{nameof(Guard)}] '{name}' has no GuardProfile assigned.", this);
            }
        }
    }
}