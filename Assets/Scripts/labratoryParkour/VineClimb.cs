using UnityEngine;

/// <summary>
/// Зона, по которой можно лезть: игрок внутри + W/S = лазание, пробел — спрыгнуть.
/// Нужен Collider2D с isTrigger. Работает и с лестницами.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class VineClimb : MonoBehaviour
{
    private PlayerMovement playerInside;

    private void Reset()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerMovement>();
        if (player == null || player == playerInside)
            return;

        playerInside = player;
        player.SetVineContact(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerMovement>();
        if (player == null || player != playerInside)
            return;

        playerInside = null;
        player.SetVineContact(false);
    }

    private void OnDisable()
    {
        if (playerInside != null)
        {
            playerInside.SetVineContact(false);
            playerInside = null;
        }
    }
}
