using System.Collections.Generic;
using UnityEngine;

public class StatsPanel : MonoBehaviour
{
    [SerializeField] private Transform _rowsParent;
    [SerializeField] private StatRowView _rowPrefab;
    [SerializeField] private StatRowView _totalRow;

    private readonly List<StatRowView> _spawnedRows = new();

    public void Show(List<StatRowData> rows, string totalPoints)
    {
        Clear();
        gameObject.SetActive(true);

        foreach (StatRowData row in rows)
        {
            StatRowView view = Instantiate(_rowPrefab, _rowsParent);
            view.Set(row.Label, row.Amount, row.Points);
            _spawnedRows.Add(view);
        }

        // Keep the Total row pinned at the bottom
        _totalRow.transform.SetAsLastSibling();
        _totalRow.Set("Total", "", totalPoints);
    }

    public void Hide()
    {
        Clear();
        gameObject.SetActive(false);
    }

    private void Clear()
    {
        foreach (StatRowView row in _spawnedRows)
            if (row != null) Destroy(row.gameObject);
        _spawnedRows.Clear();
    }
}
