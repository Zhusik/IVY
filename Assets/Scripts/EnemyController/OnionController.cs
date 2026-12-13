using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Лук-наблюдатель: отдыхает, потом мигает (предупреждение) и «смотрит».
/// Пока смотрит, игрок в его зоне получает урон.
/// </summary>
public class OnionController : MonoBehaviour
{
    [Header("Player target")]
    [Tooltip("Если пусто — найдётся сам")]
    public Health playerHealth;
    public int damage = 1;

    [Header("Watch settings")]
    [SerializeField] float watchTime = 3f;
    [SerializeField] float restTime = 2f;
    [Tooltip("Сколько секунд мигает перед атакой")]
    [SerializeField] float warningTime = 0.6f;
    [SerializeField] bool snapToHeight = true;
    [SerializeField] float targetHeight = 4.2f;

    [Header("Attack Range")]
    [SerializeField] float attackRange = 5f;
    [SerializeField] Color attackColor = Color.red;
    [SerializeField] float lightIntensity = 1.5f;

    private Animator anim;
    private bool isWatching = false;
    private Light2D attackLight;

    private const string WATCH_PARAM = "isWatching";

    public bool IsWatching => isWatching;

    private void Start()
    {
        if (snapToHeight)
        {
            Vector3 p = transform.position;
            p.y = targetHeight;
            transform.position = p;
        }

        anim = GetComponent<Animator>();

        if (playerHealth == null)
        {
            var player = FindAnyObjectByType<PlayerMovement>();
            if (player != null)
                playerHealth = player.GetComponent<Health>();
        }

        // Свет зоны атаки. В проекте 2D-рендерер, поэтому нужен Light2D, а не обычный Light.
        // Без глобального света сцена с Light2D становится чёрной — подстрахуемся.
        Lighting2DUtil.EnsureGlobalLight();
        var lightGo = new GameObject("AttackLight");
        lightGo.transform.SetParent(transform, false);
        attackLight = lightGo.AddComponent<Light2D>();
        attackLight.lightType = Light2D.LightType.Point;
        attackLight.pointLightOuterRadius = attackRange;
        attackLight.pointLightInnerRadius = attackRange * 0.3f;
        attackLight.color = attackColor;
        attackLight.intensity = 0f;

        StartCoroutine(WatchCycle());
    }

    private IEnumerator WatchCycle()
    {
        // Разные луки не должны моргать синхронно.
        yield return new WaitForSeconds(Random.Range(0f, restTime));

        while (enabled)
        {
            // Отдых
            SetWatching(false);
            attackLight.intensity = 0f;
            yield return new WaitForSeconds(Mathf.Max(0f, restTime - warningTime));

            // Предупреждение: мигаем
            float t = 0f;
            while (t < warningTime)
            {
                t += Time.deltaTime;
                attackLight.intensity = Mathf.PingPong(t * 8f, 1f) * lightIntensity * 0.5f;
                yield return null;
            }

            // Атака
            SetWatching(true);
            attackLight.intensity = lightIntensity;
            yield return new WaitForSeconds(watchTime);
        }
    }

    private void SetWatching(bool value)
    {
        isWatching = value;
        if (anim != null)
            anim.SetBool(WATCH_PARAM, value);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        if (!isWatching || !collision.CompareTag("Player"))
            return;

        // У Health есть неуязвимость после удара, так что урон не идёт каждый кадр.
        Health target = playerHealth != null ? playerHealth : collision.GetComponentInParent<Health>();
        if (target != null)
            target.TakeDamage(damage);
        else
            collision.GetComponentInParent<PlayerMovement>()?.Die();
    }
}
