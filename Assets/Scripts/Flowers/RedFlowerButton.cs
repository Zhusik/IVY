using UnityEngine;

public class RedFlowerButton : MonoBehaviour
{
    public FlowerPuzzleManager puzzle;

    // Красная: красный и сосед синий
    public void OnClick()
    {
        if (puzzle == null)
            return;

        puzzle.PressButton(puzzle.redAnimator, puzzle.blueAnimator);
    }
}
