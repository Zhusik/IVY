using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Сердечки здоровья в левом верхнем углу. Создаётся из Health автоматически,
/// картинка сердца рисуется в коде, отдельный спрайт не нужен.
/// </summary>
public class HealthHUD : MonoBehaviour
{
    private static Sprite heartSprite;

    private readonly List<Image> hearts = new List<Image>();
    private Health target;
    private RectTransform row;

    private static readonly Color FullColor = new Color(0.9f, 0.15f, 0.25f, 1f);
    private static readonly Color EmptyColor = new Color(0.15f, 0.15f, 0.15f, 0.6f);

    public static HealthHUD Create(Health health)
    {
        var go = new GameObject("HealthHUD");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var hud = go.AddComponent<HealthHUD>();
        hud.Init(health);
        return hud;
    }

    private void Init(Health health)
    {
        target = health;

        var rowGo = new GameObject("Hearts", typeof(RectTransform));
        rowGo.transform.SetParent(transform, false);
        row = (RectTransform)rowGo.transform;
        row.anchorMin = row.anchorMax = new Vector2(0f, 1f);
        row.pivot = new Vector2(0f, 1f);
        row.anchoredPosition = new Vector2(40f, -40f);

        var layout = rowGo.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12f;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        target.OnHealthChanged += Refresh;
        Refresh(target.health, target.maxHealth);
    }

    private void OnDestroy()
    {
        if (target != null)
            target.OnHealthChanged -= Refresh;
    }

    private void LateUpdate()
    {
        // Игрок со своей сценой выгружен — HUD тоже больше не нужен.
        if (target == null)
            Destroy(gameObject);
    }

    private void Refresh(int current, int max)
    {
        while (hearts.Count < max)
        {
            var heartGo = new GameObject("Heart", typeof(RectTransform));
            heartGo.transform.SetParent(row, false);
            ((RectTransform)heartGo.transform).sizeDelta = new Vector2(56f, 56f);
            var image = heartGo.AddComponent<Image>();
            image.sprite = GetHeartSprite();
            image.raycastTarget = false;
            hearts.Add(image);
        }

        for (int i = 0; i < hearts.Count; i++)
        {
            hearts[i].gameObject.SetActive(i < max);
            hearts[i].color = i < current ? FullColor : EmptyColor;
        }
    }

    private static Sprite GetHeartSprite()
    {
        if (heartSprite != null)
            return heartSprite;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color32[size * size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Классическая формула сердца: (x²+y²-1)³ - x²y³ <= 0
                float nx = (x - size / 2f + 0.5f) / (size * 0.42f);
                float ny = (y - size / 2f + 0.5f) / (size * 0.42f) + 0.1f;
                float a = nx * nx + ny * ny - 1f;
                float v = a * a * a - nx * nx * ny * ny * ny;
                byte alpha = v <= 0f ? (byte)255 : (byte)0;
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply();
        heartSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        return heartSprite;
    }
}
