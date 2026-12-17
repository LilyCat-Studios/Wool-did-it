using System.Collections.Generic;
using UnityEngine;

public class NotebookManager : MonoBehaviour {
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
    
}
