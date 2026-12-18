using System;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

public class TabMove : MonoBehaviour {
    [SerializeField] private Animator _tabAnimator;

    // private GameObject _tabButton;
    //
    // public enum TabState {
    //     Up,
    //     Down,
    // }

    public bool CurrentTabUp;

    public void SetState(bool up) {
        CurrentTabUp = up;
    }
    
    private void Update() {
        _tabAnimator.SetBool(0, CurrentTabUp);
    }

    // public void MoveTab(TabState tabDir) {
    //     Vector3 buttonPos = _tabButton.transform.position;
    //     switch(tabDir) {
    //         case TabState.Up:
    //             _tabAnimator.Play("TabRise");
    //             break;
    //         case TabState.Down:
    //             _tabAnimator.Play("TabLower");
    //             break;
    //     }
    //     _tabButton.transform.position = buttonPos;
    // }
    //
    // // Start is called once before the first execution of Update after the MonoBehaviour is created
    // void Start() {
    //     _tabButton = transform.parent.GetComponentInChildren<Button>().gameObject;
    //     if(!_tabButton) {
    //         Debug.LogWarning("Couldn't bind button to notebook tab");
    //     }
    // }
    //
    // // Update is called once per frame
    // void Update()
    // {
    //     
    // }
}
