using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class ChasingWall2D : MonoBehaviour
{
    [Header("Настройки стены")]
    [SerializeField] private float wallSpeed = 4f;
    [SerializeField] private float startDelay = 2f;
    [Tooltip("Прирост скорости в секунду (0 — постоянная скорость)")]
    [SerializeField] private float acceleration = 0.05f;
    [SerializeField] private float maxSpeed = 7f;

    [Header("Догонялки")]
    [Tooltip("Если стена отстала от игрока дальше этого расстояния, она ускоряется — нельзя «убежать навсегда».")]
    [SerializeField] private float catchUpDistance = 14f;
    [SerializeField] private float catchUpMultiplier = 1.8f;
    [Tooltip("После респауна на чекпоинте стена появляется на таком расстоянии позади игрока")]
    [SerializeField] private float respawnGap = 16f;

    [Header("Игрок")]
    [SerializeField] private Transform player;

    private Rigidbody2D rb;
    private float timer = 0f;
    private bool active = false;
    private bool stopped = false;
    private float currentSpeed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        GetComponent<Collider2D>().isTrigger = true;
        currentSpeed = wallSpeed;
    }

    private void Start()
    {
        if (player == null)
        {
            var found = FindAnyObjectByType<PlayerMovement>();
            if (found != null)
                player = found.transform;
        }

        // Респаун на чекпоинте: стена не должна оставаться в самом начале уровня.
        if (CheckpointSystem.TryGet(out Vector3 spawn) && spawn.x - respawnGap > rb.position.x)
        {
            var pos = new Vector2(spawn.x - respawnGap, rb.position.y);
            rb.position = pos;
            transform.position = pos;
        }
    }

    /// <summary>Останавливает погоню: лоза больше не опасна и медленно отступает.</summary>
    public void Stop()
    {
        stopped = true;
        active = false;
    }

    private void Update()
    {
        // Пока идёт диалог, погоня на паузе.
        if (active || stopped || DialogueManager.IsDialoguePlaying)
            return;

        timer += Time.deltaTime;

        if (timer >= startDelay)
            active = true;
    }

    private void FixedUpdate()
    {
        if (stopped)
        {
            rb.MovePosition(rb.position + Vector2.left * 3f * Time.fixedDeltaTime);
            return;
        }

        if (!active || DialogueManager.IsDialoguePlaying)
            return;

        currentSpeed = Mathf.Min(maxSpeed, currentSpeed + acceleration * Time.fixedDeltaTime);

        float speed = currentSpeed;
        if (player != null && player.position.x - rb.position.x > catchUpDistance)
            speed *= catchUpMultiplier;

        rb.MovePosition(rb.position + Vector2.right * speed * Time.fixedDeltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (stopped)
            return;

        PlayerMovement playerMovement = other.GetComponentInParent<PlayerMovement>();

        if (playerMovement != null)
        {
            active = false;
            playerMovement.Die();
        }
    }
}
