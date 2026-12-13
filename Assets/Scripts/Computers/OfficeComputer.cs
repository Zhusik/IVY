using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Офисный компьютер: подойди и нажми E — откроется почта или чат.
/// Если в записке есть цифра пароля, после чтения она попадёт на плашку «ПАРОЛЬ».
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class OfficeComputer : MonoBehaviour
{
    [Header("Экран")]
    [SerializeField] private Sprite screenSprite;
    [SerializeField] private string title = "Почта";
    [SerializeField, TextArea(4, 12)] private string body = "";

    [Header("Пароль")]
    [Tooltip("Какую цифру пароля узнаёт игрок (0 — первую). -1 — просто записка без цифры.")]
    [SerializeField] private int revealsSlot = -1;
    [SerializeField] private string clueSource = "Почта";

    [Header("Подсветка")]
    [Tooltip("Свет монитора: ярче, пока записка не прочитана")]
    [SerializeField] private Light2D screenLight;
    [SerializeField] private float readLightFactor = 0.35f;

    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 4f, 0f);

    private bool playerNear;
    private bool read;
    private InteractPrompt prompt;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        prompt = InteractPrompt.Create(transform, "E", promptOffset);

        // Цифру уже узнали до перезапуска уровня — монитор сразу «прочитан».
        if (revealsSlot >= 0 && PasswordPuzzle.Instance != null && PasswordPuzzle.Instance.IsFound(revealsSlot))
            MarkRead();
    }

    private void Update()
    {
        bool canUse = playerNear && ComputerScreen.CanOpen;
        prompt.Show(canUse);

        if (canUse && Input.GetKeyDown(KeyCode.E))
            ComputerScreen.ShowNote(screenSprite, title, body, OnClosed);
    }

    private void OnClosed()
    {
        if (revealsSlot >= 0 && PasswordPuzzle.Instance != null)
            PasswordPuzzle.Instance.Reveal(revealsSlot, clueSource);
        MarkRead();
    }

    private void MarkRead()
    {
        if (read)
            return;
        read = true;
        if (screenLight != null)
            screenLight.intensity *= readLightFactor;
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
