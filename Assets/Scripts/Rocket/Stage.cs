using UnityEngine;

namespace VoidExplorer.Rocket
{
    /// <summary>
    /// One physical rocket stage. Owns its own burn timer and sweet-spot
    /// window. The StageManager ticks the active stage and asks it to
    /// resolve a tap into a JettisonResult.
    /// </summary>
    public class Stage : MonoBehaviour
    {
        public enum JettisonOutcome
        {
            Perfect,    // tap landed inside the green band -> big boost
            Good,       // tap landed close to the green band -> small boost
            Bad,        // tap was too early or too late      -> no boost, lose stage
            BurnedOut   // burn finished with no tap          -> no boost, lose stage
        }

        public readonly struct JettisonResult
        {
            public readonly JettisonOutcome Outcome;
            public readonly float BoostVelocity;
            public JettisonResult(JettisonOutcome o, float v) { Outcome = o; BoostVelocity = v; }
        }

        [Header("Burn")]
        [Tooltip("How long this stage burns (seconds) before it auto-ejects.")]
        [SerializeField] private float burnDuration = 3.0f;

        [Tooltip("Continuous upward force applied to the rocket while burning.")]
        [SerializeField] private float thrustForce = 22f;

        [Header("Sweet-spot window (normalized 0..1 across burnDuration)")]
        [Tooltip("Start of the green band. 0 = launch, 1 = burn finished.")]
        [Range(0f, 1f)][SerializeField] private float sweetSpotStart = 0.82f;

        [Tooltip("End of the green band.")]
        [Range(0f, 1f)][SerializeField] private float sweetSpotEnd = 0.95f;

        [Tooltip("Extra tolerance around the green band that still counts as a 'Good' tap (normalized).")]
        [Range(0f, 0.3f)][SerializeField] private float goodTolerance = 0.08f;

        [Header("Boosts")]
        [Tooltip("Vertical velocity floor applied to the rocket on a Perfect jettison.")]
        [SerializeField] private float perfectBoostVelocity = 18f;

        [Tooltip("Vertical velocity floor applied to the rocket on a Good jettison.")]
        [SerializeField] private float goodBoostVelocity = 9f;

        [Header("Visuals (optional)")]
        [Tooltip("Drives the flame / fuel visual. Optional — leave null and the stage still works.")]
        [SerializeField] private FuelBurner fuelBurner;

        [Tooltip("Sweet-spot UI bar. Optional — leave null and the stage still works.")]
        [SerializeField] private SweetSpotBar sweetSpotBar;

        private float burnElapsed;
        private bool isBurning;

        public float BurnDuration => burnDuration;
        public float ThrustForce => thrustForce;
        public bool IsBurning => isBurning;
        public float BurnProgress01 => burnDuration <= 0f ? 1f : Mathf.Clamp01(burnElapsed / burnDuration);
        public float SweetSpotStart => sweetSpotStart;
        public float SweetSpotEnd => sweetSpotEnd;

        private void Awake()
        {
            // Defensive: ensure the sweet-spot window is well-ordered.
            if (sweetSpotEnd < sweetSpotStart)
                (sweetSpotStart, sweetSpotEnd) = (sweetSpotEnd, sweetSpotStart);

            // Pre-configure the visuals so every stage — including the ones
            // still waiting their turn — shows a sensible "full fuel, sweet
            // spot in the right place" preview instead of the prefab default.
            if (fuelBurner != null) fuelBurner.SetBurnProgress(0f);
            if (sweetSpotBar != null) sweetSpotBar.Configure(sweetSpotStart, sweetSpotEnd);
        }

        /// <summary>
        /// Begin the burn. Called by StageManager when this stage becomes active.
        /// </summary>
        public void StartBurn()
        {
            isBurning = true;
            burnElapsed = 0f;

            if (fuelBurner != null) fuelBurner.SetBurnProgress(0f);
            if (sweetSpotBar != null) sweetSpotBar.Configure(sweetSpotStart, sweetSpotEnd);
        }

        /// <summary>
        /// Returns true while burning. Once the burn completes naturally the
        /// stage reports a BurnedOut result via the out parameter and goes idle.
        /// </summary>
        public bool Tick(float deltaTime, RocketController rocket, out JettisonResult? autoResult)
        {
            autoResult = null;
            if (!isBurning) return false;

            burnElapsed += deltaTime;
            rocket.ApplyThrust(thrustForce);

            if (fuelBurner != null) fuelBurner.SetBurnProgress(BurnProgress01);

            if (burnElapsed >= burnDuration)
            {
                isBurning = false;
                autoResult = new JettisonResult(JettisonOutcome.BurnedOut, 0f);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Player tapped while this stage was active. Resolve the timing into
        /// an outcome + boost velocity.
        /// </summary>
        public JettisonResult ResolveTap()
        {
            isBurning = false;
            float p = BurnProgress01;

            if (p >= sweetSpotStart && p <= sweetSpotEnd)
                return new JettisonResult(JettisonOutcome.Perfect, perfectBoostVelocity);

            float lowGood = Mathf.Max(0f, sweetSpotStart - goodTolerance);
            float highGood = Mathf.Min(1f, sweetSpotEnd + goodTolerance);
            if (p >= lowGood && p <= highGood)
                return new JettisonResult(JettisonOutcome.Good, goodBoostVelocity);

            return new JettisonResult(JettisonOutcome.Bad, 0f);
        }

        /// <summary>
        /// Detach this stage's GameObject and let it fall away as a free
        /// physics body. The StageManager calls this after ResolveTap or
        /// after a BurnedOut.
        /// </summary>
        public void DetachAndDrift(Vector2 inheritVelocity, bool violent)
        {
            transform.SetParent(null, worldPositionStays: true);

            // Disable the visual-driver scripts so they stop touching the
            // fuel/flame/bar transforms while the piece tumbles away. We
            // deliberately do NOT toggle their GameObjects — in the
            // recommended prefab layout they share the Stage root and that
            // would kill the whole piece.
            if (fuelBurner != null) fuelBurner.enabled = false;
            if (sweetSpotBar != null) sweetSpotBar.enabled = false;

            var piece = gameObject.AddComponent<JettisonedStagePiece>();
            piece.Launch(inheritVelocity, violent);

            enabled = false;
        }
    }
}
