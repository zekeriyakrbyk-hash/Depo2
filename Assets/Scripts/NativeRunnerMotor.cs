using System;
using UnityEngine;

namespace NeonSprint.Native
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class NativeRunnerMotor : MonoBehaviour
    {
        [Header("Movement")]
        [Min(1f)] public float laneSpacing = 1.8f;
        [Min(1f)] public float laneSpeed = 13f;
        [Min(1f)] public float jumpImpulse = 8.5f;
        [Min(1f)] public float gravityMultiplier = 2.2f;
        [Min(.1f)] public float slideDuration = .8f;
        public int laneCount = 5;

        public event Action<NativeRunnerObstacle> ObstacleHit;
        public event Action<NativeRunnerObstacle> PickupCollected;
        public bool IsGrounded { get; private set; }
        public bool IsSliding { get; private set; }
        public int Lane { get; private set; } = 2;

        Rigidbody body;
        CapsuleCollider capsule;
        float normalHeight;
        Vector3 normalCenter;
        float slideRemaining;
        float invulnerability;
        float targetX;
        bool controlsEnabled = true;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
            body.isKinematic = false;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.constraints = RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezeRotation;
            capsule.direction = 1;
            capsule.height = 1.9f;
            capsule.radius = .38f;
            capsule.center = new Vector3(0f, .95f, 0f);
            normalHeight = capsule.height;
            normalCenter = capsule.center;
            targetX = transform.position.x;
        }

        void Update()
        {
            if (slideRemaining > 0f)
            {
                slideRemaining -= Time.deltaTime;
                if (slideRemaining <= 0f) EndSlide();
            }
            if (invulnerability > 0f) invulnerability -= Time.deltaTime;
        }

        void FixedUpdate()
        {
            if (!controlsEnabled) return;
            Vector3 p = body.position;
            float nextX = Mathf.MoveTowards(p.x, targetX, laneSpeed * Time.fixedDeltaTime);
            body.MovePosition(new Vector3(nextX, p.y, p.z));

            if (body.velocity.y < 0f)
                body.AddForce(Physics.gravity * (gravityMultiplier - 1f), ForceMode.Acceleration);

            IsGrounded = Physics.SphereCast(
                body.position + Vector3.up * .35f, .28f, Vector3.down,
                out _, .14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public void SetControlsEnabled(bool enabled)
        {
            controlsEnabled = enabled;
            if (!enabled) body.velocity = new Vector3(0f, body.velocity.y, 0f);
        }

        public void MoveLane(int direction)
        {
            if (!controlsEnabled || direction == 0) return;
            Lane = Mathf.Clamp(Lane + Math.Sign(direction), 0, laneCount - 1);
            targetX = (Lane - (laneCount - 1) * .5f) * laneSpacing;
        }

        public void Jump()
        {
            if (!controlsEnabled || !IsGrounded || IsSliding) return;
            Vector3 velocity = body.velocity;
            velocity.y = 0f;
            body.velocity = velocity;
            body.AddForce(Vector3.up * jumpImpulse, ForceMode.VelocityChange);
        }

        public void Slide()
        {
            if (!controlsEnabled || !IsGrounded || IsSliding) return;
            IsSliding = true;
            slideRemaining = slideDuration;
            capsule.height = .95f;
            capsule.center = new Vector3(0f, .48f, 0f);
        }

        void EndSlide()
        {
            capsule.height = normalHeight;
            capsule.center = normalCenter;
            IsSliding = false;
        }

        public void ResetRunner()
        {
            Lane = laneCount / 2;
            targetX = 0f;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = new Vector3(0f, 0f, 0f);
            invulnerability = 0f;
            EndSlide();
            SetControlsEnabled(true);
        }

        void OnTriggerEnter(Collider other)
        {
            var item = other.GetComponentInParent<NativeRunnerObstacle>();
            if (!item) return;

            if (item.IsPickup)
            {
                PickupCollected?.Invoke(item);
                Destroy(item.gameObject);
                return;
            }

            RegisterObstacleHit(item);
        }

        void OnCollisionEnter(Collision collision)
        {
            var item = collision.collider.GetComponentInParent<NativeRunnerObstacle>();
            if (item && !item.IsPickup) RegisterObstacleHit(item);
        }

        void RegisterObstacleHit(NativeRunnerObstacle obstacle)
        {
            if (invulnerability > 0f || !obstacle) return;
            if (obstacle.RequiresSlide && IsSliding) return;
            invulnerability = 1.1f;
            ObstacleHit?.Invoke(obstacle);
        }
    }
}