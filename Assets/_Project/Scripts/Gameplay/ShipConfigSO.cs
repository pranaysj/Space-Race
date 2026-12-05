using UnityEngine;

namespace SpaceRace.Gameplay
{
    [CreateAssetMenu(fileName = "ShipConfig", menuName = "SpaceRace/Ship Config")]
    public sealed class ShipConfigSO : ScriptableObject
    {
        [Range(20f, 65f)]
        [SerializeField] private float waveAngleDegrees = 45f;

        [Min(0f)]
        [Tooltip("0 = instantaneous Space Road snap; >0 = smooth vertical transition.")]
        [SerializeField] private float verticalResponsiveness = 0f;

        [Min(0.05f)]
        [SerializeField] private float visualTiltLerpSpeed = 24f;

        [SerializeField] private Vector2 colliderSize = new Vector2(0.44f, 0.28f);

        public float WaveAngleDegrees => waveAngleDegrees;
        public float VerticalResponsiveness => verticalResponsiveness;
        public float VisualTiltLerpSpeed => visualTiltLerpSpeed;
        public Vector2 ColliderSize => colliderSize;
    }
}

