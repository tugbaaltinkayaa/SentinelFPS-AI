using UnityEngine;

namespace Sentinel.Enemies.FSM
{
    /// <summary>Common helpers for all enemy states.</summary>
    public abstract class EnemyState : State
    {
        protected readonly EnemyFSMBrain Brain;

        protected EnemyAgent Enemy => Brain.Enemy;
        protected EnemySensor Sensor => Brain.Enemy.Sensor;

        protected EnemyState(EnemyFSMBrain brain)
        {
            Brain = brain;
        }

        protected void GoTo(State next)
        {
            Brain.Machine.ChangeState(next);
        }

        /// <summary>Where to go when the player is not visible: investigate if we remember something, else patrol.</summary>
        protected State AfterLosingTarget()
        {
            return Sensor.HasLastKnownPosition ? (State)Brain.Search : Brain.Patrol;
        }
    }

    /// <summary>Walk between waypoints, pause at each one. Reacts to sight and to sound.</summary>
    public sealed class PatrolState : EnemyState
    {
        private bool waiting;
        private float waitTimer;

        public PatrolState(EnemyFSMBrain brain) : base(brain) { }
        public override string Name => "Patrol";

        public override void Enter()
        {
            Enemy.Agent.speed = Enemy.patrolSpeed;
            waiting = false;
            Enemy.MoveTo(Enemy.NextPatrolPoint());
        }

        public override void Tick()
        {
            if (Sensor.CanSeeTarget) { GoTo(Brain.Chase); return; }
            if (Sensor.HasLastKnownPosition) { GoTo(Brain.Search); return; }

            if (waiting)
            {
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f)
                {
                    waiting = false;
                    Enemy.MoveTo(Enemy.NextPatrolPoint());
                }
            }
            else if (Enemy.HasReachedDestination())
            {
                waiting = true;
                waitTimer = Random.Range(Enemy.patrolWaitMin, Enemy.patrolWaitMax);
                Enemy.Stop();
            }
        }
    }

    /// <summary>Run at the player until close enough to shoot.</summary>
    public sealed class ChaseState : EnemyState
    {
        public ChaseState(EnemyFSMBrain brain) : base(brain) { }
        public override string Name => "Chase";

        public override void Enter()
        {
            Enemy.Agent.speed = Enemy.chaseSpeed;
        }

        public override void Tick()
        {
            if (Enemy.IsLowHealth) { GoTo(Brain.Flee); return; }
            if (!Sensor.CanSeeTarget) { GoTo(AfterLosingTarget()); return; }
            if (Enemy.InAttackRange(false)) { GoTo(Brain.Attack); return; }

            Enemy.MoveTo(Sensor.Target.position);
        }
    }

    /// <summary>Stand still, face the player and shoot.</summary>
    public sealed class AttackState : EnemyState
    {
        public AttackState(EnemyFSMBrain brain) : base(brain) { }
        public override string Name => "Attack";

        public override void Enter()
        {
            Enemy.Stop();
        }

        public override void Tick()
        {
            if (Enemy.IsLowHealth) { GoTo(Brain.Flee); return; }
            if (!Sensor.CanSeeTarget) { GoTo(AfterLosingTarget()); return; }
            if (!Enemy.InAttackRange(true)) { GoTo(Brain.Chase); return; }

            Enemy.FaceTowards(Sensor.AimPoint);
            Enemy.TryShoot();
        }
    }

    /// <summary>Go to the last known position of the player, look around for a few seconds, then give up.</summary>
    public sealed class SearchState : EnemyState
    {
        private bool looking;
        private float lookTimer;
        private float scanDirection;
        private int memoryStamp;

        public SearchState(EnemyFSMBrain brain) : base(brain) { }
        public override string Name => "Search";

        public override void Enter()
        {
            Enemy.Agent.speed = Enemy.searchSpeed;
            BeginMoving();
        }

        private void BeginMoving()
        {
            memoryStamp = Sensor.MemoryStamp;
            looking = false;
            Enemy.MoveTo(Sensor.LastKnownPosition);
        }

        public override void Tick()
        {
            if (Sensor.CanSeeTarget) { GoTo(Brain.Chase); return; }
            if (Enemy.IsLowHealth) { GoTo(Brain.Flee); return; }

            // New information (another noise, an ally's call, a hit): restart the search from there.
            if (memoryStamp != Sensor.MemoryStamp) { BeginMoving(); return; }

            if (!looking)
            {
                if (Enemy.HasReachedDestination())
                {
                    looking = true;
                    lookTimer = Enemy.searchDuration;
                    scanDirection = Random.value < 0.5f ? -1f : 1f;
                    Enemy.Stop();
                }
            }
            else
            {
                lookTimer -= Time.deltaTime;
                Enemy.transform.Rotate(0f, scanDirection * 80f * Time.deltaTime, 0f);

                if (lookTimer <= 0f)
                {
                    Sensor.ClearMemory();
                    GoTo(Brain.Patrol);
                }
            }
        }
    }

    /// <summary>Run away from the player and heal until healthy enough to fight again.</summary>
    public sealed class FleeState : EnemyState
    {
        private const float RepathInterval = 1.5f;
        private float repathTimer;

        public FleeState(EnemyFSMBrain brain) : base(brain) { }
        public override string Name => "Flee";

        public override void Enter()
        {
            Enemy.Agent.speed = Enemy.fleeSpeed;
            repathTimer = RepathInterval;
            Enemy.MoveTo(Enemy.GetFleePoint());
        }

        public override void Tick()
        {
            Enemy.Recover(Time.deltaTime);

            if (Enemy.Recovered)
            {
                GoTo(AfterLosingTarget());
                return;
            }

            repathTimer -= Time.deltaTime;
            if (repathTimer <= 0f || Enemy.HasReachedDestination())
            {
                repathTimer = RepathInterval;
                Enemy.MoveTo(Enemy.GetFleePoint());
            }
        }
    }
}
