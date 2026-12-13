using UnityEngine;

public class PurpleFlowerButton : MonoBehaviour
{
    public FlowerPuzzleManager puzzle;

    // Фиолетовая: фиолетовый и сосед жёлтый
    public void OnClick()
    {
        if (puzzle == null)
            return;

        puzzle.PressButton(puzzle.yellowAnimator, puzzle.purpleAnimator);
    }
}
