namespace Sentinel.Enemies.FSM
{
    /// <summary>Base class for a state. Plain C# (no Unity dependency) so it can be unit tested.</summary>
    public abstract class State
    {
        public abstract string Name { get; }

        public virtual void Enter() { }
        public virtual void Tick() { }
        public virtual void Exit() { }
    }
}
