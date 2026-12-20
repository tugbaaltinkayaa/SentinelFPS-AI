namespace Sentinel.Enemies.BehaviorTree
{
    public enum NodeState
    {
        Success,
        Failure,
        Running
    }

    /// <summary>Base class of every node. Plain C# (no Unity dependency) so it can be unit tested.</summary>
    public abstract class BTNode
    {
        public string Name { get; }

        /// <summary>Result of the last tick; handy for debugging.</summary>
        public NodeState LastResult { get; private set; }

        protected BTNode(string name)
        {
            Name = name;
        }

        public NodeState Tick()
        {
            LastResult = OnTick();
            return LastResult;
        }

        protected abstract NodeState OnTick();
    }
}
