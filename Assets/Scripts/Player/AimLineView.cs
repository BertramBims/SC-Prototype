using UnityEngine;

namespace StillCursed.Player
{
    /// <summary>
    /// PLACEHOLDER aim feedback: a line from the player along the aim direction, ending where the bolt
    /// would hit. It changes colour while reloading. Only draws; PlayerRanged does the deciding.
    /// </summary>
    [RequireComponent(typeof(PlayerRanged))]
    public sealed class AimLineView : MonoBehaviour
    {
        [SerializeField] private LineRenderer line;
        [SerializeField] private Color loadedColor = new Color(1f, 1f, 1f, 0.8f);
        [SerializeField] private Color reloadingColor = new Color(0.5f, 0.5f, 0.5f, 0.35f);

        private PlayerRanged ranged;

        private void Awake()
        {
            ranged = GetComponent<PlayerRanged>();

            if (line == null)
            {
                Debug.LogError($"[{nameof(AimLineView)}] Line is not assigned.", this);
                enabled = false;
                return;
            }

            line.useWorldSpace = true;
            line.positionCount = 2;
            line.enabled = false;
        }

        private void OnDisable()
        {
            if (line != null)
            {
                line.enabled = false;
            }
        }

        private void LateUpdate()
        {
            line.enabled = ranged.IsAiming;
            if (!ranged.IsAiming)
            {
                return;
            }

            Vector3 origin = ranged.AimOrigin;
            float length = ranged.Range;
            if (Physics.Raycast(origin, ranged.AimDirection, out RaycastHit hit, length, ranged.HitMask, QueryTriggerInteraction.Ignore))
            {
                length = hit.distance;
            }

            line.SetPosition(0, origin);
            line.SetPosition(1, origin + ranged.AimDirection * length);

            Color color = ranged.IsLoaded ? loadedColor : reloadingColor;
            line.startColor = color;
            line.endColor = color;
        }
    }
}
