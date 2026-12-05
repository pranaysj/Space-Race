using System;
using SpaceRace.Core;
using UnityEngine;

namespace SpaceRace.Gameplay
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ShipMotor : MonoBehaviour
    {
        private Rigidbody2D _rb;
        private IWaveMovementStrategy _movementStrategy;
        private float _waveAngleDegrees = 45f;
        private float _verticalResponsiveness;
        private bool _wasHeld;
        private bool _active;

        public float CurrentHeadingDegrees { get; private set; }
        public Vector2 CurrentVelocity => _rb != null ? _rb.linearVelocity : Vector2.zero;

        public event Action<bool> DirectionFlipped;

        public void Configure(IWaveMovementStrategy strategy, float waveAngleDegrees, float verticalResponsiveness)
        {
            _movementStrategy = strategy ?? new SharpWaveMovementStrategy();
            _waveAngleDegrees = waveAngleDegrees;
            _verticalResponsiveness = verticalResponsiveness;
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.useFullKinematicContacts = true;
            _rb.gravityScale = 0f;
            _rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        public void SetActive(bool active)
        {
            _active = active;
            if (!active && _rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        public void ResetPose(Vector3 startPosition)
        {
            _wasHeld = false;
            CurrentHeadingDegrees = 0f;
            transform.position = startPosition;
            transform.rotation = Quaternion.identity;
            if (_rb != null)
            {
                _rb.position = startPosition;
                _rb.linearVelocity = Vector2.zero;
            }
        }

        public void StepSimulation(bool isThrustHeld, float forwardSpeed, float deltaTime)
        {
            if (!_active || _rb == null || _movementStrategy == null)
            {
                return;
            }

            var input = new WaveMovementInput(
                isThrustHeld,
                _wasHeld,
                forwardSpeed,
                _waveAngleDegrees,
                _verticalResponsiveness,
                _rb.linearVelocity.y,
                deltaTime);

            WaveStepResult result = _movementStrategy.ComputeStep(in input);
            _rb.linearVelocity = result.Velocity;
            CurrentHeadingDegrees = result.HeadingDegrees;
            _wasHeld = isThrustHeld;

            if (result.DirectionFlipped)
            {
                DirectionFlipped?.Invoke(isThrustHeld);
            }
        }
    }
}

