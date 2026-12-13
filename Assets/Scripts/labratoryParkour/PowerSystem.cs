using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Питание лаборатории. Пока оно включено, работают электроловушки и заперта дверь.
/// Взломай нужное число терминалов — питание отключится.
/// </summary>
public class PowerSystem : MonoBehaviour
{
    public static PowerSystem Instance { get; private set; }

    [SerializeField] private int terminalsRequired = 2;
    [SerializeField] private bool showHud = true;
    [SerializeField] private UnityEvent onPowerDown;

    private int terminalsHacked;
    private TextMeshProUGUI hudText;

    /// <summary>true — питание есть (ловушки активны).</summary>
    public bool IsPowered => terminalsHacked < terminalsRequired;
    public int TerminalsHacked => terminalsHacked;
    public int TerminalsRequired => terminalsRequired;

    /// <summary>Вызывается, когда питание отключилось.</summary>
    public event Action OnPowerDown;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        if (showHud)
            CreateHud();
        RefreshHud();
    }

    public void ReportTerminalHacked()
    {
        if (!IsPowered)
            return;

        terminalsHacked++;
        RefreshHud();

        if (!IsPowered)
        {
            Debug.Log("Питание лаборатории отключено!");
            OnPowerDown?.Invoke();
            onPowerDown?.Invoke();
        }
    }

    private void RefreshHud()
    {
        if (hudText == null)
            return;

        hudText.text = IsPowered
            ? $"Терминалы: {terminalsHacked}/{terminalsRequired}"
            : "Питание отключено — дверь открыта!";
        hudText.color = IsPowered ? new Color(1f, 0.85f, 0.3f) : new Color(0.5f, 1f, 0.5f);
    }

    private void CreateHud()
    {
        var canvasGo = new GameObject("PowerHUD");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(canvasGo.transform, false);
        var rect = (RectTransform)textGo.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-40f, -40f);
        rect.sizeDelta = new Vector2(800f, 80f);

        hudText = textGo.AddComponent<TextMeshProUGUI>();
        hudText.alignment = TextAlignmentOptions.TopRight;
        hudText.fontSize = 40f;
        hudText.outlineWidth = 0.2f;
        hudText.outlineColor = new Color32(0, 0, 0, 255);
        hudText.raycastTarget = false;
    }
}
