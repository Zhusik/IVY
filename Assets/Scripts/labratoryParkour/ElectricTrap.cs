using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Электроловушка: включается и выключается по таймеру, перед включением искрит.
/// Бьёт током игрока в зоне. Отключается навсегда, когда в лаборатории пропадает питание.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ElectricTrap : MonoBehaviour
{
    [Header("Цикл")]
    [SerializeField] private bool alwaysOn = false;
    [SerializeField] private float onTime = 1.5f;
    [SerializeField] private float offTime = 1.5f;
    [Tooltip("Сдвиг цикла, чтобы соседние ловушки работали «волной»")]
    [SerializeField] private float timeOffset = 0f;
    [SerializeField] private float warningTime = 0.4f;

    [Header("Урон")]
    [SerializeField] private int damage = 1;
    [SerializeField] private bool shutsDownWithPower = true;

    [Header("Визуал")]
    [SerializeField] private SpriteRenderer beam;
    [SerializeField] private Light2D glow;
    [SerializeField] private Color activeColor = new Color(0.4f, 0.9f, 1f, 1f);
    [SerializeField] private Color warningColor = new Color(0.4f, 0.9f, 1f, 0.25f);
    [SerializeField] private Color offColor = new Color(0.4f, 0.9f, 1f, 0f);

    private bool isActive;
    private bool shutDown;
    private float flickerTimer;

    public bool IsActive => isActive;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        if (PowerSystem.Instance != null && shutsDownWithPower)
            PowerSystem.Instance.OnPowerDown += ShutDown;
    }

    private void OnDestroy()
    {
        if (PowerSystem.Instance != null)
            PowerSystem.Instance.OnPowerDown -= ShutDown;
    }

    public void ShutDown()
    {
        shutDown = true;
        isActive = false;
        ApplyVisual(offColor, 0f);
    }

    private void Update()
    {
        if (shutDown)
            return;

        if (alwaysOn)
        {
            isActive = true;
            Flicker(activeColor, 1f);
            return;
        }

        float cycle = onTime + offTime;
        float t = Mathf.Repeat(Time.time + timeOffset, cycle);

        if (t < onTime)
        {
            isActive = true;
            Flicker(activeColor, 1f);
        }
        else
        {
            isActive = false;
            bool warning = t > cycle - warningTime;
            if (warning)
                Flicker(Random.value > 0.5f ? warningColor : offColor, 0.3f);
            else
                ApplyVisual(offColor, 0f);
        }
    }

    private void Flicker(Color color, float lightAmount)
    {
        flickerTimer -= Time.deltaTime;
        if (flickerTimer > 0f)
            return;

        flickerTimer = 0.05f;

        if (beam != null)
            beam.flipX = !beam.flipX; // дрожание разряда

        ApplyVisual(color, lightAmount * Random.Range(0.7f, 1.1f));
    }

    private void ApplyVisual(Color color, float lightAmount)
    {
        if (beam != null)
            beam.color = color;

        if (glow != null)
            glow.intensity = lightAmount * 1.5f;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!isActive)
            return;

        var player = other.GetComponentInParent<PlayerMovement>();
        if (player == null || player.IsDead())
            return;

        var health = player.GetComponent<Health>();
        if (health != null)
            health.TakeDamage(damage);
        else
            player.Die();
    }
}
