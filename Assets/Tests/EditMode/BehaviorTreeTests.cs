using NUnit.Framework;
using Sentinel.Enemies.BehaviorTree;

namespace Sentinel.Tests
{
    public class BehaviorTreeTests
    {
        private static BTNode Leaf(NodeState result, System.Action onTick = null)
        {
            return new ActionNode("leaf", () =>
            {
                onTick?.Invoke();
                return result;
            });
        }

        [Test]
        public void Selector_ReturnsFirstResultThatIsNotFailure()
        {
            var selector = new Selector("s", Leaf(NodeState.Failure), Leaf(NodeState.Running), Leaf(NodeState.Success));
            Assert.AreEqual(NodeState.Running, selector.Tick());
        }

        [Test]
        public void Selector_FailsWhenAllChildrenFail()
        {
            var selector = new Selector("s", Leaf(NodeState.Failure), Leaf(NodeState.Failure));
            Assert.AreEqual(NodeState.Failure, selector.Tick());
        }

        [Test]
        public void Selector_DoesNotTickChildrenAfterSuccess()
        {
            int ticks = 0;
            var selector = new Selector("s", Leaf(NodeState.Success), Leaf(NodeState.Success, () => ticks++));
            selector.Tick();
            Assert.AreEqual(0, ticks);
        }

        [Test]
        public void Sequence_SucceedsWhenAllChildrenSucceed()
        {
            var sequence = new Sequence("s", Leaf(NodeState.Success), Leaf(NodeState.Success));
            Assert.AreEqual(NodeState.Success, sequence.Tick());
        }

        [Test]
        public void Sequence_StopsAtFirstFailure()
        {
            int ticks = 0;
            var sequence = new Sequence("s", Leaf(NodeState.Success), Leaf(NodeState.Failure), Leaf(NodeState.Success, () => ticks++));
            Assert.AreEqual(NodeState.Failure, sequence.Tick());
            Assert.AreEqual(0, ticks);
        }

        [Test]
        public void Sequence_PropagatesRunning()
        {
            var sequence = new Sequence("s", Leaf(NodeState.Success), Leaf(NodeState.Running));
            Assert.AreEqual(NodeState.Running, sequence.Tick());
        }

        [Test]
        public void Inverter_FlipsSuccessAndFailureButNotRunning()
        {
            Assert.AreEqual(NodeState.Failure, new Inverter("i", Leaf(NodeState.Success)).Tick());
            Assert.AreEqual(NodeState.Success, new Inverter("i", Leaf(NodeState.Failure)).Tick());
            Assert.AreEqual(NodeState.Running, new Inverter("i", Leaf(NodeState.Running)).Tick());
        }

        [Test]
        public void ConditionNode_MapsBoolToSuccessOrFailure()
        {
            Assert.AreEqual(NodeState.Success, new ConditionNode("c", () => true).Tick());
            Assert.AreEqual(NodeState.Failure, new ConditionNode("c", () => false).Tick());
        }

        [Test]
        public void Tree_IsReevaluatedFromTheRoot_SoHigherPriorityBranchesCanInterrupt()
        {
            bool enemyVisible = false;
            string active = null;

            var tree = new Selector("root",
                new Sequence("combat",
                    new ConditionNode("visible?", () => enemyVisible),
                    new ActionNode("attack", () => { active = "attack"; return NodeState.Running; })),
                new ActionNode("patrol", () => { active = "patrol"; return NodeState.Running; }));

            tree.Tick();
            Assert.AreEqual("patrol", active);

            enemyVisible = true;
            tree.Tick();
            Assert.AreEqual("attack", active);

            enemyVisible = false;
            tree.Tick();
            Assert.AreEqual("patrol", active);
        }

        [Test]
        public void LastResult_RecordsTheMostRecentTick()
        {
            var node = new ConditionNode("c", () => true);
            Assert.AreEqual(NodeState.Success, node.Tick());
            Assert.AreEqual(NodeState.Success, node.LastResult);
        }
    }
}
