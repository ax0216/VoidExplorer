using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using VoidExplorer.Game;

namespace VoidExplorer.Rocket
{
    /// <summary>
    /// Drives the staging sequence: keeps the list of stages (bottom to top),
    /// listens for the single tap input, and resolves jettisons against the
    /// currently-burning stage. All gameplay glue lives here — Stage and
    /// RocketController stay pure.
    /// </summary>
    [RequireComponent(typeof(RocketController))]
    public class StageManager : MonoBehaviour
    {
        [Header("Stages (bottom to top)")]
        [Tooltip("Order matters: index 0 is the first stage to burn. If left empty we auto-collect Stage components from children at runtime.")]
        [SerializeField] private List<Stage> stages = new List<Stage>();

        [Header("Input")]
        [Tooltip("Reference to the InputActionAsset created in Assets/Input/GameInput.inputactions.")]
        [SerializeField] private InputActionReference tapAction;

        [Header("Auto-launch")]
        [Tooltip("If true, the first stage starts burning immediately on Start (matches Space Frontier). If false, the first tap launches.")]
        [SerializeField] private bool autoLaunch = true;

        [Tooltip("Optional delay (seconds) before auto-launch — useful for a quick 'countdown' beat. 0 = launch on Start.")]
        [SerializeField] private float autoLaunchDelay = 0.4f;

        private RocketController rocket;
        private int currentIndex = -1;
        private bool launched;

        public int StagesRemaining => stages.Count - Mathf.Max(0, currentIndex) - (currentIndex >= 0 ? 1 : 0);
        public Stage CurrentStage => (currentIndex >= 0 && currentIndex < stages.Count) ? stages[currentIndex] : null;

        private void Awake()
        {
            rocket = GetComponent<RocketController>();

            if (stages.Count == 0)
            {
                // Stages are children of the rocket; collect them bottom-up
                // by Y so designers don't have to wire them by hand.
                var found = GetComponentsInChildren<Stage>(includeInactive: true);
                System.Array.Sort(found, (a, b) => a.transform.position.y.CompareTo(b.transform.position.y));
                stages.AddRange(found);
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
            if (autoLaunch)
            {
                if (autoLaunchDelay > 0f) Invoke(nameof(Launch), autoLaunchDelay);
                else Launch();
            }
        }

        private void FixedUpdate()
        {
            // Stage thrust is a continuous force, so it must be applied on the
            // physics tick to behave consistently regardless of render rate.
            if (!launched || CurrentStage == null) return;

            Stage.JettisonResult? autoResult;
            bool stillBurning = CurrentStage.Tick(Time.fixedDeltaTime, rocket, out autoResult);
            if (!stillBurning && autoResult.HasValue)
                Jettison(autoResult.Value);
        }

        private void OnTap(InputAction.CallbackContext ctx)
        {
            if (!rocket.IsAlive) return;

            if (!launched)
            {
                Launch();
                return;
            }

            if (CurrentStage != null && CurrentStage.IsBurning)
                Jettison(CurrentStage.ResolveTap());
        }

        private void Launch()
        {
            if (stages.Count == 0)
            {
                Debug.LogError("[StageManager] No stages configured.");
                return;
            }
            launched = true;
            currentIndex = 0;
            stages[0].StartBurn();
            GameManager.Instance?.OnRocketLaunched();
        }

        private void Jettison(Stage.JettisonResult result)
        {
            Stage spent = CurrentStage;
            if (spent == null) return;

            if (result.BoostVelocity > 0f)
                rocket.ApplyBoost(result.BoostVelocity);

            GameManager.Instance?.OnStageJettisoned(result.Outcome);

            bool violent = result.Outcome == Stage.JettisonOutcome.Bad;
            spent.DetachAndDrift(rocket.Body.linearVelocity, violent);

            currentIndex++;
            if (currentIndex < stages.Count)
            {
                stages[currentIndex].StartBurn();
            }
            else
            {
                rocket.OnAllStagesSpent();
                GameManager.Instance?.OnAllStagesSpent();
            }
        }
    }
}
