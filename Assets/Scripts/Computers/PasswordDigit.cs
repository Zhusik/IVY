using UnityEngine;

/// <summary>
/// Цифра пароля, нарисованная на стене. Подберись к ней вплотную — и она
/// запишется на плашку «ПАРОЛЬ». Обычно висит высоко: до неё надо допрыгать.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class PasswordDigit : MonoBehaviour
{
    [Tooltip("Какая это цифра пароля по счёту (0 — первая)")]
    [SerializeField] private int slot;
    [SerializeField] private string source = "Надпись на стене";

    [Header("Визуал")]
    [SerializeField] private SpriteRenderer[] highlight;
    [SerializeField] private Color foundColor = new Color(0.6f, 1f, 0.65f, 1f);

    private bool found;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        if (PasswordPuzzle.Instance != null && PasswordPuzzle.Instance.IsFound(slot))
            MarkFound();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (found || !other.CompareTag("Player"))
            return;

        PasswordPuzzle.Instance?.Reveal(slot, source);
        MarkFound();
    }

    private void MarkFound()
    {
        found = true;
        if (highlight == null)
            return;
        foreach (var sr in highlight)
        {
            if (sr != null)
                sr.color = foundColor;
        }
    }
}
