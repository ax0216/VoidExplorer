using TMPro;
using UnityEngine;

namespace VoidExplorer.Game
{
    /// <summary>
    /// Minimal HUD: live altitude readout and a transient message label for
    /// "PERFECT!" feedback and end-of-run summaries. Both labels are
    /// optional — null-checks let the rest of the game run without a HUD.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI heightLabel;
        [SerializeField] private TextMeshProUGUI messageLabel;
        [SerializeField] private float flashSeconds = 0.6f;

        private float clearMessageAt;

        public void SetHeight(float meters)
        {
            if (heightLabel != null)
                heightLabel.text = $"{Mathf.RoundToInt(meters)} m";
        }

        public void FlashMessage(string text)
        {
            if (messageLabel == null) return;
            messageLabel.text = text;
            clearMessageAt = Time.unscaledTime + flashSeconds;
        }

        public void SetMessage(string text)
        {
            if (messageLabel == null) return;
            messageLabel.text = text;
            clearMessageAt = 0f; // persistent
        }

        private void Update()
        {
            if (messageLabel == null) return;
            if (clearMessageAt > 0f && Time.unscaledTime >= clearMessageAt)
            {
                messageLabel.text = string.Empty;
                clearMessageAt = 0f;
            }
        }
    }
}
