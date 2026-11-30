using System.Collections;
using UnityEngine;

namespace StillCursed.Feel
{
    /// <summary>Freezes the game for a few hundredths of a second so an impact lands with weight.</summary>
    public sealed class HitStop : MonoBehaviour
    {
        [Tooltip("Game speed during the stutter. 0.05 is nearly frozen.")]
        [SerializeField, Range(0.01f, 1f)] private float slowScale = 0.05f;

        private Coroutine running;

        public void Freeze(float duration)
        {
            // Time already stopped by an end screen: leave it alone.
            if (Time.timeScale == 0f)
            {
                return;
            }

            if (running != null)
            {
                StopCoroutine(running);
            }

            running = StartCoroutine(Run(duration));
        }

        private void OnDisable()
        {
            Restore();
        }

        private IEnumerator Run(float duration)
        {
            Time.timeScale = slowScale;
            yield return new WaitForSecondsRealtime(duration);
            Restore();
            running = null;
        }

        // Only undo our own slow-down. If something else changed the time since, that wins.
        private void Restore()
        {
            if (Mathf.Approximately(Time.timeScale, slowScale))
            {
                Time.timeScale = 1f;
            }
        }
    }
}
