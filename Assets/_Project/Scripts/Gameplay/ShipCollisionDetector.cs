using System;
using UnityEngine;

namespace SpaceRace.Gameplay
{
    public sealed class HazardTrigger : MonoBehaviour
    {
        [SerializeField] private string hazardLabel = "Hazard";
        public string HazardLabel => hazardLabel;
    }

    public sealed class FinishGateTrigger : MonoBehaviour
    {
    }

    public sealed class ContinuousRotator : MonoBehaviour
    {
        [SerializeField] private float angularSpeedDegrees = 110f;

        public void SetAngularSpeed(float degreesPerSecond)
        {
            angularSpeedDegrees = degreesPerSecond;
        }

        private void Update()
        {
            transform.Rotate(0f, 0f, angularSpeedDegrees * Time.deltaTime);
        }
    }

    [RequireComponent(typeof(Collider2D))]
    public sealed class ShipCollisionDetector : MonoBehaviour
    {
        private bool _armed;

        public event Action HazardHit;
        public event Action FinishReached;

        public void SetArmed(bool armed)
        {
            _armed = armed;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!_armed || other == null) return;

            if (other.GetComponent<FinishGateTrigger>() != null)
            {
                _armed = false;
                FinishReached?.Invoke();
                return;
            }

            if (other.GetComponent<HazardTrigger>() != null)
            {
                _armed = false;
                HazardHit?.Invoke();
            }
        }
    }
}

