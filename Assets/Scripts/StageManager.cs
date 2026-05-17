using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace VoidExplorer
{
    /// <summary>
    /// The whole staging gameplay loop, in one place:
    ///  * holds the ordered list of stages (bottom -> top),
    ///  * auto-launches the bottom stage after a short beat,
    ///  * ticks the active stage's burn in FixedUpdate and applies thrust,
    ///  * listens for taps and resolves them into Perfect / Good / Bad,
    ///  * detaches the spent stage as a tumbling rigid body,
    ///  * starts the next stage's burn.
    ///
    /// Each StageEntry below is one rung of the rocket. Order in the list
    /// is bottom -> top and matches the order they will fire.
    /// </summary>
    [RequireComponent(typeof(RocketController))]
    public class StageManager : MonoBehaviour
    {
        [Serializable]
        public class StageEntry
        {
            [Tooltip("The stage's GameObject. Detached on jettison and turned into debris. The FuelBurner should live on this GameObject or one of its children.")]
            public Transform body;

            [Tooltip("Drives the fuel column, flame, and sweet-spot bar visuals for this stage.")]
            public FuelBurner fuelBurner;

            [Header("Burn")]
            [Tooltip("How long this stage burns (seconds) before it auto-ejects.")]
            public float burnDuration = 3.0f;

            [Tooltip("Continuous upward force applied to the rocket while burning.")]
            public float thrustForce = 22f;

            [Header("Sweet-spot window (normalized 0..1 across burnDuration)")]
            [Tooltip("Start of the green band. 0 = launch, 1 = burn finished.")]
            [Range(0f, 1f)] public float sweetSpotStart = 0.82f;

            [Tooltip("End of the green band.")]
            [Range(0f, 1f)] public float sweetSpotEnd = 0.95f;

            [Tooltip("Extra tolerance around the green band that still counts as a 'Good' tap (normalized).")]
            [Range(0f, 0.3f)] public float goodTolerance = 0.08f;

            [Header("Boost on jettison")]
            [Tooltip("Vertical velocity floor applied to the rocket on a Perfect tap.")]
            public float perfectBoost = 18f;

            [Tooltip("Vertical velocity floor applied to the rocket on a Good tap.")]
            public float goodBoost = 9f;
        }

        public enum Outcome { Perfect, Good, Bad, BurnedOut }

        [Header("Stages (bottom -> top)")]
        [SerializeField] private List<StageEntry> stages = new List<StageEntry>();

        [Header("Input")]
        [Tooltip("Reference to the Tap action in Assets/Input/GameInput.inputactions.")]
        [SerializeField] private InputActionReference tapAction;

        [Header("Auto-launch")]
        [Tooltip("If true, the bottom stage ignites on its own after autoLaunchDelay (Space Frontier behavior). If false, the first tap launches.")]
        [SerializeField] private bool autoLaunch = true;

        [Tooltip("Seconds between scene load and ignition. Gives the player a beat to read the screen.")]
        [SerializeField] private float autoLaunchDelay = 0.4f;

        [Header("Jettisoned debris")]
        [Tooltip("Gravity scale applied to a detached stage so it falls away cleanly.")]
        [SerializeField] private float debrisGravityScale = 1.2f;

        [Tooltip("Random sideways velocity (m/s) given to a normally-detached stage.")]
        [SerializeField] private float debrisSidewaysKick = 1.5f;

        [Tooltip("Extra sideways velocity / spin on a Bad-timed jettison so it 'explodes' visually.")]
        [SerializeField] private float debrisViolentMultiplier = 2.5f;

        [Tooltip("Seconds before a jettisoned stage destroys itself.")]
        [SerializeField] private float debrisLifetime = 6f;

        [Tooltip("Optional layer name the detached pieces are moved onto so they cannot re-collide with the live rocket.")]
        [SerializeField] private string debrisLayerName = "JettisonedDebris";

        private RocketController rocket;
        private int currentIndex = -1;
        private bool launched;
        private bool burning;
        private float burnElapsed;

        public bool Launched => launched;
        public StageEntry CurrentStage => (currentIndex >= 0 && currentIndex < stages.Count) ? stages[currentIndex] : null;
        public float CurrentBurnProgress => (CurrentStage == null || CurrentStage.burnDuration <= 0f) ? 0f : Mathf.Clamp01(burnElapsed / CurrentStage.burnDuration);

        private void Awake()
        {
            rocket = GetComponent<RocketController>();

            // Make sure every stage's sweet-spot window is well-ordered, and
            // pre-place the green band on every stage so upper stages also
            // show the player where they'll need to tap when their turn comes.
            for (int i = 0; i < stages.Count; i++)
            {
                var s = stages[i];
                if (s.sweetSpotEnd < s.sweetSpotStart)
                    (s.sweetSpotStart, s.sweetSpotEnd) = (s.sweetSpotEnd, s.sweetSpotStart);

                if (s.fuelBurner != null)
                {
                    s.fuelBurner.ConfigureSweetSpot(s.sweetSpotStart, s.sweetSpotEnd);
                    s.fuelBurner.SetBurnProgress(0f);
                }
            }
        }

        private void OnEnable()
        {
            if (tapAction != null && tapAction.action != null)
            {
                tapAction.action.performed += OnTap;
                tapAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            if (tapAction != null && tapAction.action != null)
            {
                tapAction.action.performed -= OnTap;
                tapAction.action.Disable();
            }
        }

        private void Start()
        {
            if (!autoLaunch) return;
            if (autoLaunchDelay > 0f) Invoke(nameof(Launch), autoLaunchDelay);
            else Launch();
        }

        private void FixedUpdate()
        {
            // Thrust is a continuous force, so it must be applied on the
            // physics tick to behave consistently regardless of render rate.
            if (!burning) return;
            var s = CurrentStage;
            if (s == null) { burning = false; return; }

            burnElapsed += Time.fixedDeltaTime;
            rocket.ApplyThrust(s.thrustForce);

            if (s.fuelBurner != null) s.fuelBurner.SetBurnProgress(CurrentBurnProgress);

            if (burnElapsed >= s.burnDuration)
                Jettison(Outcome.BurnedOut, 0f);
        }

        private void OnTap(InputAction.CallbackContext _)
        {
            if (!rocket.IsAlive) return;

            if (!launched) { Launch(); return; }
            if (!burning) return;

            var s = CurrentStage;
            if (s == null) return;

            float p = CurrentBurnProgress;
            if (p >= s.sweetSpotStart && p <= s.sweetSpotEnd)
            {
                Jettison(Outcome.Perfect, s.perfectBoost);
                return;
            }

            float lo = Mathf.Max(0f, s.sweetSpotStart - s.goodTolerance);
            float hi = Mathf.Min(1f, s.sweetSpotEnd + s.goodTolerance);
            if (p >= lo && p <= hi) Jettison(Outcome.Good, s.goodBoost);
            else Jettison(Outcome.Bad, 0f);
        }

        private void Launch()
        {
            if (stages.Count == 0)
            {
                Debug.LogError("[VoidExplorer] StageManager has no stages configured.");
                return;
            }
            launched = true;
            currentIndex = 0;
            burning = true;
            burnElapsed = 0f;

            var s = stages[0];
            if (s.fuelBurner != null)
            {
                s.fuelBurner.ConfigureSweetSpot(s.sweetSpotStart, s.sweetSpotEnd);
                s.fuelBurner.SetBurnProgress(0f);
            }
        }

        private void Jettison(Outcome outcome, float boost)
        {
            var s = CurrentStage;
            if (s == null) return;

            if (boost > 0f) rocket.ApplyBoost(boost);
            Debug.Log($"[VoidExplorer] Stage {currentIndex} -> {outcome} (boost {boost})");

            // Detach the visual body and turn it into a tumbling rigid body.
            if (s.body != null)
            {
                bool violent = outcome == Outcome.Bad;
                s.body.SetParent(null, worldPositionStays: true);

                int debrisLayer = string.IsNullOrEmpty(debrisLayerName) ? -1 : LayerMask.NameToLayer(debrisLayerName);
                if (debrisLayer >= 0) SetLayerRecursive(s.body.gameObject, debrisLayer);

                if (!s.body.TryGetComponent(out Rigidbody2D rb))
                    rb = s.body.gameObject.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = debrisGravityScale;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

                float kick = debrisSidewaysKick * (violent ? debrisViolentMultiplier : 1f);
                float spin = 360f * (violent ? debrisViolentMultiplier : 1f);
                rb.linearVelocity = rocket.Body.linearVelocity + new Vector2(
                    UnityEngine.Random.Range(-kick, kick),
                    violent ? -2f : -0.5f);
                rb.angularVelocity = UnityEngine.Random.Range(-spin, spin);

                Destroy(s.body.gameObject, debrisLifetime);
            }

            burning = false;
            currentIndex++;
            burnElapsed = 0f;

            if (currentIndex < stages.Count)
            {
                burning = true;
                var next = stages[currentIndex];
                if (next.fuelBurner != null)
                {
                    next.fuelBurner.ConfigureSweetSpot(next.sweetSpotStart, next.sweetSpotEnd);
                    next.fuelBurner.SetBurnProgress(0f);
                }
            }
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
        }
    }
}
