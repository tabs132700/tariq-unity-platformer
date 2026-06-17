using UnityEngine;

public class RuntimeBackground : MonoBehaviour
{
    Camera cam;
    Transform root;
    SpriteRenderer starsRenderer;
    SpriteRenderer skyRenderer;
    SpriteRenderer mistRenderer;
    SpriteRenderer ridgeRenderer;
    SpriteRenderer glowRenderer;
    int appliedTheme = -1;

    void Awake()
    {
        cam = GetComponent<Camera>();
        BuildLayers();
        ApplyTheme(GetThemeLevel());
        ApplyLayout();
    }

    void LateUpdate()
    {
        int themeLevel = GetThemeLevel();
        if (themeLevel != appliedTheme)
            ApplyTheme(themeLevel);

        ApplyLayout();
    }

    int GetThemeLevel()
    {
        if (!GameFlowManager.HasInstance)
            return 1;

        int level = GameFlowManager.Instance.CurrentLevel;
        return Mathf.Max(level, 1);
    }

    void BuildLayers()
    {
        root = new GameObject("RuntimeBackground").transform;
        root.SetParent(transform, false);

        starsRenderer = CreateLayer("Stars", CreateStarsSprite(), new Color(1f, 1f, 1f, 0.22f), -101);
        skyRenderer = CreateLayer("Sky", CreateSkySprite(), new Color(1f, 1f, 1f, 1f), -100);
        mistRenderer = CreateLayer("Mist", CreateMistSprite(), new Color(1f, 0.88f, 0.86f, 0.75f), -98);
        ridgeRenderer = CreateLayer("Ridges", CreateRidgeSprite(), new Color(0.15f, 0.22f, 0.31f, 0.96f), -96);
        glowRenderer = CreateLayer("Glow", CreateGlowSprite(), new Color(1f, 0.69f, 0.38f, 0.9f), -99);
    }

