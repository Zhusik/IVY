using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Экран компьютера OLL поверх игры. Два режима:
///  • записка (почта, чат) — картинка рабочего стола и текст в белом окне;
///  • вход по паролю — экран «PASSWORD», цифры набираются с клавиатуры.
/// Создаётся сам при первом обращении, в сцену ставить ничего не нужно.
/// Пока экран открыт, игра на паузе, а Сэм не двигается.
/// </summary>
public class ComputerScreen : MonoBehaviour
{
    private enum Mode { Closed, Note, Login }

    // Белые поля на картинках Desktop - 2 / Desktop - 3 (доли от размера картинки, отсчёт снизу слева).
    private static readonly Rect NoteArea = new Rect(0.155f, 0.13f, 0.72f, 0.6f);
    private static readonly Rect CodeArea = new Rect(0.285f, 0.347f, 0.43f, 0.124f);
    private static readonly Rect ErrorArea = new Rect(0.2f, 0.22f, 0.6f, 0.1f);

    private static ComputerScreen instance;
    private static int closedOnFrame = -1;

    private Mode mode = Mode.Closed;
    private int openedOnFrame;
    private float previousTimeScale = 1f;
    private PlayerMovement player;

    private GameObject root;
    private Image monitor;
    private TextMeshProUGUI noteText;
    private TextMeshProUGUI codeText;
    private TextMeshProUGUI errorText;
    private TextMeshProUGUI hintText;

    private Action onClosed;
    private Func<string, bool> checkCode;
    private Action onSuccess;
    private Sprite successSprite;
    private string successTitle;
    private string successBody;
    private int codeLength;
    private string typed = "";
    private float errorUntil;
    private float shakeUntil;

    public static bool IsOpen => instance != null && instance.mode != Mode.Closed;

    /// <summary>Можно ли открыть экран сейчас (не открыт, не закрыт только что этой же клавишей, нет диалога).</summary>
    public static bool CanOpen =>
        !IsOpen && Time.frameCount != closedOnFrame && !DialogueManager.IsDialoguePlaying && !SceneTransition.IsLoading;

    // ───────────────────────── Открытие ─────────────────────────

    public static void ShowNote(Sprite background, string title, string body, Action closed = null)
    {
        var screen = GetOrCreate();
        screen.onClosed = closed;
        screen.ShowNoteInternal(background, title, body);
        screen.Open(Mode.Note);
    }

    public static void ShowLogin(Sprite loginBackground, int length, Func<string, bool> check,
        Sprite successBackground, string successTitle, string successBody, Action success, Action closed = null)
    {
        var screen = GetOrCreate();
        screen.onClosed = closed;
        screen.checkCode = check;
        screen.onSuccess = success;
        screen.successSprite = successBackground;
        screen.successTitle = successTitle;
        screen.successBody = successBody;
        screen.codeLength = Mathf.Max(1, length);
        screen.typed = "";

        screen.monitor.sprite = loginBackground;
        screen.noteText.gameObject.SetActive(false);
        screen.codeText.gameObject.SetActive(true);
        screen.errorText.text = "";
        screen.hintText.text = "Набери цифры · Enter — войти · Backspace — стереть · Esc — выйти";
        screen.UpdateCode();
        screen.Open(Mode.Login);
    }

    private static ComputerScreen GetOrCreate()
    {
        if (instance == null)
        {
            var go = new GameObject("[ComputerScreen]");
            instance = go.AddComponent<ComputerScreen>();
            instance.Build();
        }
        return instance;
    }

    private void Open(Mode newMode)
    {
        mode = newMode;
        openedOnFrame = Time.frameCount;
        root.SetActive(true);

        player = FindAnyObjectByType<PlayerMovement>();
        player?.DisableMovement();

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;
    }

    private void Close()
    {
        if (mode == Mode.Closed)
            return;

        mode = Mode.Closed;
        closedOnFrame = Time.frameCount;
        root.SetActive(false);
        Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
        player?.EnableMovement();

        var callback = onClosed;
        onClosed = null;
        callback?.Invoke();
    }

    private void OnDestroy()
    {
        // Сцена сменилась при открытом экране — не оставляем игру на паузе.
        if (mode != Mode.Closed)
            Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
        if (instance == this)
            instance = null;
    }

    private void ShowNoteInternal(Sprite background, string title, string body)
    {
        monitor.sprite = background;
        noteText.gameObject.SetActive(true);
        codeText.gameObject.SetActive(false);
        errorText.text = "";
        noteText.text = string.IsNullOrEmpty(title)
            ? body
            : $"<size=125%><b>{title}</b></size>\n\n{body}";
        hintText.text = "E или Esc — закрыть";
    }

    // ───────────────────────── Ввод ─────────────────────────

    private void Update()
    {
        if (mode == Mode.Closed || Time.frameCount == openedOnFrame)
            return;

        if (mode == Mode.Note)
        {
            // Пробел не закрывает: иначе тем же нажатием Сэм сразу подпрыгнет.
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape) ||
                Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                Close();
            return;
        }

