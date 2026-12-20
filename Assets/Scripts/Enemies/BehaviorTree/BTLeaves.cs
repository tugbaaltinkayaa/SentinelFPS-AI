using System;

namespace Sentinel.Enemies.BehaviorTree
{
    /// <summary>Leaf that asks a yes/no question: Success if true, Failure if false.</summary>
    public sealed class ConditionNode : BTNode
    {
        private readonly Func<bool> condition;

        public ConditionNode(string name, Func<bool> condition) : base(name)
        {
            this.condition = condition;
        }

        protected override NodeState OnTick()
        {
            return condition() ? NodeState.Success : NodeState.Failure;
        }
    }

    /// <summary>Leaf that does something and reports Success / Failure / Running.</summary>
    public sealed class ActionNode : BTNode
    {
        private readonly Func<NodeState> action;

        public ActionNode(string name, Func<NodeState> action) : base(name)
        {
            this.action = action;
        }

        protected override NodeState OnTick()
        {
            return action();
        }
    }
}
