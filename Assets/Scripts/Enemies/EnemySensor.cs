using Sentinel.Core;
using UnityEngine;

namespace Sentinel.Enemies
{
    /// <summary>
    /// Perception shared by both AI brains: vision cone + line of sight, hearing, and a short memory.
    /// The brains never look at the player directly; they only ask the sensor.
    /// </summary>
    public class EnemySensor : MonoBehaviour
    {
        [Header("Vision")]
        public float viewDistance = 28f;
        [Range(20f, 180f)] public float viewAngle = 110f;
        [Tooltip("Inside this radius the enemy notices the player even behind its back (if not blocked by a wall).")]
        public float closeRange = 3f;
        public float eyeHeight = 1.6f;

        [Header("Hearing")]
        public float hearingMultiplier = 1f;

        [Header("Performance")]
        [SerializeField] private float senseInterval = 0.1f;

        private const float TargetAimHeight = 1.1f;

        private Health targetHealth;
        private float senseTimer;

        public Transform Target { get; private set; }
        public bool CanSeeTarget { get; private set; }
        public float DistanceToTarget { get; private set; } = float.PositiveInfinity;

        public bool HasLastKnownPosition { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }
        public float TimeSinceSeen { get; private set; } = float.PositiveInfinity;

        /// <summary>Increases every time the enemy receives NEW information (noise, ally call, being shot).</summary>
        public int MemoryStamp { get; private set; }

        public Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;
        public Vector3 AimPoint => Target != null ? Target.position + Vector3.up * TargetAimHeight : transform.position;

        /// <summary>Raised the moment the enemy goes from "not seeing" to "seeing" the player.</summary>
        public event System.Action Spotted;

        private void OnEnable()
        {
            NoiseSystem.NoiseEmitted += OnNoise;
        }

        private void OnDisable()
        {
            NoiseSystem.NoiseEmitted -= OnNoise;
        }

        private void Start()
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                Target = player.transform;
                targetHealth = player.GetComponent<Health>();
            }
        }

        private void Update()
        {
            if (!CanSeeTarget)
            {
                TimeSinceSeen += Time.deltaTime;
            }

            senseTimer -= Time.deltaTime;
            if (senseTimer > 0f) return;
            senseTimer = senseInterval;

            Sense();
        }

        private void Sense()
        {
            bool seen = false;
            DistanceToTarget = float.PositiveInfinity;

            bool targetAlive = Target != null && (targetHealth == null || !targetHealth.IsDead);

            if (targetAlive)
            {
                Vector3 eye = EyePosition;
                Vector3 toTarget = AimPoint - eye;
                float distance = toTarget.magnitude;
                DistanceToTarget = distance;

                if (distance <= viewDistance && distance > 0.01f)
                {
                    Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
                    bool insideCone = flat.sqrMagnitude < 0.0001f ||
                                      Vector3.Angle(transform.forward, flat) <= viewAngle * 0.5f;

                    if (insideCone || distance <= closeRange)
                    {
                        seen = HasLineOfSight(eye, toTarget / distance, distance);
                    }
                }
            }
            else if (HasLastKnownPosition && Target != null)
            {
                // Player is dead: forget about them.
                ClearMemory();
            }

            bool wasSeen = CanSeeTarget;
            CanSeeTarget = seen;

            if (seen)
            {
                LastKnownPosition = Target.position;
                HasLastKnownPosition = true;
                TimeSinceSeen = 0f;

                if (!wasSeen)
                {
                    Spotted?.Invoke();
                }
            }
        }

        private bool HasLineOfSight(Vector3 eye, Vector3 direction, float distance)
        {
            if (Physics.Raycast(eye, direction, out RaycastHit hit, distance + 0.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                return hit.transform == Target || hit.transform.IsChildOf(Target);
            }

            return true;
        }

        private void OnNoise(Vector3 position, float radius)
        {
            Vector3 delta = position - transform.position;
            delta.y = 0f;

            if (delta.magnitude <= radius * hearingMultiplier)
            {
                Alert(position);
            }
        }

        /// <summary>Tells the enemy "something happened over there" (noise, ally call, hit from a direction).</summary>
        public void Alert(Vector3 position)
        {
            LastKnownPosition = position;
            HasLastKnownPosition = true;
            MemoryStamp++;
        }

        public void ClearMemory()
        {
            HasLastKnownPosition = false;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 eye = EyePosition;
            float half = viewAngle * 0.5f;

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(eye, eye + Quaternion.Euler(0f, -half, 0f) * transform.forward * viewDistance);
            Gizmos.DrawLine(eye, eye + Quaternion.Euler(0f, half, 0f) * transform.forward * viewDistance);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, closeRange);

            if (HasLastKnownPosition)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(LastKnownPosition, 0.5f);
            }
        }
    }
}
