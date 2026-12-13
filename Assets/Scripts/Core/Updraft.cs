using UnityEngine;

/// <summary>
/// Поток воздуха от вентилятора: пока игрок внутри зоны, его плавно поднимает вверх.
/// Может работать с перебоями (onTime / offTime) — тогда перед выключением мигает.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Updraft : MonoBehaviour
{
    [Header("Подъём")]
    [SerializeField] private float liftSpeed = 9f;
    [Tooltip("Как быстро скорость игрока подтягивается к liftSpeed")]
    [SerializeField] private float acceleration = 45f;

    [Header("Режим работы")]
    [SerializeField] private bool alwaysOn = true;
    [SerializeField] private float onTime = 2.5f;
    [SerializeField] private float offTime = 1.5f;
    [SerializeField] private float timeOffset = 0f;

    [Header("Визуал (необязательно)")]
    [SerializeField] private Transform spinner;
    [SerializeField] private SpriteRenderer streaks;
    [SerializeField] private float streakSpeed = 4f;

    private Rigidbody2D playerBody;
    private PlayerMovement player;
    private float spinSpeed;
    private float streakShift;
    private Vector3 streakBase;

    public bool IsOn { get; private set; } = true;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
        if (streaks != null)
            streakBase = streaks.transform.localPosition;
    }

    private void Update()
    {
        IsOn = alwaysOn || Mathf.Repeat(Time.time + timeOffset, onTime + offTime) < onTime;

        // Лопасти раскручиваются и останавливаются плавно.
        spinSpeed = Mathf.MoveTowards(spinSpeed, IsOn ? 900f : 0f, 1200f * Time.deltaTime);
        if (spinner != null)
            spinner.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);

        if (streaks != null)
        {
            streaks.enabled = IsOn;
            // Сдвигаем на один период текстуры — так движение бесшовное.
            float period = streaks.sprite != null ? streaks.sprite.bounds.size.y : 1f;
            streakShift = Mathf.Repeat(streakShift + streakSpeed * Time.deltaTime, period);
            streaks.transform.localPosition = streakBase + new Vector3(0f, streakShift, 0f);

            // За полсекунды до выключения поток «мигает» — предупреждение.
            float alpha = 0.55f;
            if (!alwaysOn)
            {
                float t = Mathf.Repeat(Time.time + timeOffset, onTime + offTime);
                if (t > onTime - 0.5f && t < onTime)
                    alpha = Mathf.PingPong(Time.time * 6f, 0.55f);
            }
            var c = streaks.color;
            c.a = alpha;
            streaks.color = c;
        }
    }

    private void FixedUpdate()
    {
        if (!IsOn || playerBody == null || player == null || player.IsDead() || player.IsClimbing)
            return;

        Vector2 v = playerBody.linearVelocity;
        v.y = Mathf.MoveTowards(v.y, liftSpeed, acceleration * Time.fixedDeltaTime);
        playerBody.linearVelocity = v;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var pm = other.GetComponentInParent<PlayerMovement>();
        if (pm == null)
            return;
        player = pm;
        playerBody = pm.GetComponent<Rigidbody2D>();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        var pm = other.GetComponentInParent<PlayerMovement>();
        if (pm != null && pm == player)
        {
            player = null;
            playerBody = null;
        }
    }
}
