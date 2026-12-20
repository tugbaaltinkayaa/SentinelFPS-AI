using System.Collections.Generic;
using Sentinel.Core;
using Sentinel.Enemies.BehaviorTree;
using Sentinel.Enemies.FSM;
using UnityEngine;
using UnityEngine.AI;

namespace Sentinel.Enemies
{
    public enum AIMode
    {
        FiniteStateMachine,
        BehaviorTree
    }

    /// <summary>
    /// The enemy's "body": movement, shooting, health reactions and helpers.
    /// It contains NO decision making. The decision making lives in
    /// <see cref="EnemyFSMBrain"/> or <see cref="EnemyBTBrain"/> (only one is enabled at a time),
    /// which is what makes the two techniques easy to compare.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(EnemySensor))]
    public class EnemyAgent : MonoBehaviour
    {
        public static readonly List<EnemyAgent> All = new List<EnemyAgent>();
        public static event System.Action<EnemyAgent> AnyDied;

        public static readonly Color FsmColor = new Color(0.90f, 0.30f, 0.30f);
        public static readonly Color BtColor = new Color(0.30f, 0.55f, 1.00f);

        [Header("Brain")]
        public AIMode mode = AIMode.FiniteStateMachine;

        [Header("Movement speeds")]
        public float patrolSpeed = 2f;
        public float searchSpeed = 3.2f;
        public float chaseSpeed = 4.6f;
        public float fleeSpeed = 5.5f;

        [Header("Combat")]
        public float attackRange = 14f;
        public float attackRangeHysteresis = 1.5f;
        public float damage = 8f;
        public float fireRate = 2f;
        [Range(0f, 1f)] public float accuracy = 0.5f;
        public Vector3 muzzleOffset = new Vector3(0.35f, 1.15f, 0.8f);

        [Header("Survival")]
        [Range(0f, 1f)] public float fleeHealthThreshold = 0.25f;
        [Range(0f, 1f)] public float recoverHealthThreshold = 0.6f;
        [Tooltip("Fraction of max health regained per second while fleeing.")]
        public float fleeHealPerSecond = 0.08f;

        [Header("Awareness")]
        public float searchDuration = 4f;
        public float alertRadius = 15f;

        [Header("Patrol")]
        public PatrolRoute route;
        public float patrolWaitMin = 1f;
        public float patrolWaitMax = 3f;
        public float wanderRadius = 12f;

        [Header("Visuals")]
        public Renderer bodyRenderer;

        public NavMeshAgent Agent { get; private set; }
        public Health Health { get; private set; }
        public EnemySensor Sensor { get; private set; }

        /// <summary>Index of the last patrol waypoint this enemy visited.</summary>
        public int PatrolIndex { get; set; }

        /// <summary>Text shown above the enemy's head (written by the active brain).</summary>
        public string CurrentStateName { get; set; } = "-";

        public bool IsLowHealth => Health.Normalized <= fleeHealthThreshold;
        public bool Recovered => Health.Normalized >= recoverHealthThreshold;

        private EnemyFSMBrain fsmBrain;
        private EnemyBTBrain btBrain;
        private Vector3 homePosition;
        private Vector3 lastDestination = new Vector3(1e9f, 1e9f, 1e9f);
        private float nextShotTime;
        private Color baseColor = Color.white;
        private float flashEndTime;
        private bool modeApplied;

        private void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Health = GetComponent<Health>();
            Sensor = GetComponent<EnemySensor>();
            fsmBrain = GetComponent<EnemyFSMBrain>();
            btBrain = GetComponent<EnemyBTBrain>();

            homePosition = transform.position;
            All.Add(this);

            Health.Damaged += OnDamaged;
            Health.Died += OnDied;
            Sensor.Spotted += OnSpotted;

            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<Renderer>();
            if (bodyRenderer != null) baseColor = bodyRenderer.material.color;
        }

        private void Start()
        {
            // Enemies placed by hand in the scene (not by the spawner) pick their brain here.
            if (!modeApplied) SetMode(mode);
        }

        private void OnDestroy()
        {
            All.Remove(this);
        }

        private void Update()
        {
            if (flashEndTime > 0f && Time.time >= flashEndTime)
            {
                flashEndTime = 0f;
                if (bodyRenderer != null) bodyRenderer.material.color = baseColor;
            }
        }

        // ------------------------------------------------------------------ brain selection

        public void SetMode(AIMode newMode)
        {
            mode = newMode;
            modeApplied = true;

            if (fsmBrain != null) fsmBrain.enabled = mode == AIMode.FiniteStateMachine;
            if (btBrain != null) btBrain.enabled = mode == AIMode.BehaviorTree;

            baseColor = mode == AIMode.FiniteStateMachine ? FsmColor : BtColor;
            if (bodyRenderer != null) bodyRenderer.material.color = baseColor;
        }

        // ------------------------------------------------------------------ movement helpers

        public void MoveTo(Vector3 destination)
        {
            if (!Agent.isActiveAndEnabled || !Agent.isOnNavMesh) return;

            Agent.isStopped = false;

            bool destinationChanged = (destination - lastDestination).sqrMagnitude > 0.25f;
            if (destinationChanged || (!Agent.hasPath && !Agent.pathPending))
            {
                Agent.SetDestination(destination);
                lastDestination = destination;
            }
        }

