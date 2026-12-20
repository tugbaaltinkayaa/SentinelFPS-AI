namespace Sentinel.Enemies.FSM
{
    /// <summary>Holds the current state and guarantees Exit() / Enter() are called in the right order.</summary>
    public class StateMachine
    {
        public State Current { get; private set; }
        public State Previous { get; private set; }

        /// <summary>Raised after a transition with (old state, new state). The old state is null on the first transition.</summary>
        public event System.Action<State, State> StateChanged;

        /// <returns>True if a transition happened.</returns>
        public bool ChangeState(State next)
        {
            if (next == null || ReferenceEquals(next, Current)) return false;

            State old = Current;
            old?.Exit();

            Previous = old;
            Current = next;
            next.Enter();

            StateChanged?.Invoke(old, next);
            return true;
        }

        public void Tick()
        {
            Current?.Tick();
        }
    }
}
