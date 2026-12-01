using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RebindRow : MonoBehaviour
{
    [SerializeField] private TMP_Text _labelText; 
    [SerializeField] private TMP_Text _keyText;
    [SerializeField] private Button _button;

    public Button Button => _button;
    
    public void SetLabel(string label) => _labelText.text = label;
    public void SetKey(string key) => _keyText.text = key;
}