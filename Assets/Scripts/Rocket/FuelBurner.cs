using UnityEngine;

namespace VoidExplorer.Rocket
{
    /// <summary>
    /// Pure-visual component that represents how much of a stage's fuel is
    /// left. Drives two optional transforms:
    ///  * fuelFill — a sprite that, when the burn starts, fully spans
    ///               [bottomLocalY .. topLocalY]. As progress goes 0 -> 1
    ///               the bottom edge rises while the top edge stays put
    ///               (i.e. the flame "eats" the fuel from below).
    ///  * flame    — a sprite that rides along the bottom edge of the
    ///               remaining fuel so the player has a moving target to
    ///               read against the green sweet-spot bar.
    /// Both are optional; the gameplay works even if neither is wired up.
    ///
    /// Assumes the fuelFill sprite is 1 Unity unit tall at its prefab scale
    /// (the default Sprites/Square sprite is). If you swap in custom art,
    /// adjust the prefab's fuelFill localScale and local Y so that at the
    /// authored scale the sprite visually spans [bottomLocalY .. topLocalY].
    /// </summary>
    public class FuelBurner : MonoBehaviour
    {
        [Header("Fuel column")]
        [Tooltip("Sprite that represents the remaining fuel. At burn progress 0 it spans [bottomLocalY .. topLocalY]; at progress 1 it has zero height.")]
        [SerializeField] private Transform fuelFill;

        [Tooltip("Local Y of the bottom of the column. Must match the SweetSpotBar's bottomLocalY.")]
        [SerializeField] private float bottomLocalY = -0.5f;

        [Tooltip("Local Y of the top of the column. Must match the SweetSpotBar's topLocalY.")]
        [SerializeField] private float topLocalY = 0.5f;

        [Header("Flame")]
        [Tooltip("Sprite that visually rides the bottom edge of the remaining fuel (the leading edge of the burn).")]
        [SerializeField] private Transform flame;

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

            float columnHeight = topLocalY - bottomLocalY;
            float remaining = 1f - progress01;

            // Flame sits at the rising boundary between consumed and remaining
            // fuel. At progress 0 it sits at bottomLocalY; at progress 1 it
            // sits at topLocalY.
            float burnFrontY = Mathf.Lerp(bottomLocalY, topLocalY, progress01);

            if (fuelFill != null)
            {
                // Top edge stays pinned at topLocalY; bottom edge = burnFrontY.
                float centerY = (topLocalY + burnFrontY) * 0.5f;
                Vector3 s = fuelFillStartScale;
                s.y = fuelFillStartScale.y * remaining;
                fuelFill.localScale = s;

                Vector3 p = fuelFill.localPosition;
                p.y = centerY;
                fuelFill.localPosition = p;
            }

            if (flame != null)
            {
                float x = (flameJitter > 0f) ? Random.Range(-flameJitter, flameJitter) : 0f;
                flame.localPosition = new Vector3(x, burnFrontY, flame.localPosition.z);
            }
        }
    }
}
