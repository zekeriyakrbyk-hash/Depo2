using UnityEngine;

namespace NeonSprint.Native
{
    public sealed class NativeRunnerGame : MonoBehaviour
    {
        public NativeRunnerMotor runner;
        public NativeRunnerWorld world;
        public int startingLives = 2;
        public int Lives { get; private set; }
        public int Score { get; private set; }
        public int Crystals { get; private set; }
        public bool IsRunning { get; private set; }
        public bool HasStartedRun { get; private set; }

        void Awake()
        {
            if (!runner) runner = FindObjectOfType<NativeRunnerMotor>();
            if (!world) world = FindObjectOfType<NativeRunnerWorld>();
            if (runner)
            {
                runner.ObstacleHit += OnObstacleHit;
                runner.PickupCollected += OnPickupCollected;
            }
        }

        void OnDestroy()
        {
            if (runner)
            {
                runner.ObstacleHit -= OnObstacleHit;
                runner.PickupCollected -= OnPickupCollected;
            }
        }

        void Update()
        {
            if (!IsRunning) return;
            if (world) Score += Mathf.RoundToInt(world.Speed * Time.deltaTime);
        }

        public void StartRun()
        {
            if (world) { world.ResetWorld(); world.SetRunning(true); }
            if (runner) { runner.ResetRunner(); runner.SetControlsEnabled(true); }
            Lives = startingLives;
            Score = 0;
            Crystals = 0;
            HasStartedRun = true;
            IsRunning = true;
        }

        public void PauseRun()
        {
            if (!IsRunning) return;
            IsRunning = false;
            if (runner) runner.SetControlsEnabled(false);
            if (world) world.SetRunning(false);
        }

        public void ResumeRun()
        {
            if (IsRunning || Lives <= 0) return;
            IsRunning = true;
            if (runner) runner.SetControlsEnabled(true);
            if (world) world.SetRunning(true);
        }

        public void ReturnToMenu()
        {
            PauseRun();
            HasStartedRun = false;
        }

        void OnObstacleHit(NativeRunnerObstacle obstacle)
        {
            if (!IsRunning) return;
            Lives = Mathf.Max(0, Lives - 1);
            if (Lives == 0)
            {
                IsRunning = false;
                if (runner) runner.SetControlsEnabled(false);
                if (world) world.SetRunning(false);
            }
        }

        void OnPickupCollected(NativeRunnerObstacle pickup)
        {
            if (IsRunning) Crystals++;
        }

        void OnGUI()
        {
            if (!IsRunning) return;
            GUI.skin.label.fontSize = Mathf.Clamp(Screen.width / 30, 16, 26);
            GUI.Label(new Rect(16, 14, Mathf.Min(Screen.width - 32, 430), 42),
                "PUAN: " + Score + "   CAN: " + Lives + "   KRİSTAL: " + Crystals);
        }
    }
}