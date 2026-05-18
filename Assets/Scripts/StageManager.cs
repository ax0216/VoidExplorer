using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace VoidExplorer
{
    /// <summary>
    /// The whole staging loop, in one place.
    ///
    ///  * Holds the ordered list of stages (bottom -> top) in the Inspector.
    ///    Each StageEntry carries its own burn time, thrust, sweet-spot
    ///    window, and boost values plus references to the visual body it
    ///    should detach on jettison and the FuelBurner that drives its
    ///    fuel column / flame / green band.
    ///  * Auto-launches the rocket the moment the scene starts.
    ///  * Applies thrust in FixedUpdate (force, not impulse).
    ///  * Polls Mouse / Touch / Space every frame and resolves a tap into
    ///    either a Perfect (in sweet spot, big boost) or Off-time (outside
    ///    sweet spot, small boost).
    ///  * On jettison, detaches the stage body and turns it into a tumbling
    ///    physics piece, then ignites the next stage.
    /// </summary>
    [RequireComponent(typeof(RocketController))]
    public class StageManager : MonoBehaviour
    {
        [Serializable]
        public class StageEntry
        {
            [Tooltip("Visual / collider GameObject for this stage. Detached and turned into debris on jettison. The FuelBurner should live on this Transform or one of its children so it gets destroyed with it.")]
            public Transform body;

            [Tooltip("Drives the fuel column, flame, and sweet-spot band visuals for this stage.")]
            public FuelBurner fuelBurner;

            [Header("Burn")]
            [Tooltip("How long this stage burns (seconds) before it auto-detaches with no boost.")]
            public float burnDuration = 3f;

            [Tooltip("Continuous upward force applied to the rocket while burning.")]
            public float thrustForce = 22f;

            [Header("Sweet spot (normalized across burn)")]
            [Range(0f, 1f)] public float sweetSpotStart = 0.82f;
            [Range(0f, 1f)] public float sweetSpotEnd = 0.95f;

            [Header("Boost on jettison")]
            [Tooltip("Velocity floor on a Perfect tap (inside the sweet spot).")]
            public float perfectBoost = 18f;

            [Tooltip("Velocity floor on any tap that lands outside the sweet spot.")]
            public float offTimeBoost = 7f;
        }

        [Header("Stages (bottom -> top)")]
        [SerializeField] private List<StageEntry> stages = new List<StageEntry>();

        [Header("Jettisoned debris")]
        [SerializeField] private float debrisGravityScale = 1.2f;
        [SerializeField] private float debrisSidewaysKick = 1.5f;
        [SerializeField] private float debrisSpinDegPerSec = 360f;
        [SerializeField] private float debrisLifetime = 5f;

        [Tooltip("Optional layer that detached stages are moved onto so they cannot re-collide with the live rocket. Leave blank to skip.")]
        [SerializeField] private string debrisLayerName = "JettisonedDebris";

        private RocketController rocket;
        private int currentIndex = -1;
        private bool burning;
        private float burnElapsed;

        public StageEntry CurrentStage => (currentIndex >= 0 && currentIndex < stages.Count) ? stages[currentIndex] : null;

        private void Awake()
        {
            rocket = GetComponent<RocketController>();

            // Pre-place the sweet-spot band on every stage so the upper
            // stages also show the player where they'll need to tap.
            for (int i = 0; i < stages.Count; i++)
            {
                StageEntry s = stages[i];
                if (s.sweetSpotEnd < s.sweetSpotStart)
                    (s.sweetSpotStart, s.sweetSpotEnd) = (s.sweetSpotEnd, s.sweetSpotStart);

                if (s.fuelBurner != null)
                {
                    s.fuelBurner.ConfigureSweetSpot(s.sweetSpotStart, s.sweetSpotEnd);
                    s.fuelBurner.SetBurnProgress(0f);
                }
            }
        }

        private void Start()
        {
            // "Auto-launch upward immediately on Play."
            Launch();
        }

        private void Launch()
        {
            if (stages.Count == 0)
            {
                Debug.LogError("[VoidExplorer] StageManager has no stages configured.");
                return;
            }
            rocket.Launch();
            currentIndex = 0;
            burning = true;
            burnElapsed = 0f;
        }

        private void Update()
        {
            if (!burning) return;

            // Read the tap directly from the new Input System — no asset
            // wiring required. Any of these three counts as a tap.
            bool tapped =
                (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) ||
                (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame);

            if (!tapped) return;

            StageEntry s = stages[currentIndex];
            float p = (s.burnDuration <= 0f) ? 1f : Mathf.Clamp01(burnElapsed / s.burnDuration);
            bool inSweetSpot = p >= s.sweetSpotStart && p <= s.sweetSpotEnd;
            Jettison(inSweetSpot ? s.perfectBoost : s.offTimeBoost, violent: !inSweetSpot);
        }

        private void FixedUpdate()
        {
            if (!burning) return;

            StageEntry s = stages[currentIndex];
            burnElapsed += Time.fixedDeltaTime;
            rocket.ApplyThrust(s.thrustForce);

            if (s.fuelBurner != null)
                s.fuelBurner.SetBurnProgress(Mathf.Clamp01(burnElapsed / s.burnDuration));

            // Burn ran out before the player tapped: detach with no boost.
            if (burnElapsed >= s.burnDuration)
                Jettison(0f, violent: true);
        }

        private void Jettison(float boostVelocity, bool violent)
        {
            StageEntry s = stages[currentIndex];

            if (boostVelocity > 0f) rocket.ApplyBoost(boostVelocity);

            if (s.body != null)
                DetachAsDebris(s.body, violent);

            burning = false;
            currentIndex++;
            burnElapsed = 0f;

            if (currentIndex < stages.Count)
            {
                burning = true;
                StageEntry next = stages[currentIndex];
                if (next.fuelBurner != null)
                {
                    next.fuelBurner.ConfigureSweetSpot(next.sweetSpotStart, next.sweetSpotEnd);
                    next.fuelBurner.SetBurnProgress(0f);
                }
            }
        }

        private void DetachAsDebris(Transform body, bool violent)
        {
            body.SetParent(null, worldPositionStays: true);

            int debrisLayer = string.IsNullOrEmpty(debrisLayerName) ? -1 : LayerMask.NameToLayer(debrisLayerName);
            if (debrisLayer >= 0) SetLayerRecursive(body.gameObject, debrisLayer);

            if (!body.TryGetComponent(out Rigidbody2D rb))
                rb = body.gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = debrisGravityScale;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            float kick = debrisSidewaysKick * (violent ? 2.5f : 1f);
            float spin = debrisSpinDegPerSec * (violent ? 2.5f : 1f);

            rb.linearVelocity = rocket.Body.linearVelocity + new Vector2(
                UnityEngine.Random.Range(-kick, kick),
                violent ? -2f : -0.5f);
            rb.angularVelocity = UnityEngine.Random.Range(-spin, spin);

            UnityEngine.Object.Destroy(body.gameObject, debrisLifetime);
        }

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }
    }
}
