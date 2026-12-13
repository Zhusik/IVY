using UnityEngine;

/// <summary>
/// Платформа, которая ездит между двумя точками. Игрок на ней едет вместе с ней
/// (PlayerMovement добавляет Velocity платформы к своей скорости).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    [Tooltip("Смещение второй точки относительно стартовой позиции")]
    [SerializeField] private Vector2 travel = new Vector2(4f, 0f);
    [SerializeField] private float speed = 2f;
    [SerializeField] private float pauseAtEnds = 0.5f;

    private Rigidbody2D rb;
    private Vector2 startPoint;
    private Vector2 endPoint;
    private bool toEnd = true;
    private float pauseTimer;

    public Vector2 Velocity { get; private set; }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        startPoint = rb.position;
        endPoint = startPoint + travel;
    }

    private void FixedUpdate()
    {
        if (pauseTimer > 0f)
        {
            pauseTimer -= Time.fixedDeltaTime;
            Velocity = Vector2.zero;
            return;
        }

        Vector2 target = toEnd ? endPoint : startPoint;
        Vector2 next = Vector2.MoveTowards(rb.position, target, speed * Time.fixedDeltaTime);
        Velocity = (next - rb.position) / Time.fixedDeltaTime;
        rb.MovePosition(next);

        if ((next - target).sqrMagnitude < 0.0001f)
        {
            toEnd = !toEnd;
            pauseTimer = pauseAtEnds;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 from = Application.isPlaying ? (Vector3)startPoint : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(from, from + (Vector3)travel);
        Gizmos.DrawWireSphere(from + (Vector3)travel, 0.2f);
    }
}
