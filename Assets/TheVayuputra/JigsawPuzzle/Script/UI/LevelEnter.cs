using JigsawPuzzleGame;
using UnityEngine;

public class LevelEnter : MonoBehaviour
{
    // Play always continues from the player's current level, even if an
    // earlier level was opened for replay and left unfinished.
    public void BtnClick()
    {
        if (ScenceHandler.Instance == null)
            return;

        GameData.ClearActivePlayLevel();
        ScenceHandler.Instance.LoadScene(SceneName.GamePlay);
    }
}
