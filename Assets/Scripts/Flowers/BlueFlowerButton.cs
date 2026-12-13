using UnityEngine;

public class BlueFlowerButton : MonoBehaviour
{
    public FlowerPuzzleManager puzzle;

    // Синяя: синий и соседи (красный, жёлтый)
    public void OnClick()
    {
        if (puzzle == null)
            return;

        puzzle.PressButton(puzzle.redAnimator, puzzle.blueAnimator, puzzle.yellowAnimator);
    }
}
