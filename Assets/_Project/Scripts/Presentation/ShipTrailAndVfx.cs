using SpaceRace.Core;
using UnityEngine;

namespace SpaceRace.Presentation
{
    public sealed class ShipTrailAndVfx : MonoBehaviour
    {
        private TrailRenderer _trail;
        private ParticleSystem _crashBurst;
        private ParticleSystem _winBurst;
        private ParticleSystem _flipSpark;
        private NeonPaletteData _palette;

        public void Initialize(Transform shipTransform, NeonPaletteData palette)
        {
            _palette = palette;
            EnsureTrail(shipTransform);
            EnsureParticles(shipTransform);
        }

        public void ResetForRun()
        {
            if (_trail != null)
            {
                _trail.Clear();
                _trail.emitting = true;
            }
        }

        public void OnDirectionFlipped(Vector3 shipPosition)
        {
            if (_flipSpark != null)
            {
                _flipSpark.transform.position = shipPosition;
                _flipSpark.Emit(6);
            }
        }

        public void OnCrashed(Vector3 shipPosition)
        {
            if (_trail != null)
            {
                _trail.emitting = false;
            }
            if (_crashBurst != null)
            {
                _crashBurst.transform.position = shipPosition;
                _crashBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _crashBurst.Play();
            }
        }

        public void OnWon(Vector3 shipPosition)
        {
            if (_winBurst != null)
            {
                _winBurst.transform.position = shipPosition;
                _winBurst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                _winBurst.Play();
            }
        }

        private void EnsureTrail(Transform shipTransform)
        {
            if (shipTransform == null) return;
            _trail = shipTransform.GetComponentInChildren<TrailRenderer>();
            if (_trail == null)
            {
                var go = new GameObject("WaveTrail");
                go.transform.SetParent(shipTransform, false);
                go.transform.localPosition = new Vector3(-0.22f, 0f, 0f);
                _trail = go.AddComponent<TrailRenderer>();
            }

            _trail.time = 0.55f;
            _trail.minVertexDistance = 0.05f;
            _trail.startWidth = 0.24f;
            _trail.endWidth = 0.02f;
            _trail.numCapVertices = 2;
            _trail.sortingOrder = 5;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                _trail.material = new Material(shader);
            }

            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(_palette.ShipSecondary, 0f),
                    new GradientColorKey(_palette.ShipPrimary, 0.35f),
                    new GradientColorKey(_palette.CorridorBorder, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0.60f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
            _trail.colorGradient = gradient;
        }

        private void EnsureParticles(Transform shipTransform)
        {
            Shader spriteShader = Shader.Find("Sprites/Default");
            Material particleMat = spriteShader != null ? new Material(spriteShader) : null;
            if (particleMat != null)
            {
                particleMat.mainTexture = NeonSpriteFactory.SoftCircle.texture;
            }

            _flipSpark = CreateBurstSystem("VFX_FlipSpark", 24, 0.28f, 3.2f, 0.14f, _palette.ShipSecondary, particleMat);
            _crashBurst = CreateBurstSystem("VFX_CrashBurst", 28, 0.55f, 6.5f, 0.28f, _palette.HazardPrimary, particleMat);
            _winBurst = CreateBurstSystem("VFX_WinBurst", 42, 0.85f, 7.5f, 0.26f, _palette.GoalAccent, particleMat);

            if (shipTransform != null)
            {
                _flipSpark.transform.position = shipTransform.position;
            }
        }

        private ParticleSystem CreateBurstSystem(
            string name,
            int burstCount,
            float lifetime,
            float speed,
            float startSize,
            Color color,
            Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = lifetime;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(startSize * 0.6f, startSize);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.08f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 12;
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }
    }
}
