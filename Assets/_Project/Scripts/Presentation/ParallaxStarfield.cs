using System.Collections.Generic;
using SpaceRace.Core;
using UnityEngine;

namespace SpaceRace.Presentation
{
    /// <summary>
    /// Renders scrolling neon stars/grid specks in world space relative to the camera
    /// so speed and Title idle pan remain readable at any position.
    /// </summary>
    public sealed class ParallaxStarfield : MonoBehaviour
    {
        private readonly struct StarNode
        {
            public readonly Transform Transform;
            public readonly float Parallax;
            public readonly Vector2 BaseOffset;

            public StarNode(Transform transform, float parallax, Vector2 baseOffset)
            {
                Transform = transform;
                Parallax = parallax;
                BaseOffset = baseOffset;
            }
        }

        private readonly List<StarNode> _stars = new();
        private Transform _cameraTransform;
        private const float SpanX = 28f;
        private const float SpanY = 12f;

        public void Initialize(Transform cameraTransform, NeonPaletteData palette, int count = 48)
        {
            _cameraTransform = cameraTransform;
            if (_stars.Count > 0) return;

            var rng = new System.Random(9001);
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"Star_{i:00}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = NeonSpriteFactory.SoftCircle;
                sr.sortingOrder = -20;

                float layer = (i % 3) switch
                {
                    0 => 0.15f,
                    1 => 0.32f,
                    _ => 0.55f
                };

                float scale = Mathf.Lerp(0.08f, 0.22f, layer);
                go.transform.localScale = new Vector3(scale, scale, 1f);
                Color tint = Color.Lerp(palette.UiTextSecondary, palette.ShipPrimary, layer * 0.65f);
                tint.a = Mathf.Lerp(0.45f, 0.85f, layer);
                sr.color = tint;

                float x = (float)(rng.NextDouble() * SpanX - SpanX * 0.5f);
                float y = (float)(rng.NextDouble() * SpanY - SpanY * 0.5f);
                _stars.Add(new StarNode(go.transform, layer, new Vector2(x, y)));
            }
        }

        private void LateUpdate()
        {
            if (_cameraTransform == null) return;
            float camX = _cameraTransform.position.x;
            float camY = _cameraTransform.position.y;

            for (int i = 0; i < _stars.Count; i++)
            {
                StarNode star = _stars[i];
                float worldX = star.BaseOffset.x + camX * (1f - star.Parallax);
                float relX = Mathf.Repeat(worldX - camX + SpanX * 0.5f, SpanX) - SpanX * 0.5f;
                star.Transform.position = new Vector3(camX + relX, camY + star.BaseOffset.y, 2f);
            }
        }
    }
}
