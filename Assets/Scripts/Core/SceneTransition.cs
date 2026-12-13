using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Единая точка смены сцен: плавное затемнение, защита от двойной загрузки
/// и от выхода за пределы Build Settings (после последней сцены — главное меню).
/// Объект создаётся сам при первом обращении, ничего ставить в сцену не нужно.
/// </summary>
public class SceneTransition : MonoBehaviour
{
    private const float FadeDuration = 0.35f;
    private const int MainMenuIndex = 0;

    private static SceneTransition instance;

    private CanvasGroup fadeGroup;
    private bool isLoading;

    public static bool IsLoading => instance != null && instance.isLoading;

    private static SceneTransition Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("[SceneTransition]");
                instance = go.AddComponent<SceneTransition>();
                DontDestroyOnLoad(go);
                instance.BuildOverlay();
            }
            return instance;
        }
    }

    public static void LoadScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("SceneTransition: пустое имя сцены.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"SceneTransition: сцены \"{sceneName}\" нет в Build Settings.");
            return;
        }

        Instance.StartLoad(() => SceneManager.LoadSceneAsync(sceneName));
    }

    public static void LoadScene(int buildIndex)
    {
        if (buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.Log($"SceneTransition: сцены с индексом {buildIndex} нет, возвращаемся в меню.");
            buildIndex = MainMenuIndex;
        }

        Instance.StartLoad(() => SceneManager.LoadSceneAsync(buildIndex));
    }

    public static void LoadNext() => LoadScene(SceneManager.GetActiveScene().buildIndex + 1);

    public static void LoadPrevious() => LoadScene(SceneManager.GetActiveScene().buildIndex - 1);

    public static void ReloadCurrent() => LoadScene(SceneManager.GetActiveScene().buildIndex);

    private void StartLoad(System.Func<AsyncOperation> load)
    {
        if (isLoading)
            return;

        StartCoroutine(LoadRoutine(load));
    }

    private IEnumerator LoadRoutine(System.Func<AsyncOperation> load)
    {
        isLoading = true;
        fadeGroup.blocksRaycasts = true;

        yield return Fade(0f, 1f);

        AsyncOperation op = load();
        while (op != null && !op.isDone)
            yield return null;

        yield return Fade(1f, 0f);

        fadeGroup.blocksRaycasts = false;
        isLoading = false;
    }

    private IEnumerator Fade(float from, float to)
    {
        float t = 0f;
        while (t < FadeDuration)
        {
            t += Time.unscaledDeltaTime;
            fadeGroup.alpha = Mathf.Lerp(from, to, t / FadeDuration);
            yield return null;
        }
        fadeGroup.alpha = to;
    }

    private void BuildOverlay()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        fadeGroup = gameObject.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 0f;
        fadeGroup.blocksRaycasts = false;
        fadeGroup.interactable = false;

        var imageGo = new GameObject("Fade");
        imageGo.transform.SetParent(transform, false);
        var image = imageGo.AddComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = true;

        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
