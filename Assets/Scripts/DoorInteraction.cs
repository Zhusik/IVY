using UnityEngine;

public class DoorInteraction : MonoBehaviour
{
    [Tooltip("Если имя сцены не задано: true — следующая сцена в Build Settings, false — предыдущая")]
    public bool goNext = true;

    [Tooltip("Имя сцены, куда ведёт дверь. Надёжнее, чем номер в Build Settings.")]
    [SerializeField] private string targetScene = "";

    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [Tooltip("Через сколько секунд стояния у двери персонаж тянет к ней руку")]
    [SerializeField] private float handRaiseDelay = 2f;
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 2.2f, 0f);

    [Header("Замок (необязательно)")]
    [Tooltip("Дверь откроется только после этого разговора")]
    [SerializeField] private InRange requiredConversation;
    [Tooltip("Дверь откроется только после входа в этот компьютер")]
    [SerializeField] private SecurityComputer requiredComputer;
    [SerializeField] private string lockedText = "Сначала поговори";

    private const string HAND_RAISED = "IsHandRaised";

    private bool playerIsNear = false;
    private Animator playerAnimator;
    private Rigidbody2D playerBody;
    private float standingTime = 0f;
    private bool animationStarted = false;
    private bool used = false;
    private InteractPrompt prompt;

    private void Start()
    {
        prompt = InteractPrompt.Create(transform, "E", promptOffset);
    }

    private void Update()
    {
        if (!playerIsNear || used)
            return;

        UpdateHandRaise();

        bool locked = IsLocked;
        prompt.SetText(locked ? lockedText : "E");

        if (Input.GetKeyDown(interactKey) && !locked)
            Use();
    }

    private bool IsLocked =>
        (requiredConversation != null && !requiredConversation.HasTalked) ||
        (requiredComputer != null && !requiredComputer.IsUnlocked);

    private void UpdateHandRaise()
    {
        if (playerAnimator == null || playerBody == null)
            return;

        bool standing = playerBody.linearVelocity.sqrMagnitude < 0.01f;

        if (standing)
        {
            standingTime += Time.deltaTime;
            if (standingTime >= handRaiseDelay && !animationStarted)
            {
                playerAnimator.SetBool(HAND_RAISED, true);
                animationStarted = true;
            }
        }
        else
        {
            standingTime = 0f;
            if (animationStarted)
            {
                playerAnimator.SetBool(HAND_RAISED, false);
                animationStarted = false;
            }
        }
    }

    private void Use()
    {
        if (DialogueManager.IsDialoguePlaying)
            return;

        used = true;
        prompt.Show(false);

        if (!string.IsNullOrEmpty(targetScene))
            SceneTransition.LoadScene(targetScene);
        else if (goNext)
            SceneTransition.LoadNext();
        else
            SceneTransition.LoadPrevious();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player"))
            return;

        playerIsNear = true;
        playerAnimator = collision.GetComponent<Animator>();
        playerBody = collision.attachedRigidbody;
        standingTime = 0f;
        animationStarted = false;
        prompt?.Show(!used);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player"))
            return;

        playerIsNear = false;
        if (playerAnimator != null)
            playerAnimator.SetBool(HAND_RAISED, false);

        playerAnimator = null;
        playerBody = null;
        standingTime = 0f;
        animationStarted = false;
        prompt?.Show(false);
    }
}
