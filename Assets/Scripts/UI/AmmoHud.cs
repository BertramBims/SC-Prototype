using StillCursed.Player;
using UnityEngine;
using UnityEngine.UI;

namespace StillCursed.UI
{
    /// <summary>
    /// One PLACEHOLDER square per bolt, dim when it's gone. They flash if the player shoots empty.
    /// </summary>
    public sealed class AmmoHud : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerAmmo ammo;
        [Tooltip("The square to copy, one per bolt. A child of this object.")]
        [SerializeField] private Graphic pipTemplate;

        [Header("Look")]
        [Tooltip("Pixels between squares, at 1080p.")]
        [SerializeField] private float spacing = 30f;
        [SerializeField] private Color carriedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        [SerializeField] private Color spentColor = new Color(0.25f, 0.25f, 0.27f, 0.7f);
        [SerializeField] private Color emptyWarningColor = new Color(0.85f, 0.2f, 0.2f, 1f);
        [SerializeField, Min(0f)] private float warningTime = 0.35f;

        private Graphic[] pips;
        private float warningEndTime;
        private bool isWarning;

        private void Awake()
        {
            if (ammo == null || pipTemplate == null)
            {
                Debug.LogError($"[{nameof(AmmoHud)}] A reference is not assigned.", this);
                enabled = false;
                return;
            }

            CreatePips();
        }

        private void OnEnable()
        {
            if (pips == null)
            {
                return;
            }

            ammo.Changed += Refresh;
            ammo.RanOut += HandleRanOut;
        }

        private void OnDisable()
        {
            if (pips == null)
            {
                return;
            }

            ammo.Changed -= Refresh;
            ammo.RanOut -= HandleRanOut;
        }

        // Start: PlayerAmmo has filled its count by now.
        private void Start()
        {
            Refresh();
        }

        private void Update()
        {
            if (isWarning && Time.unscaledTime >= warningEndTime)
            {
                isWarning = false;
                Refresh();
            }
        }

        private void CreatePips()
        {
            pips = new Graphic[ammo.Max];
            Vector2 start = pipTemplate.rectTransform.anchoredPosition;

            for (int i = 0; i < pips.Length; i++)
            {
                pips[i] = Instantiate(pipTemplate, pipTemplate.transform.parent);
                pips[i].rectTransform.anchoredPosition = start + Vector2.right * (spacing * i);
                pips[i].gameObject.SetActive(true);
            }

            pipTemplate.gameObject.SetActive(false);
        }

        private void Refresh()
        {
            Color empty = isWarning ? emptyWarningColor : spentColor;
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].color = i < ammo.Count ? carriedColor : empty;
            }
        }

        private void HandleRanOut()
        {
            isWarning = true;
            warningEndTime = Time.unscaledTime + warningTime;
            Refresh();
        }
    }
}
