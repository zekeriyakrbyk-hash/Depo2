using UnityEngine;

namespace NeonSprint.Native
{
    [RequireComponent(typeof(Camera))]
    public sealed class NativeRunnerCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 5.2f, -8.5f);
        [Range(1f, 20f)] public float followSharpness = 8f;
        public Vector3 lookOffset = new Vector3(0f, 1.2f, 12f);

        void LateUpdate()
        {
            if (!target) return;
            Vector3 desired = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desired,
                1f - Mathf.Exp(-followSharpness * Time.deltaTime));
            transform.rotation = Quaternion.LookRotation(
                target.position + lookOffset - transform.position, Vector3.up);
        }
    }
}