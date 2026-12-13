using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Пароль от компьютера охраны: какие цифры игрок уже нашёл, и плашка «ПАРОЛЬ 7 _ 8 _»
/// в правом верхнем углу. Найденные цифры не теряются, если Сэм погиб и уровень
/// перезапустился с чекпоинта.
/// </summary>
public class PasswordPuzzle : MonoBehaviour
{
    [SerializeField] private string password = "7482";
    [Tooltip("Подсказка, когда найдены все цифры")]
    [SerializeField] private string allFoundHint = "Все цифры найдены! Иди к компьютеру охраны.";

    public static PasswordPuzzle Instance { get; private set; }

    public string Password => password;
    public int Length => password.Length;
    public int FoundCount => found.Count(f => f);
    public bool AllFound => FoundCount == password.Length;

    public event Action OnChanged;

    private bool[] found;
    private TextMeshProUGUI slotsText;
    private TextMeshProUGUI toastText;
    private CanvasGroup toastGroup;
    private Coroutine toastRoutine;

    private void Awake()
    {
        Instance = this;
        found = PasswordMemory.Load(password.Length);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        BuildHud();
        Refresh();
    }

    public bool IsFound(int slot) => slot >= 0 && slot < found.Length && found[slot];

    public char DigitAt(int slot) => password[Mathf.Clamp(slot, 0, password.Length - 1)];

    /// <summary>Игрок узнал цифру номер slot (с нуля). source — откуда («Почта», «Надпись на стене»).</summary>
    public void Reveal(int slot, string source)
    {
        if (slot < 0 || slot >= password.Length)
            return;

        if (found[slot])
        {
            ShowToast($"{slot + 1}-я цифра — {password[slot]}. Это я уже знаю.");
            return;
        }

        found[slot] = true;
        PasswordMemory.Save(found);
        Refresh();

        string text = $"{source}: {slot + 1}-я цифра пароля — <b>{password[slot]}</b>";
        if (AllFound)
            text += "\n" + allFoundHint;
        ShowToast(text);
        OnChanged?.Invoke();
    }

    public void ShowToast(string message, float duration = 3.5f)
    {
        if (toastText == null)
            return;
        if (toastRoutine != null)
            StopCoroutine(toastRoutine);
        toastRoutine = StartCoroutine(ToastRoutine(message, duration));
    }

    private IEnumerator ToastRoutine(string message, float duration)
    {
        toastText.text = message;
        toastGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(duration);
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.4f)
        {
            toastGroup.alpha = 1f - t;
            yield return null;
        }
        toastGroup.alpha = 0f;
        toastRoutine = null;
    }

    private void Refresh()
    {
        if (slotsText == null)
            return;

        var parts = new string[password.Length];
        for (int i = 0; i < password.Length; i++)
            parts[i] = found[i] ? $"<color=#7CFF9A>{password[i]}</color>" : "<color=#FFFFFF55>_</color>";
        slotsText.text = "ПАРОЛЬ  " + string.Join(" ", parts);
    }

    // ───────────────────────── Интерфейс ─────────────────────────

    private void BuildHud()
    {
        var canvasGo = new GameObject("PasswordHUD");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 60;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // Плашка с цифрами — сверху по центру (слева сердечки, справа кнопка паузы).
        var panel = CreateRect("Panel", canvasGo.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -30f), new Vector2(430f, 78f), new Vector2(0.5f, 1f));
        var bg = panel.gameObject.AddComponent<Image>();
        bg.color = new Color(0.03f, 0.08f, 0.05f, 0.78f);
        bg.raycastTarget = false;

        slotsText = CreateText("Slots", panel, 40f, TextAlignmentOptions.Center);
        slotsText.characterSpacing = 6f;

        // Сообщение о найденной цифре — под плашкой.
        var toast = CreateRect("Toast", canvasGo.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -118f), new Vector2(900f, 104f), new Vector2(0.5f, 1f));
        toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        var toastBg = toast.gameObject.AddComponent<Image>();
        toastBg.color = new Color(0f, 0f, 0f, 0.6f);
        toastBg.raycastTarget = false;
        toastText = CreateText("Text", toast, 28f, TextAlignmentOptions.Center);
        var tr = toastText.rectTransform;
        tr.offsetMin = new Vector2(20f, 8f);
        tr.offsetMax = new Vector2(-20f, -8f);
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 position, Vector2 size, Vector2 pivot)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static TextMeshProUGUI CreateText(string name, RectTransform parent, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.white;
        text.raycastTarget = false;
        text.richText = true;
        return text;
    }
}

/// <summary>
/// Что игрок уже узнал на этом уровне. Живёт, пока сцена перезапускается после смерти,
/// и сбрасывается при переходе в другую сцену (как CheckpointSystem).
/// </summary>
public static class PasswordMemory
{
    private static string sceneName;
    private static bool[] found;
    private static bool unlocked;

    public static bool Unlocked
    {
        get { Sync(); return unlocked; }
        set { Sync(); unlocked = value; }
    }

    public static bool[] Load(int length)
    {
        Sync();
        if (found == null || found.Length != length)
            found = new bool[length];
        return (bool[])found.Clone();
    }

    public static void Save(bool[] value)
    {
        Sync();
        found = (bool[])value.Clone();
    }

    private static int sceneIndex = -1;

    private static void Sync()
    {
        Scene current = SceneManager.GetActiveScene();
        if (sceneName == current.name)
            return;
        // Впервые на этаже с загадкой — начинаем с нуля.
        sceneName = current.name;
        sceneIndex = current.buildIndex;
        found = null;
        unlocked = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        Forget();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Смерть (перезагрузка этажа) и возврат с 3-го этажа на лифте пароль не стирают.
    // Вернулись к началу игры (меню, 1-й этаж) — новое прохождение, всё забываем.
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single || sceneName == null)
            return;
        if (scene.buildIndex >= 0 && scene.buildIndex < sceneIndex)
            Forget();
    }

    private static void Forget()
    {
        sceneName = null;
        sceneIndex = -1;
        found = null;
        unlocked = false;
    }
}
