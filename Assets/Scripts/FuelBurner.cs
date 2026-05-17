using UnityEngine;

namespace VoidExplorer
{
    /// <summary>
    /// Pure-visual driver for one stage. Owns three optional child
    /// transforms:
    ///   * fuelFill     — the orange column. Top edge stays pinned at
    ///                    topLocalY while the bottom edge rises as the
    ///                    burn progresses 0 -> 1.
    ///   * flame        — the bright sliver that rides the rising bottom
    ///                    edge of the fuel (the "burn front") — this is
    ///                    what the player reads against the green band.
    ///   * sweetSpotBar — the translucent green band placed where the
    ///                    flame will sit during the sweet-spot window.
    ///
    /// All three are optional; the gameplay works with none of them
    /// wired up. Sprites are assumed to be 1 Unity unit tall at scale 1
    /// (the default Sprites/Square sprite is).
    /// </summary>
    public class FuelBurner : MonoBehaviour
    {
        [Header("Column bounds (local Y)")]
        [Tooltip("Local Y of the bottom of the fuel column — where the flame starts at progress 0.")]
        [SerializeField] private float bottomLocalY = -0.5f;

        [Tooltip("Local Y of the top of the fuel column — where the flame arrives at progress 1.")]
        [SerializeField] private float topLocalY = 0.5f;

        [Header("Visuals (optional)")]
        [Tooltip("Sprite that represents remaining fuel. At progress 0 it spans the full column; at progress 1 it has zero height. Top edge stays pinned at topLocalY.")]
        [SerializeField] private Transform fuelFill;

        [Tooltip("Sprite that rides the rising bottom edge of the remaining fuel.")]
        [SerializeField] private Transform flame;

        [Tooltip("Sprite for the green 'tap here' band. ConfigureSweetSpot() repositions and Y-scales it to span the sweet-spot window.")]
        [SerializeField] private Transform sweetSpotBar;

        [Header("Flame")]
        [Tooltip("Optional jitter applied to the flame's local X to sell the burn.")]
        [SerializeField] private float flameJitter = 0.02f;

        private Vector3 fuelFillStartScale;

        private void Awake()
        {
            if (fuelFill != null) fuelFillStartScale = fuelFill.localScale;
        }

        /// <summary>
        /// 0 = fuel full / just started. 1 = fuel empty / burn finished.
        /// </summary>
        public void SetBurnProgress(float progress01)
        {
            progress01 = Mathf.Clamp01(progress01);
            float remaining = 1f - progress01;
            float burnFrontY = Mathf.Lerp(bottomLocalY, topLocalY, progress01);

            if (fuelFill != null)
            {
                Vector3 s = fuelFillStartScale;
                s.y = fuelFillStartScale.y * remaining;
                fuelFill.localScale = s;

                Vector3 p = fuelFill.localPosition;
                p.y = (topLocalY + burnFrontY) * 0.5f;
                fuelFill.localPosition = p;
            }

            if (flame != null)
            {
                float x = flameJitter > 0f ? Random.Range(-flameJitter, flameJitter) : 0f;
                flame.localPosition = new Vector3(x, burnFrontY, flame.localPosition.z);
            }
        }

        /// <summary>
        /// Place the sweet-spot bar so it visually covers the
        /// [start01 .. end01] window of the burn — i.e. exactly where the
        /// flame will be when a tap counts as Perfect.
        /// </summary>
        public void ConfigureSweetSpot(float start01, float end01)
        {
            if (sweetSpotBar == null) return;

            float yLow = Mathf.Lerp(bottomLocalY, topLocalY, Mathf.Min(start01, end01));
            float yHigh = Mathf.Lerp(bottomLocalY, topLocalY, Mathf.Max(start01, end01));
            float yMid = (yLow + yHigh) * 0.5f;
            float height = Mathf.Max(0.01f, yHigh - yLow);

            Vector3 p = sweetSpotBar.localPosition;
            p.y = yMid;
            sweetSpotBar.localPosition = p;

            Vector3 s = sweetSpotBar.localScale;
            s.y = height;
            sweetSpotBar.localScale = s;
        }
    }
}
