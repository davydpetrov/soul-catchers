using UnityEngine;
using TMPro;

public static class SoulCatchersUITheme
{
    private static Sprite darkPillSprite;
    private static Sprite insetBarSprite;
    private static Sprite goldButtonSprite;
    private static Sprite slateButtonSprite;
    private static Sprite leftVignetteSprite;
    private static Sprite softGlowCircleSprite;
    private static Sprite footprintsIconSprite;
    private static Sprite ghostIconSprite;
    private static Sprite speedLinesSpriteA;
    private static Sprite speedLinesSpriteB;
    private static TMP_FontAsset cyrillicFont;
    private static Material urpSoftParticleMat;

    // Crucial when Unity's "Reload Domain" is disabled: clear destroyed runtime textures/sprites on every Play entry
    // and NEVER use C#'s ??= on UnityEngine.Object (use Unity's == null alive check instead!).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCachedAssetsOnPlay()
    {
        darkPillSprite = null;
        insetBarSprite = null;
        goldButtonSprite = null;
        slateButtonSprite = null;
        leftVignetteSprite = null;
        softGlowCircleSprite = null;
        footprintsIconSprite = null;
        ghostIconSprite = null;
        speedLinesSpriteA = null;
        speedLinesSpriteB = null;
        cyrillicFont = null;
        urpSoftParticleMat = null;
    }

    public static TMP_FontAsset CyrillicFont
    {
        get
        {
            if (cyrillicFont == null)
            {
                cyrillicFont = Resources.Load<TMP_FontAsset>("PromoFix/PromoCyrillic_SDF");
            }
            return cyrillicFont;
        }
    }

    public static Sprite SoftGlowCircleSprite
    {
        get
        {
            if (softGlowCircleSprite == null) softGlowCircleSprite = CreateRadialGlowSprite(128);
            return softGlowCircleSprite;
        }
    }

    public static Material UrpSoftParticleMaterial
    {
        get
        {
            if (urpSoftParticleMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Sprites/Default")
                         ?? Shader.Find("Universal Render Pipeline/Unlit");
                urpSoftParticleMat = new Material(sh);
                Texture2D glowTex = SoftGlowCircleSprite.texture;
                urpSoftParticleMat.mainTexture = glowTex;
                if (urpSoftParticleMat.HasProperty("_BaseMap")) urpSoftParticleMat.SetTexture("_BaseMap", glowTex);
                if (urpSoftParticleMat.HasProperty("_BaseColor")) urpSoftParticleMat.SetColor("_BaseColor", Color.white);
                if (urpSoftParticleMat.HasProperty("_Surface")) urpSoftParticleMat.SetFloat("_Surface", 1f);
                if (urpSoftParticleMat.HasProperty("_Blend")) urpSoftParticleMat.SetFloat("_Blend", 2f);
                if (urpSoftParticleMat.HasProperty("_ZWrite")) urpSoftParticleMat.SetFloat("_ZWrite", 0f);
                urpSoftParticleMat.renderQueue = 3000;
            }
            return urpSoftParticleMat;
        }
    }

    public static Sprite DarkPillSprite
    {
        get
        {
            if (darkPillSprite == null)
            {
                darkPillSprite = CreateRoundedRectSprite(96, 96, 26, 3,
                    new Color(0.06f, 0.09f, 0.17f, 0.90f),
                    new Color(0.04f, 0.06f, 0.13f, 0.94f),
                    new Color(0.36f, 0.48f, 0.66f, 0.85f));
            }
            return darkPillSprite;
        }
    }

    public static Sprite InsetBarSprite
    {
        get
        {
            if (insetBarSprite == null)
            {
                insetBarSprite = CreateRoundedRectSprite(96, 96, 20, 2,
                    new Color(0.03f, 0.05f, 0.11f, 0.92f),
                    new Color(0.03f, 0.05f, 0.11f, 0.92f),
                    new Color(0.24f, 0.34f, 0.50f, 0.65f));
            }
            return insetBarSprite;
        }
    }

