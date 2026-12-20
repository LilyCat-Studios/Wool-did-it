using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NotebookManager : MonoBehaviour {
    [SerializeField] private List<GameObject> _topLevelPages;
    [SerializeField] private List<GameObject> _pageTabs;
    [SerializeField] private Animator _pageFlipAnimator;

    private int _pageIndex = 1;
    private List<TabMove> _tabMoveList = new();
    private SheepNotebook _notebookController;
    private Transform _pageFlipTransform;
    
    public void ToggleNotebook() => _notebookController.ToggleNotebook();

    private void Start() {
        _pageFlipTransform = _pageFlipAnimator.transform;
    }

    public void Initialize() {
        SheepNotebook[] notebooks = FindObjectsByType<SheepNotebook>(FindObjectsSortMode.None);
        foreach(SheepNotebook notebook in notebooks) {
            if(notebook.isOwner) {
                _notebookController = notebook;
            }
        }
        // SwitchToPage(0);

        foreach(GameObject pageTab in _pageTabs) {
            _tabMoveList.Add(pageTab.GetComponent<TabMove>());
        }

        _tabMoveList[_pageIndex].CurrentTabPageSelected = true;
    }

    // public void NextPage() {
    //     if(_pageIndex < _pageTabs.Count) {
    //         _pageIndex++;
    //     }
    //     _pageFlipController
    // }

    public void SwitchToPage(int newPageIndex) {
        if(!_pageFlipAnimator.GetCurrentAnimatorStateInfo(0).IsName("Stationary")) {
            return;
        }
        if(newPageIndex == _pageIndex) {
            return;
        } else if(newPageIndex > _pageIndex) {
            _tabMoveList[_pageIndex].CurrentTabPageSelected = false;
            _pageFlipAnimator.Play("FlipPageR2L");
            _pageIndex = newPageIndex;
            _tabMoveList[_pageIndex].CurrentTabPageSelected = true;
        } else {
            _tabMoveList[_pageIndex].CurrentTabPageSelected = false;
            _pageFlipAnimator.Play("FlipPageL2R");
            _pageIndex = newPageIndex;
            _tabMoveList[_pageIndex].CurrentTabPageSelected = true;
        }

        for(int i = 0; i < _topLevelPages.Count; i++) {
            _topLevelPages[i].SetActive(false);
        }
        _topLevelPages[_pageIndex].SetActive(true);
    }

    private IEnumerator SetPage() {
        yield break;
    }
}
