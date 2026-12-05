using System;
using System.Collections.Generic;

namespace SpaceRace.Core
{
    public interface IGameState
    {
        RunState Id { get; }
        void Enter();
        void Tick(float deltaTime);
        void Exit();
    }

    public sealed class GameStateMachine
    {
        private readonly Dictionary<RunState, IGameState> _states = new();
        private IGameState _current;

        public RunState CurrentStateId => _current?.Id ?? RunState.Title;
        public event Action<RunState, RunState> OnTransitioned;

        public void RegisterState(IGameState state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            _states[state.Id] = state;
        }

        public void Initialize(RunState initialState)
        {
            if (!_states.TryGetValue(initialState, out var next))
            {
                throw new InvalidOperationException($"State '{initialState}' is not registered.");
            }

            _current = next;
            _current.Enter();
            OnTransitioned?.Invoke(initialState, initialState);
        }

        public bool TransitionTo(RunState nextState)
        {
            if (_current != null && _current.Id == nextState)
            {
                return false;
            }

            if (!_states.TryGetValue(nextState, out var next))
            {
                throw new InvalidOperationException($"State '{nextState}' is not registered.");
            }

            RunState previousId = _current?.Id ?? nextState;
            _current?.Exit();
            _current = next;
            _current.Enter();
            OnTransitioned?.Invoke(previousId, nextState);
            return true;
        }

        public void Tick(float deltaTime)
        {
            _current?.Tick(deltaTime);
        }
    }
}