    public static Sprite GoldButtonSprite
    {
        get
        {
            if (goldButtonSprite == null)
            {
                goldButtonSprite = CreateRoundedRectSprite(96, 96, 22, 3,
                    new Color(1.00f, 0.78f, 0.28f, 1.0f),
                    new Color(0.92f, 0.54f, 0.12f, 1.0f),
                    new Color(1.00f, 0.90f, 0.55f, 0.95f));
            }
            return goldButtonSprite;
        }
    }

    public static Sprite SlateButtonSprite
    {
        get
        {
            if (slateButtonSprite == null)
            {
                slateButtonSprite = CreateRoundedRectSprite(96, 96, 22, 3,
                    new Color(0.14f, 0.19f, 0.30f, 0.92f),
                    new Color(0.09f, 0.13f, 0.22f, 0.96f),
                    new Color(0.36f, 0.47f, 0.64f, 0.85f));
            }
            return slateButtonSprite;
        }
    }

    public static Sprite LeftVignetteSprite
    {
        get
        {
            if (leftVignetteSprite == null) leftVignetteSprite = CreateHorizontalGradientSprite();
            return leftVignetteSprite;
        }
    }

    public static Sprite FootprintsIconSprite
    {
        get
        {
            if (footprintsIconSprite == null) footprintsIconSprite = CreateFootprintsIcon();
            return footprintsIconSprite;
        }
    }

    public static Sprite GhostIconSprite
    {
        get
        {
            if (ghostIconSprite == null) ghostIconSprite = CreateGhostIcon();
            return ghostIconSprite;
        }
    }

    public static Sprite SpeedLinesSpriteA
    {
        get
        {
            if (speedLinesSpriteA == null) speedLinesSpriteA = CreateSpeedLinesSprite(512, seed: 42);
            return speedLinesSpriteA;
        }
    }

    public static Sprite SpeedLinesSpriteB
    {
        get
        {
            if (speedLinesSpriteB == null) speedLinesSpriteB = CreateSpeedLinesSprite(512, seed: 137);
            return speedLinesSpriteB;
        }
    }

    private static Sprite CreateSpeedLinesSprite(int size, int seed)
    {
        // High-speed radial streaks around the outer perimeter of the screen (center 56% stays completely clear!)
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;

        System.Random rng = new System.Random(seed);
        const int rayCount = 96;
        float[] rayInnerR = new float[rayCount];
        float[] rayWidth  = new float[rayCount];
        Color[] rayColor  = new Color[rayCount];

        for (int i = 0; i < rayCount; i++)
        {
            rayInnerR[i] = 0.54f + (float)rng.NextDouble() * 0.30f;
            rayWidth[i]  = 0.16f + (float)rng.NextDouble() * 0.36f;
            bool goldStreak = (i % 3) == 0;
            rayColor[i] = goldStreak
                ? new Color(1.0f, 0.86f, 0.42f, 0.85f)
                : new Color(0.82f, 0.96f, 1.0f, 0.75f);
        }

        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                // Elliptical radius so corners and top/bottom edges frame 16:9 cleanly
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r < 0.52f)
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                float angle01 = (Mathf.Atan2(dy, dx) + Mathf.PI) / (2f * Mathf.PI);
                float sector = angle01 * rayCount;
                int idx = Mathf.FloorToInt(sector) % rayCount;
                float frac = Mathf.Abs((sector - Mathf.Floor(sector)) - 0.5f) * 2f; // 0 at ray center -> 1 at edge

                float inner = rayInnerR[idx];
                if (r < inner || frac > rayWidth[idx])
                {
                    tex.SetPixel(x, y, Color.clear);
                    continue;
                }

                // Sharp tapering needle tip inward, brightest toward outer screen edge
                float radialT = Mathf.Clamp01((r - inner) / Mathf.Max(0.05f, 1.25f - inner));
                float angularSharpness = 1f - Mathf.Clamp01(frac / Mathf.Max(0.04f, rayWidth[idx] * radialT));
                float alpha = radialT * angularSharpness;

