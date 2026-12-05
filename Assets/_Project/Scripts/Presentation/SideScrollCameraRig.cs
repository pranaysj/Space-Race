using SpaceRace.Core;
using UnityEngine;

namespace SpaceRace.Presentation
{
    public sealed class SideScrollCameraRig : MonoBehaviour
    {
        [SerializeField] private float lookAheadX = 4.2f;
        [SerializeField] private float followDamping = 14f;
        [SerializeField] private float titlePanSpeed = 1.1f;
        [SerializeField] private float maxShakeOffset = 0.32f;
        [SerializeField] private float shakeDecay = 3.2f;

        private Transform _target;
        private RunState _state = RunState.Title;
        private float _trauma;
        private float _titleTime;
        private float _baseZ = -10f;

        public void Bind(Transform target, NeonPaletteData palette)
        {
            _target = target;
            _baseZ = transform.position.z;
            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.orthographic = true;
                cam.orthographicSize = 5.4f;
                cam.backgroundColor = palette.SpaceBackground;
                cam.clearFlags = CameraClearFlags.SolidColor;
            }
        }

        public void SetRunState(RunState state)
        {
            _state = state;
            if (state == RunState.Title)
            {
                _trauma = 0f;
            }
        }

        public void AddTrauma(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        private void LateUpdate()
        {
            Vector3 pos = transform.position;
            pos.z = _baseZ;

            if (_state == RunState.Title)
            {
                _titleTime += Time.unscaledDeltaTime;
                pos.x = Mathf.Sin(_titleTime * 0.35f) * titlePanSpeed + 3.5f;
                pos.y = Mathf.Cos(_titleTime * 0.25f) * 0.25f;
            }
            else if (_target != null)
            {
                float desiredX = _target.position.x + lookAheadX;
                pos.x = Mathf.Lerp(pos.x, desiredX, 1f - Mathf.Exp(-followDamping * Time.unscaledDeltaTime));
                pos.y = Mathf.Lerp(pos.y, 0f, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            }

            if (_trauma > 0.001f)
            {
                float shake = _trauma * _trauma * maxShakeOffset;
                pos.x += Random.Range(-shake, shake);
                pos.y += Random.Range(-shake, shake);
                _trauma = Mathf.Max(0f, _trauma - shakeDecay * Time.unscaledDeltaTime);
            }

            transform.position = pos;
        }
    }
}

