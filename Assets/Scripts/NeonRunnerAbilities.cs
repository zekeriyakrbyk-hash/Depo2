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

        public bool IsSliding { get; private set; }
        public bool MagnetActive => magnetTimer > 0f;
        public bool ShoeShieldActive => shoeShieldTimer > 0f;
        public float MagnetRemaining => magnetTimer;

        float slideTimer;
        float magnetTimer;
        float shoeShieldTimer;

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

        public void ActivateShoeShield()
        {
            shoeShieldTimer = Mathf.Max(shoeShieldTimer, shoeShieldDuration);
        }

        public void ResetAbilities()
        {
            slideTimer = magnetTimer = shoeShieldTimer = 0f;
            IsSliding = false;
        }
    }
}
