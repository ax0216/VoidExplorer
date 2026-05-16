using UnityEngine;

namespace VoidExplorer.Rocket
{
    /// <summary>
    /// Renders the green "tap here" band on a stage. Positions and scales a
    /// SpriteRenderer so it visually sits where the flame WILL be during the
    /// sweet-spot window of the burn.
    ///
    /// Assumes the bar's sprite is 1 Unity unit tall at scale 1 (the default
    /// Sprites/Square sprite is). The script overwrites localScale.y to the
    /// height of the sweet-spot window in local units.
    /// </summary>
    public class SweetSpotBar : MonoBehaviour
    {
        [Tooltip("The visual bar (a SpriteRenderer on a child). Will be repositioned and Y-scaled at runtime.")]
        [SerializeField] private Transform bar;

        [Tooltip("Local Y of the bottom of the fuel column. Must match the FuelBurner's bottomLocalY.")]
        [SerializeField] private float bottomLocalY = -0.5f;

        [Tooltip("Local Y of the top of the fuel column. Must match the FuelBurner's topLocalY.")]
        [SerializeField] private float topLocalY = 0.5f;

        /// <summary>
        /// Place the bar so it covers the [sweetSpotStart01 .. sweetSpotEnd01]
        /// window along the same axis the flame travels.
        /// </summary>
        public void Configure(float sweetSpotStart01, float sweetSpotEnd01)
        {
            if (bar == null) return;

            // Flame mapping: progress 0 -> bottomLocalY, progress 1 -> topLocalY.
            float yLow = Mathf.Lerp(bottomLocalY, topLocalY, Mathf.Min(sweetSpotStart01, sweetSpotEnd01));
            float yHigh = Mathf.Lerp(bottomLocalY, topLocalY, Mathf.Max(sweetSpotStart01, sweetSpotEnd01));
            float yMid = (yLow + yHigh) * 0.5f;
            float height = yHigh - yLow;

            Vector3 p = bar.localPosition;
            p.y = yMid;
            bar.localPosition = p;

            Vector3 s = bar.localScale;
            s.y = Mathf.Max(0.01f, height);
            bar.localScale = s;
        }
    }
}
