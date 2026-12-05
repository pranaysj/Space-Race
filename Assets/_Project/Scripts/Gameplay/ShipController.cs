using SpaceRace.Core;
using UnityEngine;

namespace SpaceRace.Gameplay
{
    [RequireComponent(typeof(ShipMotor))]
    [RequireComponent(typeof(ShipCollisionDetector))]
    public sealed class ShipController : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private float tiltLerpSpeed = 24f;

        private ShipMotor _motor;
        private ShipCollisionDetector _collision;
        private IInputSource _input;
        private float _currentForwardSpeed = 9.5f;
        private bool _isPlaying;

        public ShipMotor Motor => _motor;
        public ShipCollisionDetector Collision => _collision;
        public float DistanceTraveled => Mathf.Max(0f, transform.position.x);

        public void BindVisualRoot(Transform root)
        {
            visualRoot = root;
        }

        public void Initialize(IInputSource inputSource, IWaveMovementStrategy movementStrategy, ShipConfigSO config)
        {
            _input = inputSource;
            _motor = GetComponent<ShipMotor>();
            _collision = GetComponent<ShipCollisionDetector>();

            float angle = config != null ? config.WaveAngleDegrees : 45f;
            float resp = config != null ? config.VerticalResponsiveness : 0f;
            tiltLerpSpeed = config != null ? config.VisualTiltLerpSpeed : 24f;

            _motor.Configure(movementStrategy, angle, resp);

            var col = GetComponent<BoxCollider2D>();
            if (col != null)
            {
                col.isTrigger = true;
                col.size = config != null ? config.ColliderSize : new Vector2(0.44f, 0.28f);
            }
        }

        public void ResetShip(Vector3 startPosition)
        {
            _isPlaying = false;
            _motor.SetActive(false);
            _motor.ResetPose(startPosition);
            _collision.SetArmed(false);
            if (visualRoot != null)
            {
                visualRoot.localRotation = Quaternion.identity;
                visualRoot.localScale = Vector3.one;
            }
            gameObject.SetActive(true);
        }

        public void SetPlaying(bool playing)
        {
            _isPlaying = playing;
            _motor.SetActive(playing);
            _collision.SetArmed(playing);
        }

        public void SetForwardSpeed(float speed)
        {
            _currentForwardSpeed = speed;
        }

        private void FixedUpdate()
        {
            if (!_isPlaying || _input == null) return;
            _motor.StepSimulation(_input.IsThrustHeld, _currentForwardSpeed, Time.fixedDeltaTime);
        }

        private void Update()
        {
            if (visualRoot == null) return;

            if (!_isPlaying)
            {
                // Subtle breathing hover while waiting in Title/Ready state
                float bob = Mathf.Sin(Time.unscaledTime * 3.2f) * 0.08f;
                visualRoot.localPosition = new Vector3(0f, bob, 0f);
                return;
            }

            visualRoot.localPosition = Vector3.zero;
            Quaternion targetRot = Quaternion.Euler(0f, 0f, _motor.CurrentHeadingDegrees);
            visualRoot.localRotation = Quaternion.Lerp(
                visualRoot.localRotation,
                targetRot,
                1f - Mathf.Exp(-tiltLerpSpeed * Time.deltaTime));
        }
    }
}
