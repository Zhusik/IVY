using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Дверь лаборатории. Заперта, пока есть питание (PowerSystem).
/// Когда открыта — подойди и нажми E, чтобы перейти дальше.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LaboratoryDoor : MonoBehaviour
{
    [Tooltip("Имя сцены. Пусто — следующая сцена в Build Settings.")]
    [SerializeField] private string targetScene = "";
    [SerializeField] private bool requiresPowerDown = true;

    [Header("Визуал")]
    [SerializeField] private SpriteRenderer doorRenderer;
    [SerializeField] private Light2D statusLight;
    [SerializeField] private Color lockedTint = new Color(0.6f, 0.6f, 0.7f);
    [SerializeField] private Color lockedLight = new Color(1f, 0.2f, 0.2f);
    [SerializeField] private Color openLight = new Color(0.3f, 1f, 0.4f);
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 6.6f, 0f);

    private bool isOpen;
    private bool playerNear;
    private bool used;
    private InteractPrompt prompt;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        prompt = InteractPrompt.Create(transform, "E", promptOffset);

        bool locked = requiresPowerDown && PowerSystem.Instance != null && PowerSystem.Instance.IsPowered;
        if (locked)
            PowerSystem.Instance.OnPowerDown += Open;

        SetOpen(!locked);
    }

    private void OnDestroy()
    {
        if (PowerSystem.Instance != null)
            PowerSystem.Instance.OnPowerDown -= Open;
    }

    public void Open() => SetOpen(true);

    private void SetOpen(bool open)
    {
        isOpen = open;

        if (doorRenderer != null)
            doorRenderer.color = open ? Color.white : lockedTint;

        if (statusLight != null)
            statusLight.color = open ? openLight : lockedLight;

        RefreshPrompt();
    }

    private void Update()
    {
        if (used || !playerNear)
            return;

        if (Input.GetKeyDown(KeyCode.E) && isOpen && !DialogueManager.IsDialoguePlaying)
        {
            used = true;
            prompt.Show(false);

            if (string.IsNullOrEmpty(targetScene))
                SceneTransition.LoadNext();
            else
                SceneTransition.LoadScene(targetScene);
        }
    }

    private void RefreshPrompt()
    {
        if (prompt == null)
            return;

        prompt.SetText(isOpen ? "E" : "Заперто");
        prompt.Show(playerNear && !used);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNear = true;
        RefreshPrompt();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerNear = false;
        RefreshPrompt();
    }
}
