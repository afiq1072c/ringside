using UnityEngine;

namespace Ringside.Animation
{
    /// <summary>
    /// Runtime-generated placeholder art: a 1x1-unit white square and a circle, plus an unlit sprite material.
    /// SPRITE SWAP POINT: every placeholder rect/ellipse in the game is made through here.
    /// </summary>
    public static class PrimitiveSprites
    {
        static Sprite _square, _circle;
        static Material _unlit;
        static bool _triedMaterial;

        public static Sprite Square
        {
            get
            {
                if (_square == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "RingsideSquare" };
                    var px = new Color32[16];
                    for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
                    tex.SetPixels32(px); tex.Apply();
                    _square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
                    _square.name = "Square";
                }
                return _square;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (_circle == null)
                {
                    const int n = 64;
                    var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, name = "RingsideCircle" };
                    var px = new Color32[n * n];
                    float r = n / 2f;
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            float dx = x + 0.5f - r, dy = y + 0.5f - r;
                            float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                            px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                        }
                    tex.SetPixels32(px); tex.Apply();
                    _circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
                    _circle.name = "Circle";
                }
                return _circle;
            }
        }

        /// <summary>URP 2D unlit sprite material (flat colors regardless of 2D lights). Null = keep the renderer's default.</summary>
        public static Material UnlitMaterial
        {
            get
            {
                if (!_triedMaterial)
                {
                    _triedMaterial = true;
                    var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (shader == null) shader = Shader.Find("Sprites/Default");
                    if (shader != null) _unlit = new Material(shader) { name = "RingsideUnlitSprite" };
                }
                return _unlit;
            }
        }

        /// <summary>A colored rect/ellipse child. Size in world units, centered on localPos.</summary>
        public static SpriteRenderer Make(Transform parent, string name, Vector2 localPos, Vector2 size, Color color, int order, bool circle = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circle ? Circle : Square;
            var mat = UnlitMaterial;
            if (mat != null) sr.sharedMaterial = mat;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        public static Color Darken(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a);
    }
}