        // Режим пароля
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }

        foreach (char c in Input.inputString)
        {
            if (char.IsDigit(c) && typed.Length < codeLength)
                typed += c;
            else if (c == '\b' && typed.Length > 0)
                typed = typed.Substring(0, typed.Length - 1);
        }

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Submit();

        if (errorText.text.Length > 0 && Time.unscaledTime > errorUntil)
            errorText.text = "";

        UpdateCode();
        ShakeMonitor();
    }

    private void Submit()
    {
        if (typed.Length < codeLength)
        {
            ShowError($"Нужно {codeLength} цифры");
            return;
        }

        if (checkCode != null && checkCode(typed))
        {
            var success = onSuccess;
            onSuccess = null;
            ShowNoteInternal(successSprite != null ? successSprite : monitor.sprite, successTitle, successBody);
            mode = Mode.Note;
            success?.Invoke();
            return;
        }

        typed = "";
        ShowError("НЕВЕРНЫЙ ПАРОЛЬ");
        shakeUntil = Time.unscaledTime + 0.35f;
    }

    private void ShowError(string message)
    {
        errorText.text = message;
        errorUntil = Time.unscaledTime + 1.6f;
    }

    private void UpdateCode()
    {
        var chars = new string[codeLength];
        for (int i = 0; i < codeLength; i++)
            chars[i] = i < typed.Length ? typed[i].ToString() : "<color=#00000040>_</color>";
        bool caretOn = Mathf.Repeat(Time.unscaledTime, 1f) < 0.5f;
        codeText.text = string.Join(" ", chars) + (typed.Length < codeLength && caretOn ? "<color=#00000080>|</color>" : " ");
    }

    private void ShakeMonitor()
    {
        var rect = monitor.rectTransform;
        if (Time.unscaledTime < shakeUntil)
            rect.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 90f) * 14f, 0f);
        else if (rect.anchoredPosition != Vector2.zero)
            rect.anchoredPosition = Vector2.zero;
    }

    // ───────────────────────── Построение ─────────────────────────

    private void Build()
    {
        root = new GameObject("Canvas");
        root.transform.SetParent(transform, false);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 300;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var dim = NewRect("Dim", root.transform);
        Stretch(dim, Vector2.zero, Vector2.one);
        var dimImage = dim.gameObject.AddComponent<Image>();
        dimImage.color = new Color(0f, 0f, 0f, 0.8f);

        // Монитор 16:9 в центре экрана.
        var monitorRect = NewRect("Monitor", root.transform);
        monitorRect.anchorMin = monitorRect.anchorMax = new Vector2(0.5f, 0.52f);
        monitorRect.pivot = new Vector2(0.5f, 0.5f);
        monitorRect.sizeDelta = new Vector2(1600f, 900f);
        monitor = monitorRect.gameObject.AddComponent<Image>();
        monitor.preserveAspect = true;

        noteText = NewText("Note", monitorRect, NoteArea, 34f, TextAlignmentOptions.TopLeft,
            new Color(0.08f, 0.13f, 0.1f));
        noteText.textWrappingMode = TextWrappingModes.Normal;
        noteText.rectTransform.offsetMin = new Vector2(30f, 20f);
        noteText.rectTransform.offsetMax = new Vector2(-30f, -24f);

        codeText = NewText("Code", monitorRect, CodeArea, 66f, TextAlignmentOptions.Center, Color.black);
        codeText.characterSpacing = 18f;
        codeText.fontStyle = FontStyles.Bold;

        errorText = NewText("Error", monitorRect, ErrorArea, 40f, TextAlignmentOptions.Center,
            new Color(1f, 0.35f, 0.35f));
        errorText.fontStyle = FontStyles.Bold;

        var hintRect = NewRect("Hint", root.transform);
        hintRect.anchorMin = new Vector2(0f, 0f);
        hintRect.anchorMax = new Vector2(1f, 0f);
        hintRect.pivot = new Vector2(0.5f, 0f);
        hintRect.anchoredPosition = new Vector2(0f, 18f);
        hintRect.sizeDelta = new Vector2(0f, 60f);
        hintText = hintRect.gameObject.AddComponent<TextMeshProUGUI>();
        hintText.fontSize = 30f;
        hintText.alignment = TextAlignmentOptions.Center;
        hintText.color = new Color(1f, 1f, 1f, 0.8f);
        hintText.raycastTarget = false;

        root.SetActive(false);
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max)
    {
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI NewText(string name, RectTransform parent, Rect area, float size,
        TextAlignmentOptions align, Color color)
    {
        var rect = NewRect(name, parent);
        Stretch(rect, area.min, area.max);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = align;
        text.color = color;
        text.richText = true;
        text.raycastTarget = false;
        return text;
    }
}
