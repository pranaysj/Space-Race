using NUnit.Framework;
using SpaceRace.Core;
using UnityEngine;

namespace SpaceRace.Tests.EditMode
{
    public sealed class WaveMovementStrategyTests
    {
        [Test]
        public void ComputeStep_ThrustHeld_ClimbsAt45Degrees()
        {
            var strategy = new SharpWaveMovementStrategy();
            var input = new WaveMovementInput(true, false, 10f, 45f, 0f, -10f, 0.02f);

            WaveStepResult result = strategy.ComputeStep(in input);

            Assert.That(result.Velocity.x, Is.EqualTo(10f).Within(0.01f));
            Assert.That(result.Velocity.y, Is.EqualTo(10f).Within(0.01f));
            Assert.That(result.HeadingDegrees, Is.EqualTo(45f).Within(0.1f));
            Assert.IsTrue(result.DirectionFlipped);
        }

        [Test]
        public void ComputeStep_ThrustReleased_DivesAtMinus45Degrees()
        {
            var strategy = new SharpWaveMovementStrategy();
            var input = new WaveMovementInput(false, false, 12f, 45f, 0f, -12f, 0.02f);

            WaveStepResult result = strategy.ComputeStep(in input);

            Assert.That(result.Velocity.x, Is.EqualTo(12f).Within(0.01f));
            Assert.That(result.Velocity.y, Is.EqualTo(-12f).Within(0.01f));
            Assert.That(result.HeadingDegrees, Is.EqualTo(-45f).Within(0.1f));
            Assert.IsFalse(result.DirectionFlipped);
        }
    }
}

