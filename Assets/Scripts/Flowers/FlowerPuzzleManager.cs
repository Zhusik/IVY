using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FlowerPuzzleManager : MonoBehaviour
{
    [Header("Аниматоры цветов")]
    public Animator redAnimator;
    public Animator blueAnimator;
    public Animator yellowAnimator;
    public Animator purpleAnimator;

    [Header("Объекты цветов (скрываются после решения)")]
    public GameObject redFlowerObject;
    public GameObject blueFlowerObject;
    public GameObject yellowFlowerObject;
    public GameObject purpleFlowerObject;

    [Header("Имя bool-параметра в Animator")]
    public string boolName = "IsOpen";

    [Header("После решения")]
    [Tooltip("Пауза, чтобы игрок увидел раскрывшиеся цветы")]
    [SerializeField] private float delayBeforeNextLevel = 1.2f;

    // Состояние храним сами: Animator — только картинка, и его GetBool
    // не работает, если объект выключен.
    private readonly Dictionary<Animator, bool> openState = new Dictionary<Animator, bool>();
    private bool puzzleCompleted = false;

    public bool IsCompleted => puzzleCompleted;

    private void Start()
    {
        foreach (var anim in AllAnimators())
        {
            if (anim != null && !openState.ContainsKey(anim))
                openState[anim] = anim.isActiveAndEnabled && anim.GetBool(boolName);
        }
    }

    /// <summary>
    /// Переключает один цветок. Победу НЕ проверяет — это делает кнопка
    /// после всех своих переключений (иначе загадка засчитывалась посреди хода).
    /// </summary>
    public void ToggleFlower(Animator anim)
    {
        if (anim == null || puzzleCompleted)
            return;

        bool newState = !IsOpen(anim);
        openState[anim] = newState;

        if (anim.isActiveAndEnabled)
            anim.SetBool(boolName, newState);
    }

    /// <summary>Переключает сразу несколько цветков и потом проверяет победу.</summary>
    public void PressButton(params Animator[] flowers)
    {
        if (puzzleCompleted)
            return;

        foreach (var flower in flowers)
            ToggleFlower(flower);

        CheckWin();
    }

    public void CheckWin()
    {
        if (puzzleCompleted)
            return;

        if (redAnimator == null ||
            blueAnimator == null ||
            yellowAnimator == null ||
            purpleAnimator == null)
        {
            Debug.LogWarning("FlowerPuzzleManager: назначены не все аниматоры цветов!");
            return;
        }

        bool allOpen =
            IsOpen(redAnimator) &&
            IsOpen(blueAnimator) &&
            IsOpen(yellowAnimator) &&
            IsOpen(purpleAnimator);

        if (!allOpen)
            return;

        puzzleCompleted = true;
        Debug.Log("Загадка с цветами решена!");
        StartCoroutine(FinishRoutine());
    }

    private IEnumerator FinishRoutine()
    {
        yield return new WaitForSeconds(delayBeforeNextLevel);

        if (redFlowerObject != null) redFlowerObject.SetActive(false);
        if (blueFlowerObject != null) blueFlowerObject.SetActive(false);
        if (yellowFlowerObject != null) yellowFlowerObject.SetActive(false);
        if (purpleFlowerObject != null) purpleFlowerObject.SetActive(false);

        LoadNextLevel();
    }

    public void LoadNextLevel()
    {
        SceneTransition.LoadNext();
    }

    private bool IsOpen(Animator anim)
    {
        return anim != null && openState.TryGetValue(anim, out bool open) && open;
    }

    private IEnumerable<Animator> AllAnimators()
    {
        yield return redAnimator;
        yield return blueAnimator;
        yield return yellowAnimator;
        yield return purpleAnimator;
    }
}
