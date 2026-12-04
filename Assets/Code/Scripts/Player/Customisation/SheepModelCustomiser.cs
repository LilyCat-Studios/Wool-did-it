using UnityEngine;

public class SheepModelCustomiser : MonoBehaviour
{
    [Header("Model Settings")]
    [SerializeField] private Transform _modelHolder;
    [SerializeField] private GameObject[] _models;

    private int _currentModelIndex = 0;
    private GameObject _currentModel;

    private void Start()
    {
        UpdateModel();
    }

    public void NextModel()
    {
        if (_models.Length == 0) return;

        _currentModelIndex++;

        if (_currentModelIndex >= _models.Length)
        {
            _currentModelIndex = 0;
        }

        UpdateModel();
    }

    public void PreviousModel()
    {
        if (_models.Length == 0) return;

        _currentModelIndex--;

        if (_currentModelIndex < 0)
        {
            _currentModelIndex = _models.Length - 1;
        }

        UpdateModel();
    }

    private void UpdateModel()
    {
        if (_modelHolder == null || _models.Length == 0)
        {
            return;
        }

        if (_currentModel != null)
        {
            Destroy(_currentModel);
        }

        if (_models[_currentModelIndex] == null)
        {
            _currentModel = null;
            return;
        }

        _currentModel = Instantiate(_models[_currentModelIndex], _modelHolder);

        _currentModel.transform.localPosition = Vector3.zero;
        _currentModel.transform.localRotation = Quaternion.identity;
        _currentModel.transform.localScale = Vector3.one;
    }
}