using StillCursed.Mission;
using TMPro;
using UnityEngine;

namespace StillCursed.UI
{
    /// <summary>Shows the current objective and the optional one. All wording is PLACEHOLDER.</summary>
    public sealed class ObjectiveHud : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private LevelMission mission;
        [SerializeField] private TMP_Text mainLabel;
        [SerializeField] private TMP_Text optionalLabel;

        [Header("PLACEHOLDER wording")]
        [SerializeField] private string takePapersText = "PLACEHOLDER: take the papers";
        [SerializeField] private string escapeText = "PLACEHOLDER: escape";
        [SerializeField] private string unseenText = "PLACEHOLDER optional: stay unseen";
        [SerializeField] private string spottedText = "PLACEHOLDER optional: stay unseen (failed)";

        [Header("Colours")]
        [SerializeField] private Color activeColor = Color.white;
        [SerializeField] private Color failedColor = new Color(0.65f, 0.4f, 0.4f);

        private void OnEnable()
        {
            mission.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            mission.Changed -= Refresh;
        }

        // Only runs when something changes, so nothing is rebuilt every frame.
        private void Refresh()
        {
            mainLabel.text = mission.HasPapers ? escapeText : takePapersText;
            optionalLabel.text = mission.WasSpotted ? spottedText : unseenText;
            optionalLabel.color = mission.WasSpotted ? failedColor : activeColor;
        }
    }
}
