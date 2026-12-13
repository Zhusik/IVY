using UnityEngine;

/// <summary>
/// Зона мгновенной смерти: пропасть под уровнем, кислота, шипы.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class KillZone : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerMovement>();
        if (player != null)
            player.Die();
    }
}
