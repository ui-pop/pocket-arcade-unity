using UnityEngine;
using UnityEngine.Rendering;

namespace PocketArcade.Core
{
    /// <summary>
    /// Creates render-pipeline-agnostic materials (Built-in Standard or URP Lit) and procedural textures/sprites.
    /// </summary>
    public static class MaterialHelper
    {
        private static Shader _cachedLitShader;
        private static Sprite _roundedRectSprite;
        private static Sprite _circleSprite;

        public static Shader GetLitShader()
        {
            if (_cachedLitShader != null) return _cachedLitShader;

            if (GraphicsSettings.currentRenderPipeline != null)
            {
                _cachedLitShader = Shader.Find("Universal Render Pipeline/Lit");
            }
            if (_cachedLitShader == null)
            {
                _cachedLitShader = Shader.Find("Standard");
            }
            if (_cachedLitShader == null)
            {
                _cachedLitShader = Shader.Find("Diffuse");
            }
            return _cachedLitShader;
        }

        public static Material CreateLit(Color color, float smoothness = 0.45f, float metallic = 0.05f, Color? emission = null)
        {
            Material mat = new Material(GetLitShader());
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.SetColor("_EmissionColor", emission.Value);
                }
            }
            return mat;
        }

        public static Material CreateTransparent(Color color)
        {
            Material mat = CreateLit(color, 0.2f, 0f);
            if (GraphicsSettings.currentRenderPipeline != null)
            {
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
                if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            }
            else
            {
                mat.SetFloat("_Mode", 3f);
            }
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            return mat;
        }

        public static Material CreateCheckerboard(Color a, Color b, int tiles = 8)
        {
            int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Repeat;
            int step = size / tiles;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool even = ((x / step) + (y / step)) % 2 == 0;
                    tex.SetPixel(x, y, even ? a : b);
                }
            }
            tex.Apply();

            Material mat = CreateLit(Color.white, 0.25f, 0f);
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            return mat;
        }

        /// <summary>
        /// Returns a 9-sliced procedural rounded-rectangle UI sprite.
        /// </summary>
        public static Sprite GetRoundedRectSprite()
        {
            if (_roundedRectSprite != null) return _roundedRectSprite;

            const int size = 64;
            const int radius = 14;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(radius - x, 0, x - (size - 1 - radius));
                    float dy = Mathf.Max(radius - y, 0, y - (size - 1 - radius));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            _roundedRectSprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius)
            );
            return _roundedRectSprite;
        }

        public static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;

            const int size = 64;
            float r = size * 0.5f - 1f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - (size - 1) * 0.5f;
                    float dy = y - (size - 1) * 0.5f;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circleSprite;
        }
    }
}
