using UnityEngine;

public class FinishPortal2D : MonoBehaviour
{
    [Tooltip("Имя сцены. Пусто — следующая сцена в Build Settings.")]
    [SerializeField] private string targetScene = "";

    private bool completed = false;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (completed)
            return;

        PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

        if (player == null || player.IsDead())
            return;

        completed = true;
        player.DisableMovement();

        if (string.IsNullOrEmpty(targetScene))
            SceneTransition.LoadNext();
        else
            SceneTransition.LoadScene(targetScene);
    }
}
