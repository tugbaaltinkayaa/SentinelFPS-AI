using System.Collections.Generic;

namespace Sentinel.Enemies.BehaviorTree
{
    public abstract class Composite : BTNode
    {
        protected readonly List<BTNode> Children = new List<BTNode>();

        protected Composite(string name, params BTNode[] children) : base(name)
        {
            Children.AddRange(children);
        }
    }

    /// <summary>"Try things in priority order": returns the first child result that is not Failure.</summary>
    public sealed class Selector : Composite
    {
        public Selector(string name, params BTNode[] children) : base(name, children) { }

        protected override NodeState OnTick()
        {
            foreach (BTNode child in Children)
            {
                NodeState result = child.Tick();
                if (result != NodeState.Failure) return result;
            }

            return NodeState.Failure;
        }
    }

    /// <summary>"Do all of these in order": stops at the first child that is not Success.</summary>
    public sealed class Sequence : Composite
    {
        public Sequence(string name, params BTNode[] children) : base(name, children) { }

        protected override NodeState OnTick()
        {
            foreach (BTNode child in Children)
            {
                NodeState result = child.Tick();
                if (result != NodeState.Success) return result;
            }

            return NodeState.Success;
        }
    }

    /// <summary>Flips Success and Failure of its child. Running stays Running.</summary>
    public sealed class Inverter : BTNode
    {
        private readonly BTNode child;

        public Inverter(string name, BTNode child) : base(name)
        {
            this.child = child;
        }

        protected override NodeState OnTick()
        {
            switch (child.Tick())
            {
                case NodeState.Success: return NodeState.Failure;
                case NodeState.Failure: return NodeState.Success;
                default: return NodeState.Running;
            }
        }
    }
}
