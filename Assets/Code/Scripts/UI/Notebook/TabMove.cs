using System;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

public class TabMove : MonoBehaviour {
    // [SerializeField] private Animator _tabAnimator;

    [SerializeField] private GameObject _tab;
    [SerializeField] private Vector3 _highOffset;
    [SerializeField] private float _moveTime;

    private Vector3 _lowLoc;
    private Vector3 _highLoc;
    private float _offsetDist;
    public bool CurrentTabHover = false;
    public bool CurrentTabPageSelected = false;
    //
    // private int _animHash;

    public void SetHoverState(bool up) {
        CurrentTabHover = up;
    }
    
    private void FixedUpdate() {
        // Debug.Log(_tab.transform.position - _lowLoc);
        if(CurrentTabHover || CurrentTabPageSelected) {
            _tab.transform.position = Vector3.MoveTowards(_tab.transform.position, _highLoc, (1 / _moveTime)*_offsetDist);
        } else {
            _tab.transform.position = Vector3.MoveTowards(_tab.transform.position, _lowLoc, (1 / _moveTime)*_offsetDist);
        } // _tabAnimator.SetBool(_animHash, CurrentTabUp);
    }

    private void Start() {
        _lowLoc = _tab.transform.position;
        _highLoc = _lowLoc + _highOffset;
        _offsetDist = _highOffset.magnitude;
        _moveTime /= Time.fixedDeltaTime;
        // _animHash = _tabAnimator.parameters[0].nameHash; //get the hash for the first parameter (hash based is faster than string based)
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
