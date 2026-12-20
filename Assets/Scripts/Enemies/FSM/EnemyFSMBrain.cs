using UnityEngine;

namespace Sentinel.Enemies.FSM
{
    /// <summary>
    /// Decision making with a Finite State Machine.
    /// Each behaviour is an object (see EnemyStates.cs) that knows when to hand over to another state.
    /// </summary>
    [RequireComponent(typeof(EnemyAgent))]
    public class EnemyFSMBrain : MonoBehaviour
    {
        public EnemyAgent Enemy { get; private set; }
        public StateMachine Machine { get; private set; }

        public PatrolState Patrol { get; private set; }
        public ChaseState Chase { get; private set; }
        public AttackState Attack { get; private set; }
        public SearchState Search { get; private set; }
        public FleeState Flee { get; private set; }

        private void Awake()
        {
            Enemy = GetComponent<EnemyAgent>();
            Machine = new StateMachine();

            Patrol = new PatrolState(this);
            Chase = new ChaseState(this);
            Attack = new AttackState(this);
            Search = new SearchState(this);
            Flee = new FleeState(this);

            Machine.StateChanged += (oldState, newState) => Enemy.CurrentStateName = "FSM: " + newState.Name;
        }

        private void OnEnable()
        {
            Machine.ChangeState(Patrol);
        }

        private void Update()
        {
            Machine.Tick();
        }
    }
}
