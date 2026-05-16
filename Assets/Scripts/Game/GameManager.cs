using UnityEngine;
using UnityEngine.SceneManagement;
using VoidExplorer.Rocket;

namespace VoidExplorer.Game
{
    /// <summary>
    /// Run-level state machine. Tracks the rocket, owns the simple HUD, and
    /// decides when the run is over (rocket fell back below a threshold, or
    /// the player chose to restart).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public enum RunState { Idle, Flying, Coasting, GameOver }

        [Header("Refs")]
        [SerializeField] private RocketController rocket;
        [SerializeField] private HUDController hud;

        [Header("Run-over detection")]
        [Tooltip("Once all stages are spent and the rocket has fallen back at least this many meters from its peak, the run ends.")]
        [SerializeField] private float fallToEndMeters = 8f;

        [Tooltip("Auto-restart delay after game over. Set to <0 to require an explicit tap to restart.")]
        [SerializeField] private float autoRestartDelay = 2.5f;

        private RunState state = RunState.Idle;
        private float peakHeight;
        private float gameOverAt;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (rocket == null) return;

            // HUD update every frame is cheap and avoids edge-case staleness.
            if (hud != null) hud.SetHeight(rocket.CurrentHeightMeters);

            if (state == RunState.Coasting)
            {
                if (rocket.CurrentHeightMeters > peakHeight) peakHeight = rocket.CurrentHeightMeters;
                if (peakHeight - rocket.CurrentHeightMeters >= fallToEndMeters)
                    GameOver();
            }
            else if (state == RunState.GameOver)
            {
                if (autoRestartDelay >= 0f && Time.unscaledTime - gameOverAt >= autoRestartDelay)
                    Restart();
            }
        }

        public void OnRocketLaunched()
        {
            state = RunState.Flying;
            peakHeight = 0f;
            if (hud != null) hud.SetMessage(string.Empty);
        }

        public void OnStageJettisoned(Stage.JettisonOutcome outcome)
        {
            if (hud == null) return;
            switch (outcome)
            {
                case Stage.JettisonOutcome.Perfect: hud.FlashMessage("PERFECT!"); break;
                case Stage.JettisonOutcome.Good:    hud.FlashMessage("Nice!"); break;
                case Stage.JettisonOutcome.Bad:     hud.FlashMessage("Too early!"); break;
                case Stage.JettisonOutcome.BurnedOut: hud.FlashMessage("Burned out"); break;
            }
        }

        public void OnAllStagesSpent()
        {
            state = RunState.Coasting;
            peakHeight = rocket != null ? rocket.CurrentHeightMeters : 0f;
        }

        private void GameOver()
        {
            state = RunState.GameOver;
            gameOverAt = Time.unscaledTime;
            if (rocket != null) rocket.Kill();
            if (hud != null)
            {
                hud.SetMessage($"Apogee: {Mathf.RoundToInt(peakHeight)} m");
            }
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
