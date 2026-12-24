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
            if (runner) runner.ResetRunner();
            Lives = startingLives;
            Score = 0;
            Crystals = 0;
            IsRunning = true;
        }

        void OnObstacleHit(NativeRunnerObstacle obstacle)
        {
            if (!IsRunning) return;
            Lives = Mathf.Max(0, Lives - 1);
            if (Lives == 0)
            {
                IsRunning = false;
                runner.SetControlsEnabled(false);
                if (world) world.SetRunning(false);
            }
        }

        void OnPickupCollected(NativeRunnerObstacle pickup)
        {
            if (IsRunning) Crystals++;
        }

        void OnGUI()
        {
            GUI.skin.label.fontSize = Mathf.Clamp(Screen.width / 28, 16, 28);
            GUI.skin.button.fontSize = Mathf.Clamp(Screen.width / 30, 15, 25);
            GUI.Label(new Rect(18, 16, 280, 40), "PUAN: " + Score + "   CAN: " + Lives + "   KRISTAL: " + Crystals);
            if (!IsRunning)
            {
                float w = Mathf.Min(Screen.width * .75f, 380f);
                float h = 64f;
                if (GUI.Button(new Rect((Screen.width-w)*.5f, Screen.height*.68f, w, h),
                    Lives == 0 ? "YENIDEN BASLA" : "OYUNA BASLA"))
                    StartRun();
            }
        }
    }
}