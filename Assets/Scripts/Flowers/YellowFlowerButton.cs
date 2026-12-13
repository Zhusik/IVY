using UnityEngine;

public class YellowFlowerButton : MonoBehaviour
{
    public FlowerPuzzleManager puzzle;

    // Жёлтая: жёлтый и соседи (синий, фиолетовый)
    public void OnClick()
    {
        if (puzzle == null)
            return;

        puzzle.PressButton(puzzle.blueAnimator, puzzle.yellowAnimator, puzzle.purpleAnimator);
    }
}
