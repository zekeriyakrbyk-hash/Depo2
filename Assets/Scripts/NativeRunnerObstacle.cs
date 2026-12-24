using UnityEngine;

namespace NeonSprint.Native
{
    public sealed class NativeRunnerObstacle : MonoBehaviour
    {
        public bool IsPickup { get; private set; }
        public void Configure(bool pickup) { IsPickup = pickup; }
    }
}