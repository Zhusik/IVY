using UnityEngine;

/// <summary>
/// Финальный экран: через паузу любая клавиша (или таймер) возвращает в главное меню.
/// </summary>
public class EndingScreen : MonoBehaviour
{
    [SerializeField] private float minShowTime = 2f;
    [SerializeField] private float autoReturnTime = 15f;
    [SerializeField] private string menuScene = "MainMenu";

    private float timer;
    private bool leaving;

    private void Update()
    {
        if (leaving)
            return;

        timer += Time.deltaTime;

        bool pressed = timer > minShowTime && (Input.anyKeyDown);
        if (pressed || timer > autoReturnTime)
        {
            leaving = true;
            SceneTransition.LoadScene(menuScene);
        }
    }
}
