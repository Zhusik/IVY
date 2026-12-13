using System.Collections;
using UnityEngine;

/// <summary>
/// Загружает сцену по вызову Load() — удобно вешать на UnityEvent (терминал, кнопка).
/// Перед переходом может показать диалог и/или подождать.
/// </summary>
public class SceneLoader : MonoBehaviour
{
    [Tooltip("Имя сцены. Пусто — следующая сцена в Build Settings.")]
    [SerializeField] private string targetScene = "";
    [SerializeField] private float delay = 1f;
    [Tooltip("Диалог перед переходом (необязательно)")]
    [SerializeField] private TextAsset dialogueBefore;

    private bool started;

    public void Load()
    {
        if (started)
            return;
        started = true;
        StartCoroutine(LoadRoutine());
    }

    private IEnumerator LoadRoutine()
    {
        var player = FindAnyObjectByType<PlayerMovement>();
        if (player != null)
            player.DisableMovement();

        yield return new WaitForSeconds(delay);

        var manager = DialogueManager.GetInstance();
        if (dialogueBefore != null && manager != null)
        {
            manager.EnterDialogueMode(dialogueBefore);
            yield return null;
            while (DialogueManager.IsDialoguePlaying)
                yield return null;
        }

        if (string.IsNullOrEmpty(targetScene))
            SceneTransition.LoadNext();
        else
            SceneTransition.LoadScene(targetScene);
    }
}
