using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Терминал. Подойди и удерживай E, чтобы взломать.
/// Сообщает PowerSystem и вызывает onHacked (например, VineGrowth.Grow).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class TerminalInteraction : MonoBehaviour
{
    [SerializeField] private float hackTime = 1.2f;
    [SerializeField] private bool countsForPower = true;
    [SerializeField] private SpriteRenderer screen;
    [SerializeField] private Color lockedColor = new Color(1f, 0.3f, 0.3f);
    [SerializeField] private Color hackedColor = new Color(0.3f, 1f, 0.4f);
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 1.6f, 0f);
    [SerializeField] private UnityEvent onHacked;

    private bool playerNear;
    private bool hacked;
    private float progress;
    private InteractPrompt prompt;

    public bool IsHacked => hacked;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        prompt = InteractPrompt.Create(transform, "Держи E", promptOffset);
        if (screen != null)
            screen.color = lockedColor;
    }

    private void Update()
    {
        if (hacked)
            return;

        bool canHack = playerNear && !DialogueManager.IsDialoguePlaying;
        prompt.Show(canHack);

        if (!canHack)
        {
            progress = 0f;
            return;
        }

        if (Input.GetKey(KeyCode.E))
        {
            progress += Time.deltaTime / hackTime;
            prompt.SetText($"Взлом {Mathf.RoundToInt(Mathf.Clamp01(progress) * 100)}%");

            if (screen != null)
                screen.color = Color.Lerp(lockedColor, hackedColor, progress) *
                               (Random.value > 0.3f ? 1f : 0.7f);

            if (progress >= 1f)
                Hack();
        }
        else if (progress > 0f)
        {
            progress = 0f;
            prompt.SetText("Держи E");
            if (screen != null)
                screen.color = lockedColor;
        }
    }

    private void Hack()
    {
        hacked = true;
        prompt.Show(false);

        if (screen != null)
            screen.color = hackedColor;

        if (countsForPower && PowerSystem.Instance != null)
            PowerSystem.Instance.ReportTerminalHacked();

        onHacked?.Invoke();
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
