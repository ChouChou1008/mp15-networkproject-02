using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _jumpAction;

    [SerializeField] private Vector2 _moveInput;
    [SerializeField] private int _moveSpeed;
    [SerializeField] private int _jumpForce;

    private Rigidbody _rigidbody;
    private Vector3 _direction;
    private Vector3 _velocity;
    
    private void Awake() => CahceCompoenets();
    private void OnEnable() => BindInputEvents();

    private void FixedUpdate()
    {
        _direction = new Vector3(_moveInput.x, 0, _moveInput.y);
        _velocity = _direction * _moveSpeed;
        _velocity.y = _rigidbody.linearVelocity.y;
        _rigidbody.linearVelocity = _velocity;
    }
    
    private void OnDisable() => UnbindInputEvents();

    private void BindInputEvents()
    {
        _moveAction.action.Enable();
        _jumpAction.action.Enable();
        _moveAction.action.performed += OnMove;
        _moveAction.action.canceled += OnMove;
        _jumpAction.action.performed += OnJump;
    }

    private void UnbindInputEvents()
    {
        _moveAction.action.Disable();
        _jumpAction.action.Disable();
        _moveAction.action.performed -= OnMove;
        _moveAction.action.canceled -= OnMove;
        _jumpAction.action.performed -= OnJump;
    }

    private void OnMove(InputAction.CallbackContext ctx)
    {
        _moveInput = ctx.ReadValue<Vector2>();
    }

    private void OnJump(InputAction.CallbackContext ctx)
    {
        _rigidbody.AddForce(transform.up * _jumpForce, ForceMode.Impulse);
    }
    
    private void CahceCompoenets()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }
}
