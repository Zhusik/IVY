using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Компьютер охраны: экран входа OLL. Верный пароль снимает блокировку
/// с двери (DoorInteraction с полем requiredComputer) и вызывает onUnlocked.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SecurityComputer : MonoBehaviour
{
    [Header("Экраны")]
    [SerializeField] private Sprite loginSprite;
    [SerializeField] private Sprite desktopSprite;

    [Header("Пароль")]
    [Tooltip("Используется, только если на сцене нет PasswordPuzzle")]
    [SerializeField] private string fallbackPassword = "7482";
    [SerializeField] private string successTitle = "ДОСТУП РАЗРЕШЁН";
    [SerializeField, TextArea(3, 8)] private string successBody =
        "Охранная система OLL: блокировка снята.\nЛестница на 3-й этаж открыта.\n\nХорошего рабочего дня, Сэм!";

    [Header("Индикатор на двери")]
    [SerializeField] private Light2D statusLight;
    [SerializeField] private SpriteRenderer statusLamp;
    [SerializeField] private Color lockedColor = new Color(1f, 0.25f, 0.2f);
    [SerializeField] private Color unlockedColor = new Color(0.35f, 1f, 0.45f);

    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 4f, 0f);
    [Tooltip("Выключаются, если этаж уже открыт (например, вступление «лестница заблокирована»)")]
    [SerializeField] private GameObject[] hideWhenUnlocked;
    [SerializeField] private UnityEvent onUnlocked;

    private bool playerNear;
    private InteractPrompt prompt;

    public bool IsUnlocked { get; private set; }

    private string Password => PasswordPuzzle.Instance != null ? PasswordPuzzle.Instance.Password : fallbackPassword;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        prompt = InteractPrompt.Create(transform, "E", promptOffset);
        IsUnlocked = PasswordMemory.Unlocked;
        ApplyStatus();

        if (IsUnlocked && hideWhenUnlocked != null)
        {
            foreach (var go in hideWhenUnlocked)
            {
                if (go != null)
                    go.SetActive(false);
            }
        }
    }

    private void Update()
    {
        bool canUse = playerNear && ComputerScreen.CanOpen;
        prompt.Show(canUse);
        if (!canUse || !Input.GetKeyDown(KeyCode.E))
            return;

        if (IsUnlocked)
        {
            ComputerScreen.ShowNote(desktopSprite, successTitle, successBody);
            return;
        }

        ComputerScreen.ShowLogin(loginSprite, Password.Length, code => code == Password,
            desktopSprite, successTitle, successBody, Unlock);
    }

    private void Unlock()
    {
        if (IsUnlocked)
            return;
        IsUnlocked = true;
        PasswordMemory.Unlocked = true;
        ApplyStatus();
        onUnlocked?.Invoke();
    }

    private void ApplyStatus()
    {
        Color color = IsUnlocked ? unlockedColor : lockedColor;
        if (statusLight != null)
            statusLight.color = color;
        if (statusLamp != null)
            statusLamp.color = color;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            playerNear = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
            playerNear = false;
    }
}