    SpriteRenderer CreateLayer(string name, Sprite sprite, Color color, int sortingOrder)
    {
        GameObject layer = new GameObject(name);
        layer.transform.SetParent(root, false);
        SpriteRenderer renderer = layer.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    void ApplyLayout()
    {
        float height = cam.orthographicSize * 2f;
        float width = height * cam.aspect;
        float cameraX = cam.transform.position.x;
        float time = Time.time;
        bool levelThreeTheme = appliedTheme >= 3;

        PositionLayer(starsRenderer.transform, new Vector3(-cameraX * 0.04f, height * 0.16f, 26f), width * 1.55f, height * 1.18f);
        PositionLayer(skyRenderer.transform, new Vector3(-cameraX * 0.02f, 0f, 25f), width * 1.32f, height * 1.12f);
        PositionLayer(
            glowRenderer.transform,
            new Vector3(
                (levelThreeTheme ? -width * 0.22f : width * 0.28f) - cameraX * 0.08f,
                height * (levelThreeTheme ? 0.16f : 0.11f) + Mathf.Sin(time * 0.32f) * 0.18f,
                24f),
            height * 0.8f,
            height * 0.8f);
        PositionLayer(
            mistRenderer.transform,
            new Vector3(-cameraX * 0.11f + Mathf.Sin(time * 0.16f) * 0.35f, -height * 0.06f, 23f),
            width * 1.32f,
            height * 0.82f);
        PositionLayer(
            ridgeRenderer.transform,
            new Vector3(-cameraX * 0.18f, -height * 0.3f + Mathf.Sin(time * 0.1f) * 0.08f, 22f),
            width * 1.34f,
            height * 0.56f);
    }

    void PositionLayer(Transform layer, Vector3 localPosition, float width, float height)
    {
        layer.localPosition = localPosition;
        layer.localScale = new Vector3(width, height, 1f);
    }

    void ApplyTheme(int themeLevel)
    {
        appliedTheme = themeLevel;
        switch (themeLevel)
        {
            case 2:
                starsRenderer.color = new Color(1f, 0.78f, 0.62f, 0.16f);
                skyRenderer.color = new Color(1f, 0.88f, 0.72f, 1f);
                mistRenderer.color = new Color(1f, 0.82f, 0.74f, 0.62f);
                ridgeRenderer.color = new Color(0.3f, 0.18f, 0.16f, 0.98f);
                glowRenderer.color = new Color(1f, 0.45f, 0.22f, 0.9f);
                break;
            case 3:
                starsRenderer.color = new Color(0.78f, 0.88f, 1f, 0.55f);
                skyRenderer.color = new Color(0.72f, 0.82f, 1f, 1f);
                mistRenderer.color = new Color(0.7f, 0.78f, 1f, 0.45f);
                ridgeRenderer.color = new Color(0.11f, 0.13f, 0.24f, 0.98f);
                glowRenderer.color = new Color(0.8f, 0.58f, 1f, 0.72f);
                break;
            default:
                starsRenderer.color = new Color(1f, 0.95f, 0.9f, 0.22f);
                skyRenderer.color = Color.white;
                mistRenderer.color = new Color(1f, 0.88f, 0.86f, 0.75f);
                ridgeRenderer.color = new Color(0.15f, 0.22f, 0.31f, 0.96f);
                glowRenderer.color = new Color(1f, 0.69f, 0.38f, 0.9f);
                break;
        }
    }

    Sprite CreateSkySprite()
    {
        int width = 256;
        int height = 256;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;

        Color top = new Color(0.09f, 0.14f, 0.24f, 1f);
        Color middle = new Color(0.31f, 0.24f, 0.38f, 1f);
        Color bottom = new Color(0.98f, 0.69f, 0.52f, 1f);
        Vector2 sunCenter = new Vector2(width * 0.66f, height * 0.72f);
        float sunRadius = width * 0.18f;

        for (int y = 0; y < height; y++)
        {
            float t = y / (float)(height - 1);
            Color gradient = t < 0.55f
                ? Color.Lerp(bottom, middle, t / 0.55f)
                : Color.Lerp(middle, top, (t - 0.55f) / 0.45f);

            for (int x = 0; x < width; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), sunCenter);
                float glow = Mathf.Clamp01(1f - distance / sunRadius);
                glow *= glow * 0.7f;

                float cloudBand = Mathf.PerlinNoise((x + 13f) * 0.025f, (y + 31f) * 0.02f);
                float haze = Mathf.SmoothStep(0f, 0.14f, cloudBand) * (1f - t) * 0.25f;
                Color pixel = gradient + new Color(glow * 0.45f, glow * 0.22f, glow * 0.06f, 0f);
                pixel = Color.Lerp(pixel, new Color(1f, 0.9f, 0.88f, 1f), haze);
                texture.SetPixel(x, y, pixel);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), width);
    }

    Sprite CreateMistSprite()
    {
        int width = 256;
        int height = 160;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < height; y++)
        {
            float vertical = y / (float)(height - 1);
            for (int x = 0; x < width; x++)
            {
                float noise = Mathf.PerlinNoise((x + 91f) * 0.03f, (y + 7f) * 0.06f);
                float alpha = Mathf.Clamp01(vertical * 0.85f + noise * 0.35f - 0.15f);
                alpha *= 0.6f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.2f), width);
    }

    Sprite CreateStarsSprite()
    {
        int width = 256;
        int height = 256;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float noise = Mathf.PerlinNoise((x + 11f) * 0.08f, (y + 29f) * 0.08f);
                float cluster = Mathf.PerlinNoise((x + 47f) * 0.02f, (y + 61f) * 0.02f);
                float alpha = noise > 0.8f ? Mathf.Lerp(0.18f, 0.85f, noise) * Mathf.Lerp(0.55f, 1f, cluster) : 0f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), width);
    }

    Sprite CreateRidgeSprite()
    {
        int width = 256;
        int height = 128;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;

        float[] ridgeHeights = new float[width];
        for (int x = 0; x < width; x++)
        {
            float noise = Mathf.PerlinNoise((x + 17f) * 0.05f, 0.3f);
            ridgeHeights[x] = Mathf.Lerp(height * 0.24f, height * 0.82f, noise);
        }

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool inside = y <= ridgeHeights[x];
                float alpha = inside ? 1f : 0f;
                float highlight = inside && y > ridgeHeights[x] - 6f ? 0.12f : 0f;
                Color pixel = new Color(0.12f + highlight, 0.16f + highlight, 0.22f + highlight, alpha);
                texture.SetPixel(x, y, pixel);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0f), width);
    }

    Sprite CreateGlowSprite()
    {
        int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;

        Vector2 center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                float alpha = Mathf.Clamp01(1f - distance);
                alpha *= alpha * 0.95f;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
