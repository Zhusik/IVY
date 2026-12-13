using System;
using System.Collections;
using UnityEngine;

public class Health : MonoBehaviour
{
    public int maxHealth = 3;
    public int health;

    [Tooltip("Секунды неуязвимости после удара")]
    [SerializeField] private float invulnerabilityTime = 1f;
    [Tooltip("Показывать сердечки на экране (только для игрока)")]
    [SerializeField] private bool showHud = true;

    /// <summary>(текущее, максимум)</summary>
    public event Action<int, int> OnHealthChanged;

    private PlayerMovement player;
    private SpriteRenderer spriteRenderer;
    private float invulnerableUntil;

    public bool IsInvulnerable => Time.time < invulnerableUntil;
    public bool IsDead => health <= 0;

    private void Awake()
    {
        health = maxHealth;
        player = GetComponent<PlayerMovement>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    private void Start()
    {
        if (player != null && showHud)
            HealthHUD.Create(this);

        OnHealthChanged?.Invoke(health, maxHealth);
    }

    /// <returns>true, если урон прошёл.</returns>
    public bool TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead || IsInvulnerable)
            return false;

        if (player != null && player.IsDead())
            return false;

        health = Mathf.Max(0, health - amount);
        OnHealthChanged?.Invoke(health, maxHealth);

        if (health <= 0)
        {
            if (player != null)
                player.Die();
            else
                Destroy(gameObject);
        }
        else
        {
            invulnerableUntil = Time.time + invulnerabilityTime;
            if (spriteRenderer != null)
                StartCoroutine(Blink());
        }

        return true;
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0)
            return;

        health = Mathf.Min(maxHealth, health + amount);
        OnHealthChanged?.Invoke(health, maxHealth);
    }

    private IEnumerator Blink()
    {
        Color original = spriteRenderer.color;
        Color hurt = new Color(1f, 0.4f, 0.4f, 0.6f);

        while (IsInvulnerable)
        {
            spriteRenderer.color = hurt;
            yield return new WaitForSeconds(0.08f);
            spriteRenderer.color = original;
            yield return new WaitForSeconds(0.08f);
        }

        spriteRenderer.color = original;
    }
}
