using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NotebookManager : MonoBehaviour {
    [SerializeField] private List<GameObject> _topLevelPages;
    [SerializeField] private List<GameObject> _pageTabs;
    [SerializeField] private Animator _pageFlipAnimator;
    [SerializeField] private string _mainMenuSceneName;

    private bool _isOnMainMenu;
    private int _pageIndex = 0;
    public List<TabMove> _tabMoveList = new();
    private SheepNotebook _notebookController;
    public Vector3 _pageFlipPos;
    public Quaternion _pageFlipRot;
    public bool AllowedToFlip = true;

    public void ToggleNotebook() {
        if(_isOnMainMenu) {
            gameObject.SetActive(!gameObject.activeSelf);
        } else {
            _notebookController.ToggleNotebook();
        }
    }

    public void Initialize() {
        if(SceneManager.GetActiveScene().name == _mainMenuSceneName) {
            _isOnMainMenu = true;
        } else {
            _isOnMainMenu = false;
            SheepNotebook[] notebooks = FindObjectsByType<SheepNotebook>(FindObjectsSortMode.None);
            foreach(SheepNotebook notebook in notebooks) {
                if(notebook.isOwner) {
                    _notebookController = notebook;
                }
            }
        }

        foreach(GameObject pageTab in _pageTabs) {
            _tabMoveList.Add(pageTab.GetComponent<TabMove>());
        }

        _tabMoveList[_pageIndex].CurrentTabPageSelected = true;
        _pageFlipPos = _pageFlipAnimator.transform.position;
        _pageFlipRot = _pageFlipAnimator.transform.rotation;
    }

    private void OnEnable() {
        _pageFlipAnimator.transform.position = _pageFlipPos;
        _pageFlipAnimator.transform.rotation = _pageFlipRot;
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

        if(_tabMoveList.Count < _pageIndex) {
            Debug.LogWarning("Logbook does not have tab of index: " + _pageIndex);
            return;
        }
        if(_tabMoveList.Count < newPageIndex) {
            Debug.LogWarning("Logbook does not have tab of index: " + newPageIndex);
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