                Color c = rayColor[idx];
                c.a *= alpha;
                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateRadialGlowSprite(int size)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateHorizontalGradientSprite()
    {
        const int w = 128;
        const int h = 4;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int x = 0; x < w; x++)
        {
            float u = (float)x / (w - 1);
            float alpha = Mathf.Pow(Mathf.Clamp01(1f - u / 0.62f), 1.65f) * 0.86f;
            Color c = new Color(0.02f, 0.04f, 0.09f, alpha);
            for (int y = 0; y < h; y++) tex.SetPixel(x, y, c);
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateRoundedRectSprite(
        int width, int height, int radius, int borderWidth,
        Color topColor, Color bottomColor, Color borderColor)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        float halfW = width * 0.5f;
        float halfH = height * 0.5f;

        for (int y = 0; y < height; y++)
        {
            float v = (float)y / (height - 1);
            Color fill = Color.Lerp(bottomColor, topColor, v);

            for (int x = 0; x < width; x++)
            {
                float px = Mathf.Abs(x + 0.5f - halfW) - (halfW - radius);
                float py = Mathf.Abs(y + 0.5f - halfH) - (halfH - radius);
                float dist = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f))
                             + Mathf.Min(Mathf.Max(px, py), 0f) - radius;

                if (dist > 0.75f)
                {
                    tex.SetPixel(x, y, Color.clear);
                }
                else
                {
                    float aa = Mathf.Clamp01(0.75f - dist);
                    bool isBorder = dist > -borderWidth;
                    Color c = isBorder ? borderColor : fill;
                    c.a *= aa;
                    tex.SetPixel(x, y, c);
                }
            }
        }

        tex.Apply();
        Vector4 border = new Vector4(radius + 2, radius + 2, radius + 2, radius + 2);
        return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
    }

    private static Sprite CreateFootprintsIcon()
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color gold = new Color(1.0f, 0.78f, 0.25f, 1.0f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size;
                float ny = (y + 0.5f) / size;

                bool leftShoe = InsideEllipse(nx, ny, 0.34f, 0.62f, 0.11f, 0.16f) || InsideEllipse(nx, ny, 0.35f, 0.36f, 0.085f, 0.09f);
                bool rightShoe = InsideEllipse(nx, ny, 0.66f, 0.44f, 0.11f, 0.16f) || InsideEllipse(nx, ny, 0.65f, 0.18f, 0.085f, 0.09f);

                tex.SetPixel(x, y, (leftShoe || rightShoe) ? gold : Color.clear);
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private static Sprite CreateGhostIcon()
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color cyan = new Color(0.35f, 0.92f, 1.0f, 1.0f);
        Color eye = new Color(0.05f, 0.10f, 0.22f, 1.0f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / size;
                float ny = (y + 0.5f) / size;

                bool head = InsideEllipse(nx, ny, 0.5f, 0.62f, 0.27f, 0.26f);
                bool body = nx >= 0.23f && nx <= 0.77f && ny >= 0.22f && ny <= 0.62f;
                float wave = 0.22f + 0.06f * Mathf.Sin(nx * Mathf.PI * 6f);
                bool skirt = nx >= 0.23f && nx <= 0.77f && ny >= wave && ny <= 0.28f;

                if (head || body || skirt)
                {
                    bool leftEye = InsideEllipse(nx, ny, 0.41f, 0.62f, 0.045f, 0.06f);
                    bool rightEye = InsideEllipse(nx, ny, 0.59f, 0.62f, 0.045f, 0.06f);
                    tex.SetPixel(x, y, (leftEye || rightEye) ? eye : cyan);
                }
                else
                {
                    tex.SetPixel(x, y, Color.clear);
                }
            }
        }

        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private static bool InsideEllipse(float x, float y, float cx, float cy, float rx, float ry)
    {
        float dx = (x - cx) / rx;
        float dy = (y - cy) / ry;
        return dx * dx + dy * dy <= 1f;
    }
}