        public void Stop()
        {
            if (Agent.isActiveAndEnabled && Agent.isOnNavMesh)
            {
                Agent.isStopped = true;
            }
        }

        public bool HasReachedDestination()
        {
            if (!Agent.isActiveAndEnabled || !Agent.isOnNavMesh) return false;
            if (Agent.pathPending) return false;
            if (Agent.remainingDistance > Agent.stoppingDistance + 0.3f) return false;
            return !Agent.hasPath || Agent.velocity.sqrMagnitude < 0.01f;
        }

        public void FaceTowards(Vector3 point, float turnSpeed = 10f)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;

            Quaternion goal = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, goal, turnSpeed * Time.deltaTime);
        }

        /// <summary>Next waypoint of the patrol route (or a random point near spawn if there is no route).</summary>
        public Vector3 NextPatrolPoint()
        {
            Vector3 point;

            if (route != null && route.Count > 0)
            {
                PatrolIndex = route.Next(PatrolIndex);
                point = route.GetPoint(PatrolIndex);
            }
            else
            {
                Vector2 offset = Random.insideUnitCircle * wanderRadius;
                point = homePosition + new Vector3(offset.x, 0f, offset.y);
            }

            return NavMesh.SamplePosition(point, out NavMeshHit hit, 4f, NavMesh.AllAreas)
                ? hit.position
                : transform.position;
        }

        /// <summary>A reachable point away from the player; tries several angles in case walls are in the way.</summary>
        public Vector3 GetFleePoint(float distance = 14f)
        {
            if (Sensor.Target == null) return transform.position;

            Vector3 away = transform.position - Sensor.Target.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -transform.forward;
            away.Normalize();

            for (int i = 0; i < 6; i++)
            {
                float angle = ((i + 1) / 2) * 35f * (i % 2 == 0 ? 1f : -1f);
                Vector3 candidate = transform.position + Quaternion.Euler(0f, angle, 0f) * away * distance;

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 3f, NavMesh.AllAreas))
                {
                    return hit.position;
                }
            }

            return transform.position;
        }

        // ------------------------------------------------------------------ combat helpers

        /// <summary>True when the player is visible and close enough to shoot. Slightly larger range once already attacking.</summary>
        public bool InAttackRange(bool alreadyAttacking)
        {
            if (Sensor.Target == null || !Sensor.CanSeeTarget) return false;

            float limit = attackRange + (alreadyAttacking ? attackRangeHysteresis : 0f);
            return Sensor.DistanceToTarget <= limit;
        }

        public bool TryShoot()
        {
            if (Time.time < nextShotTime || Sensor.Target == null || !Sensor.CanSeeTarget) return false;
            nextShotTime = Time.time + 1f / fireRate;

            Vector3 muzzle = transform.TransformPoint(muzzleOffset);
            Vector3 direction = (Sensor.AimPoint - muzzle).normalized;

            // Lower accuracy = bigger random spread (in degrees).
            float spread = Mathf.Lerp(7f, 0.6f, accuracy);
            direction = Quaternion.Euler(Random.Range(-spread, spread), Random.Range(-spread, spread), 0f) * direction;

            Vector3 end = muzzle + direction * Sensor.viewDistance;

            if (Physics.Raycast(muzzle, direction, out RaycastHit hit, Sensor.viewDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;

                // No friendly fire between enemies.
                if (hit.collider.GetComponentInParent<EnemyAgent>() == null)
                {
                    IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                    if (target != null) target.TakeDamage(damage, gameObject);
                }
            }

            Tracer.Spawn(muzzle, end, new Color(1f, 0.35f, 0.2f));
            return true;
        }

        /// <summary>Heals while hiding. Used by the flee behaviour of both brains.</summary>
        public void Recover(float deltaTime)
        {
            Health.Heal(Health.Max * fleeHealPerSecond * deltaTime);
        }

        /// <summary>Tells nearby allies where the player is.</summary>
        public void AlertNearby(float radius)
        {
            if (Sensor.Target == null) return;

            float sqrRadius = radius * radius;
            foreach (EnemyAgent other in All)
            {
                if (other == this || other.Health.IsDead) continue;
                if ((other.transform.position - transform.position).sqrMagnitude <= sqrRadius)
                {
                    other.Sensor.Alert(Sensor.Target.position);
                }
            }
        }

        // ------------------------------------------------------------------ events

        private void OnSpotted()
        {
            AlertNearby(alertRadius);
        }

        private void OnDamaged(float amount, GameObject source)
        {
            if (bodyRenderer != null)
            {
                bodyRenderer.material.color = Color.white;
                flashEndTime = Time.time + 0.08f;
            }

            // Being shot reveals where the shooter is, even from behind.
            if (source != null && !Health.IsDead)
            {
                Sensor.Alert(source.transform.position);
            }
        }

        private void OnDied(GameObject killer)
        {
            CurrentStateName = "Dead";

            if (fsmBrain != null) fsmBrain.enabled = false;
            if (btBrain != null) btBrain.enabled = false;
            Sensor.enabled = false;

            if (Agent.isActiveAndEnabled && Agent.isOnNavMesh) Agent.isStopped = true;
            Agent.enabled = false;

            Collider body = GetComponent<Collider>();
            if (body != null) body.enabled = false;

            transform.Rotate(80f, 0f, 0f); // fall forward

            All.Remove(this);
            AnyDied?.Invoke(this);
            Destroy(gameObject, 3f);
        }
    }
}
