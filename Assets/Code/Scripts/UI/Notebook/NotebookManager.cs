using System.Collections.Generic;
using UnityEngine;

public class NotebookManager : MonoBehaviour {
    [SerializeField] private List<GameObject> _topLevelPages;
    [SerializeField] private List<GameObject> _pageTabs;
    
    private SheepNotebook _notebookController;
    
    public void ToggleNotebook() => _notebookController.ToggleNotebook();
    
    public void Initialize() {
        SheepNotebook[] notebooks = FindObjectsByType<SheepNotebook>(FindObjectsSortMode.None);
        foreach(SheepNotebook notebook in notebooks) {
            if(notebook.isOwner) {
                _notebookController = notebook;
            }
        }
    }

    public void NextPage() {
        
    }
    
}
