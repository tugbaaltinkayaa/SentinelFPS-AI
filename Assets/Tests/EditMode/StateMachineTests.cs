using System.Collections.Generic;
using NUnit.Framework;
using Sentinel.Enemies.FSM;

namespace Sentinel.Tests
{
    public class StateMachineTests
    {
        private sealed class LoggingState : State
        {
            private readonly string name;
            private readonly List<string> log;

            public LoggingState(string name, List<string> log)
            {
                this.name = name;
                this.log = log;
            }

            public override string Name => name;
            public override void Enter() => log.Add(name + ":enter");
            public override void Tick() => log.Add(name + ":tick");
            public override void Exit() => log.Add(name + ":exit");
        }

        [Test]
        public void ChangeState_CallsExitBeforeEnter()
        {
            var log = new List<string>();
            var machine = new StateMachine();
            var a = new LoggingState("A", log);
            var b = new LoggingState("B", log);

            machine.ChangeState(a);
            machine.ChangeState(b);

            CollectionAssert.AreEqual(new[] { "A:enter", "A:exit", "B:enter" }, log);
            Assert.AreSame(b, machine.Current);
            Assert.AreSame(a, machine.Previous);
        }

        [Test]
        public void ChangeState_ToTheCurrentStateOrNull_DoesNothing()
        {
            var log = new List<string>();
            var machine = new StateMachine();
            var a = new LoggingState("A", log);

            Assert.IsTrue(machine.ChangeState(a));
            Assert.IsFalse(machine.ChangeState(a));
            Assert.IsFalse(machine.ChangeState(null));

            CollectionAssert.AreEqual(new[] { "A:enter" }, log);
        }

        [Test]
        public void Tick_IsForwardedToTheCurrentState()
        {
            var log = new List<string>();
            var machine = new StateMachine();
            machine.ChangeState(new LoggingState("A", log));

            machine.Tick();
            machine.Tick();

            CollectionAssert.AreEqual(new[] { "A:enter", "A:tick", "A:tick" }, log);
        }

        [Test]
        public void Tick_WithoutAState_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => new StateMachine().Tick());
        }

        [Test]
        public void StateChanged_ReportsOldAndNewState()
        {
            var log = new List<string>();
            var machine = new StateMachine();
            var a = new LoggingState("A", log);
            var b = new LoggingState("B", log);

            State seenOld = null;
            State seenNew = null;
            machine.StateChanged += (oldState, newState) => { seenOld = oldState; seenNew = newState; };

            machine.ChangeState(a);
            machine.ChangeState(b);

            Assert.AreSame(a, seenOld);
            Assert.AreSame(b, seenNew);
        }
    }
}
