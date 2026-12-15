using UnityEngine;

public class TestGivePoints : MonoBehaviour
{
    [SerializeField] private PlayerPoints _playerPoints;
    [SerializeField] private int _pointsToAdd = 1000;

    [ContextMenu("Add Test Points")]
    private void AddTestPoints()
    {
        if (_playerPoints == null)
        {
            Debug.LogError("PlayerPoints is niet gekoppeld!");
            return;
        }

        _playerPoints.TryAddPoints(_pointsToAdd);

        Debug.Log($"{_pointsToAdd} testpunten toegevoegd!");
    }
}