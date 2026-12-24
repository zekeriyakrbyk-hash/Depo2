using UnityEngine;

namespace NeonSprint.Native
{
    public sealed class NativeRunnerObstacle : MonoBehaviour
    {
        public bool IsPickup { get; private set; }
        public bool RequiresSlide { get; private set; }

        public void Configure(bool pickup, bool requiresSlide = false)
        {
            IsPickup = pickup;
            RequiresSlide = requiresSlide;
        }
    }
}