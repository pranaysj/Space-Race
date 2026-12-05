using UnityEngine;

namespace SpaceRace.Presentation
{
    /// <summary>
    /// Generates crisp procedural 2D sprites so every entity has clean geometry
    /// without relying on external texture imports or default Unity primitives.
    /// </summary>
    public static class NeonSpriteFactory
    {
        private static Sprite _solidRect;
        private static Sprite _shipArrow;
        private static Sprite _spikeTriangle;
        private static Sprite _softCircle;
        private static Sprite _borderPanel;

        public static Sprite SolidRect => _solidRect ??= CreateSolidRect();
        public static Sprite ShipArrow => _shipArrow ??= CreateShipArrow();
        public static Sprite SpikeTriangle => _spikeTriangle ??= CreateSpikeTriangle();
        public static Sprite SoftCircle => _softCircle ??= CreateSoftCircle();
        public static Sprite BorderPanel => _borderPanel ??= CreateBorderPanel();

        private static Sprite CreateSolidRect()
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        private static Sprite CreateBorderPanel()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool border = x < 2 || x >= size - 2 || y < 2 || y >= size - 2;
                    pixels[y * size + x] = border
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(235, 240, 255, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                32f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(4, 4, 4, 4));
        }

        private static Sprite CreateShipArrow()
        {
            const int w = 96;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[w * h];
            Vector2 nose = new Vector2(w - 4f, h * 0.5f);
            Vector2 topWing = new Vector2(6f, h - 5f);
            Vector2 botWing = new Vector2(6f, 5f);
            Vector2 notch = new Vector2(24f, h * 0.5f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool insideOuter = PointInTriangle(p, nose, topWing, notch) || PointInTriangle(p, nose, notch, botWing);
                    if (!insideOuter)
                    {
                        pixels[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    // Bright inner core stripe for strong silhouette contrast
                    Vector2 coreNose = new Vector2(w - 16f, h * 0.5f);
                    Vector2 coreTop = new Vector2(22f, h * 0.5f + 10f);
                    Vector2 coreBot = new Vector2(22f, h * 0.5f - 10f);
                    bool insideCore = PointInTriangle(p, coreNose, coreTop, coreBot);

                    pixels[y * w + x] = insideCore
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(215, 248, 255, 255);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), w);
        }

        private static Sprite CreateSpikeTriangle()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[size * size];
            Vector2 a = new Vector2(2f, 2f);
            Vector2 b = new Vector2(size - 2f, 2f);
            Vector2 c = new Vector2(size * 0.5f, size - 2f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = PointInTriangle(p, a, b, c);
                    if (!inside)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float distEdge = MinDistToSegment(p, a, c);
                    distEdge = Mathf.Min(distEdge, MinDistToSegment(p, b, c));
                    bool rim = distEdge < 3.2f || y < 5;
                    pixels[y * size + x] = rim
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(255, 170, 200, 235);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite CreateSoftCircle()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha *= alpha;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Sign(p, a, b);
            float d2 = Sign(p, b, c);
            float d3 = Sign(p, c, a);
            bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);
            return !(hasNeg && hasPos);
        }

        private static float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static float MinDistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f) return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + ab * t;
            return Vector2.Distance(p, proj);
        }
    }
}
