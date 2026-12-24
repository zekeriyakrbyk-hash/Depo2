using UnityEngine;

namespace NeonSprint
{
    /// <summary>
    /// Timed runner abilities used by the Unity gameplay loop.
    /// Keeps temporary gameplay state out of UI and rendering code.
    /// </summary>
    public sealed class NeonRunnerAbilities : MonoBehaviour
    {
        [Min(0.1f)] public float slideDuration = 0.72f;
        [Min(0f)] public float magnetDuration = 10f;
        [Min(0f)] public float shoeShieldDuration = 5f;
        [Min(1f)] public float flightDuration = 4f;

        public bool IsSliding { get; private set; }
        public bool MagnetActive => magnetTimer > 0f;
        public bool ShoeShieldActive => shoeShieldTimer > 0f;
        public float MagnetRemaining => magnetTimer;

        float slideTimer;
        float magnetTimer;
        float shoeShieldTimer;
        float flightTimer;
        NeonRunnerController runner;
        Transform visualRoot;

        void Awake()
        {
            visualRoot = transform.Find("RunnerVisual");
            runner = GetComponent<NeonRunnerController>();
        }

        public void Tick(float deltaTime)
        {
            float dt = Mathf.Max(0f, deltaTime);
            if (slideTimer > 0f)
            {
                slideTimer = Mathf.Max(0f, slideTimer - dt);
                IsSliding = slideTimer > 0f;
            }
            magnetTimer = Mathf.Max(0f, magnetTimer - dt);
            shoeShieldTimer = Mathf.Max(0f, shoeShieldTimer - dt);
            flightTimer = Mathf.Max(0f, flightTimer - dt);
            if (runner) runner.SetFlightMode(flightTimer > 0f);
            if (visualRoot)
            {
                Vector3 targetScale = IsSliding ? new Vector3(1f, 0.58f, 1f) : Vector3.one;
                visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetScale, 1f - Mathf.Exp(-18f * dt));
                Vector3 targetPosition = IsSliding ? new Vector3(0f, 0.22f, 0f) : Vector3.zero;
                visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, targetPosition, 1f - Mathf.Exp(-18f * dt));
            }
        }

        public void BeginSlide()
        {
            slideTimer = Mathf.Max(slideTimer, slideDuration);
            IsSliding = true;
        }

        public void ActivateMagnet()
        {
            magnetTimer = Mathf.Max(magnetTimer, magnetDuration);
        }

        public void ActivateLongJump()
        {
            if (runner) runner.EnableNextLongJump();
        }

        public void ActivateFlight()
        {
            flightTimer = Mathf.Max(flightTimer, flightDuration);
        }

        public void ActivateShoeShield()
        {
            shoeShieldTimer = Mathf.Max(shoeShieldTimer, shoeShieldDuration);
        }

        public void ResetAbilities()
        {
            slideTimer = magnetTimer = shoeShieldTimer = flightTimer = 0f;
            if (runner) runner.SetFlightMode(false);
            IsSliding = false;
        }
    }
}
