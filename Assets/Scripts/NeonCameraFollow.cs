using UnityEngine;

namespace NeonSprint
{
    /// <summary>Stable third-person runner camera with smoothed follow and look target.</summary>
    public sealed class NeonCameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(0f, 5.2f, 8.5f);
        public float positionSmoothTime = 0.12f;
        public float lookHeight = 1.15f;
        public float lookSmooth = 10f;
        Vector3 velocity;

        void LateUpdate()
        {
            if (!target) return;
            Vector3 desired = target.position + offset;
            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, positionSmoothTime);
            Vector3 lookPoint = target.position + Vector3.up * lookHeight;
            Quaternion desiredRotation = Quaternion.LookRotation(lookPoint - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, 1f - Mathf.Exp(-lookSmooth * Time.deltaTime));
        }
    }
}