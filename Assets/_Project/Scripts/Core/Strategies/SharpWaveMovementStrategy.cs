using UnityEngine;

namespace SpaceRace.Core
{
    /// <summary>
    /// Classic Space Road / Geometry Dash Wave movement:
    /// constant forward speed with crisp diagonal climb/dive angle.
    /// </summary>
    public sealed class SharpWaveMovementStrategy : IWaveMovementStrategy
    {
        public WaveStepResult ComputeStep(in WaveMovementInput input)
        {
            float clampedAngle = Mathf.Clamp(input.WaveAngleDegrees, 15f, 70f);
            float slope = Mathf.Tan(clampedAngle * Mathf.Deg2Rad);
            float targetVy = (input.IsThrustHeld ? 1f : -1f) * input.ForwardSpeed * slope;

            float newVy = input.VerticalResponsiveness <= 0f
                ? targetVy
                : Mathf.MoveTowards(
                    input.CurrentVerticalVelocity,
                    targetVy,
                    input.VerticalResponsiveness * input.ForwardSpeed * input.DeltaTime);

            Vector2 velocity = new Vector2(input.ForwardSpeed, newVy);
            float headingDegrees = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            bool flipped = input.IsThrustHeld != input.WasThrustHeld;

            return new WaveStepResult(velocity, headingDegrees, flipped);
        }
    }
}

