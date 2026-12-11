using UnityEngine;

public class GuessingTestManager : MonoBehaviour
{
    [Header("Correct Answers")]
    [SerializeField] private int _correctWhoIndex = 1;
    [SerializeField] private int _correctWhatIndex = 2;
    [SerializeField] private int _correctWhereIndex = 0;

    private bool _hasGuessed;

    public void CheckGuess(RotatingImages selections)
    {
        if (_hasGuessed)
        {
            Debug.LogWarning("You have already made your guess!");
            return;
        }

        // Lock the guessing system
        _hasGuessed = true;

        int guessedWho = selections.GetSelection(0);
        int guessedWhat = selections.GetSelection(1);
        int guessedWhere = selections.GetSelection(2);

        bool whoCorrect = guessedWho == _correctWhoIndex;
        bool whatCorrect = guessedWhat == _correctWhatIndex;
        bool whereCorrect = guessedWhere == _correctWhereIndex;

        Debug.Log("========== FINAL GUESS ==========");

        Debug.Log($"Who: {(whoCorrect ? "CORRECT" : "INCORRECT")}");
        Debug.Log($"What: {(whatCorrect ? "CORRECT" : "INCORRECT")}");
        Debug.Log($"Where: {(whereCorrect ? "CORRECT" : "INCORRECT")}");

        if (whoCorrect && whatCorrect && whereCorrect)
        {
            Debug.Log("YOU WIN! You solved the murder!");
        }
        else
        {
            Debug.Log("GAME OVER! Your guess was incorrect.");
        }

        Debug.Log("================================");
    }
}