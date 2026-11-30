using StillCursed.Stealth;
using UnityEngine;

namespace StillCursed.Mission
{
    /// <summary>The way out. Its trigger box tells the mission when the player is standing in it.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ExitZone : MonoBehaviour
    {
        [SerializeField] private LevelMission mission;

        private void Reset()
        {
            GetComponent<BoxCollider>().isTrigger = true;
        }

        // Stay rather than Enter: it still works if the player is already inside when it starts to count.
        private void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent(out StealthTarget _))
            {
                mission.TryEscape();
            }
        }
    }
}
