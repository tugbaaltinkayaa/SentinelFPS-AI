using UnityEngine;

namespace Sentinel.Enemies.BehaviorTree
{
    /// <summary>
    /// Decision making with a Behavior Tree.
    ///
    /// The tree is re-evaluated from the root every frame ("reactive" tree), so higher priority
    /// branches (flee, combat) can interrupt lower priority ones (patrol) at any time.
    ///
    ///   Selector (Root)
    ///   ├─ Sequence Flee        [ShouldFlee?]  → Flee
    ///   ├─ Sequence Combat      [CanSeePlayer?]
    ///   │    └─ Selector Engage
    ///   │         ├─ Sequence Shoot  [InAttackRange?] → Attack
    ///   │         └─ Chase
    ///   ├─ Sequence Investigate [HasLead?]     → Search
    ///   └─ Patrol
    ///
    /// Leaves keep small bits of state (timers, "have I just started this action?") in this class,
    /// which is the usual price of a stateless reactive tree.
    /// </summary>
    [RequireComponent(typeof(EnemyAgent))]
    public class EnemyBTBrain : MonoBehaviour
    {
        private const float FleeRepathInterval = 1.5f;

        private EnemyAgent enemy;
        private EnemySensor sensor;
        private BTNode root;

        // Which leaf ran last frame; used to run "Enter" logic once when a leaf becomes active.
        private string activeLeaf = string.Empty;

        // Hysteresis flags
        private bool fleeing;
        private bool wasAttacking;

        // Patrol leaf state
        private bool patrolWaiting;
        private float patrolTimer;

        // Search leaf state
        private bool searchLooking;
        private float searchTimer;
        private float scanDirection;
        private int searchStamp;

        // Flee leaf state
        private float fleeRepathTimer;

        public BTNode Root => root;

        private void Awake()
        {
            enemy = GetComponent<EnemyAgent>();
            sensor = GetComponent<EnemySensor>();
            root = BuildTree();
        }

        private void OnEnable()
        {
            activeLeaf = string.Empty;
            fleeing = false;
        }

        private void Update()
        {
            root.Tick();
        }

        private BTNode BuildTree()
        {
            return new Selector("Root",
                new Sequence("Flee",
                    new ConditionNode("ShouldFlee?", ShouldFlee),
                    new ActionNode("Flee", Flee)),

                new Sequence("Combat",
                    new ConditionNode("CanSeePlayer?", () => sensor.CanSeeTarget),
                    new Selector("Engage",
                        new Sequence("Shoot",
                            new ConditionNode("InAttackRange?", () => enemy.InAttackRange(wasAttacking)),
                            new ActionNode("Attack", Attack)),
                        new ActionNode("Chase", Chase))),

                new Sequence("Investigate",
                    new ConditionNode("HasLead?", () => sensor.HasLastKnownPosition),
                    new ActionNode("Search", Search)),

                new ActionNode("Patrol", Patrol));
        }

        /// <summary>Returns true the first frame a leaf becomes the active one.</summary>
        private bool Enter(string leaf)
        {
            if (activeLeaf == leaf) return false;

            activeLeaf = leaf;
            wasAttacking = leaf == "Attack";
            enemy.CurrentStateName = "BT: " + leaf;
            return true;
        }

        // ------------------------------------------------------------------ conditions

        private bool ShouldFlee()
        {
            // Hysteresis: start fleeing when low, stop only once recovered.
            if (!fleeing && enemy.IsLowHealth) fleeing = true;
            else if (fleeing && enemy.Recovered) fleeing = false;
            return fleeing;
        }

        // ------------------------------------------------------------------ actions

        private NodeState Flee()
        {
            if (Enter("Flee"))
            {
                enemy.Agent.speed = enemy.fleeSpeed;
                fleeRepathTimer = FleeRepathInterval;
                enemy.MoveTo(enemy.GetFleePoint());
            }

            enemy.Recover(Time.deltaTime);

            fleeRepathTimer -= Time.deltaTime;
            if (fleeRepathTimer <= 0f || enemy.HasReachedDestination())
            {
                fleeRepathTimer = FleeRepathInterval;
                enemy.MoveTo(enemy.GetFleePoint());
            }

            return NodeState.Running;
        }

        private NodeState Attack()
        {
            if (Enter("Attack"))
            {
                enemy.Stop();
            }

            enemy.FaceTowards(sensor.AimPoint);
            enemy.TryShoot();
            return NodeState.Running;
        }

        private NodeState Chase()
        {
            if (Enter("Chase"))
            {
                enemy.Agent.speed = enemy.chaseSpeed;
            }

            enemy.MoveTo(sensor.Target.position);
            return NodeState.Running;
        }

        private NodeState Search()
        {
            if (Enter("Search"))
            {
                enemy.Agent.speed = enemy.searchSpeed;
                BeginSearch();
            }

            // New information (another noise, an ally's call, a hit): restart the search from there.
            if (searchStamp != sensor.MemoryStamp)
            {
                BeginSearch();
            }

            if (!searchLooking)
            {
                if (enemy.HasReachedDestination())
                {
                    searchLooking = true;
                    searchTimer = enemy.searchDuration;
                    scanDirection = Random.value < 0.5f ? -1f : 1f;
                    enemy.Stop();
                }
            }
            else
            {
                searchTimer -= Time.deltaTime;
                enemy.transform.Rotate(0f, scanDirection * 80f * Time.deltaTime, 0f);

                if (searchTimer <= 0f)
                {
                    sensor.ClearMemory();
                    return NodeState.Success; // nothing found; next frame falls through to Patrol
                }
            }

            return NodeState.Running;
        }

        private void BeginSearch()
        {
            searchStamp = sensor.MemoryStamp;
            searchLooking = false;
            enemy.MoveTo(sensor.LastKnownPosition);
        }

        private NodeState Patrol()
        {
            if (Enter("Patrol"))
            {
                enemy.Agent.speed = enemy.patrolSpeed;
                patrolWaiting = false;
                enemy.MoveTo(enemy.NextPatrolPoint());
            }

            if (patrolWaiting)
            {
                patrolTimer -= Time.deltaTime;
                if (patrolTimer <= 0f)
                {
                    patrolWaiting = false;
                    enemy.MoveTo(enemy.NextPatrolPoint());
                }
            }
            else if (enemy.HasReachedDestination())
            {
                patrolWaiting = true;
                patrolTimer = Random.Range(enemy.patrolWaitMin, enemy.patrolWaitMax);
                enemy.Stop();
            }

            return NodeState.Running;
        }
    }
}
