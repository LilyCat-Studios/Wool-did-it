using System.Collections;
using System.Collections.Generic;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Serialization;

public class NotebookManager : MonoBehaviour {
    [SerializeField] private List<GameObject> _topLevelPages;
    [SerializeField] private List<GameObject> _pageTabs;
    [SerializeField] private Animator _pageFlipAnimator;
    
    private int _pageIndex = 0;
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

    // public void NextPage() {
    //     if(_pageIndex < _pageTabs.Count) {
    //         _pageIndex++;
    //     }
    //     _pageFlipController
    // }

    public void SwitchToPage(int newPageIndex) {
        if(newPageIndex == _pageIndex) {
            return;
        } else if(newPageIndex > _pageIndex) {
            _pageIndex = newPageIndex;
        } else {
            _pageFlipAnimator.Play("FlipPageL2R");
            _pageIndex = newPageIndex;
        }
    }

    private IEnumerator SetPage() {
        yield break;
    }
}
