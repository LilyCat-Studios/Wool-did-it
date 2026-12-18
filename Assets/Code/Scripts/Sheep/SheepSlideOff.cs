using UnityEngine;

public class SheepSlideOff : MonoBehaviour
{
    [SerializeField] private float _minTopNormalY = 0.7f;
    [SerializeField] private float _slideOffSpeed = 3f;

    private CharacterController _controller;
    private SheepStack _stack;

    private bool _onSheep;
    private Vector3 _slideDirection;

    private void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _stack = GetComponent<SheepStack>();
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.normal.y < _minTopNormalY)
        {
            return;
        }

        SheepStack other = hit.collider.GetComponentInParent<SheepStack>();
        if (other == null || other == _stack)
        {
            return;
        }

        Vector3 slideDirection = transform.position - other.transform.position;
        slideDirection.y = 0;

        if (slideDirection.sqrMagnitude < 0.01f)
        {
            slideDirection = -transform.forward;
            slideDirection.y = 0;
        }

        _slideDirection = slideDirection.normalized;
        _onSheep = true;
    }

    private void LateUpdate()
    {
        if (!_onSheep)
        {
            return;
        }
        _onSheep = false;

        if (!_stack.isOwner || _stack.IsMounted)
        {
            return;
        }

        _controller.Move(_slideDirection * _slideOffSpeed * Time.deltaTime);
    }
}