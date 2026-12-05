using NUnit.Framework;
using SpaceRace.Core;

namespace SpaceRace.Tests.EditMode
{
    public sealed class GameStateMachineTests
    {
        private sealed class SpyState : IGameState
        {
            public RunState Id { get; }
            public int EnterCount { get; private set; }
            public int ExitCount { get; private set; }
            public int TickCount { get; private set; }

            public SpyState(RunState id) => Id = id;
            public void Enter() => EnterCount++;
            public void Tick(float deltaTime) => TickCount++;
            public void Exit() => ExitCount++;
        }

        [Test]
        public void Initialize_EntersInitialState_AndFiresEvent()
        {
            var fsm = new GameStateMachine();
            var title = new SpyState(RunState.Title);
            fsm.RegisterState(title);

            RunState observedNext = RunState.Lost;
            fsm.OnTransitioned += (_, next) => observedNext = next;

            fsm.Initialize(RunState.Title);

            Assert.AreEqual(RunState.Title, fsm.CurrentStateId);
            Assert.AreEqual(1, title.EnterCount);
            Assert.AreEqual(RunState.Title, observedNext);
        }

        [Test]
        public void TransitionTo_ExitsPreviousAndEntersNext()
        {
            var fsm = new GameStateMachine();
            var title = new SpyState(RunState.Title);
            var playing = new SpyState(RunState.Playing);
            fsm.RegisterState(title);
            fsm.RegisterState(playing);

            fsm.Initialize(RunState.Title);
            bool changed = fsm.TransitionTo(RunState.Playing);

            Assert.IsTrue(changed);
            Assert.AreEqual(RunState.Playing, fsm.CurrentStateId);
            Assert.AreEqual(1, title.ExitCount);
            Assert.AreEqual(1, playing.EnterCount);
        }

        [Test]
        public void TransitionTo_SameState_ReturnsFalse()
        {
            var fsm = new GameStateMachine();
            var playing = new SpyState(RunState.Playing);
            fsm.RegisterState(playing);
            fsm.Initialize(RunState.Playing);

            bool changed = fsm.TransitionTo(RunState.Playing);

            Assert.IsFalse(changed);
            Assert.AreEqual(1, playing.EnterCount);
            Assert.AreEqual(0, playing.ExitCount);
        }
    }
}

