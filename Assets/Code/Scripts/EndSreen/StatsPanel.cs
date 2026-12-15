using System.Collections.Generic;
using UnityEngine;

public class StatsPanel : MonoBehaviour
{
    [SerializeField] private Transform _rowsParent;
    [SerializeField] private StatRowView _rowPrefab;
    [SerializeField] private StatRowView _totalRow;

    private readonly List<StatRowView> _spawnedRows = new();

    public void Show(PersonalEndGameStats stats)
    {
        Clear();
        gameObject.SetActive(true);

        foreach (StatEntry entry in stats.GetAllEntries())
        {
            StatRowView view = Instantiate(_rowPrefab, _rowsParent);
            view.Set(entry.Label, entry.Count.ToString(), entry.Points.ToString());
            _spawnedRows.Add(view);
        }

        // Keep the Total row pinned at the bottom
        _totalRow.transform.SetAsLastSibling();
        _totalRow.Set("Total", "", stats.TotalPoints.ToString());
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
