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

    private PlayerController _playerController;
    private Rigidbody _rigidbody;
    private PlayerCamera _playerCamera;
    
    private Vector3 _direction;
    private Vector3 _velocity;
    
    public int MoveSpeed { get => _moveSpeed; set => _moveSpeed = value; }
    public int JumpForce { get => _jumpForce; set => _jumpForce = value; }
    
    private void Awake() => CahceCompoenets();
    private void OnEnable() => BindInputEvents();

    public void Move()
    {
        // TODO 1. PlayerCamera 참조를 필드로 두고 CahceCompoenets()에서 가져온다.
        // TODO 2. PlayerCamera의 Yaw로 Y축 기준 회전값(Quaternion)을 만든다.
        Quaternion target = Quaternion.Euler( 0,_playerCamera.Yaw, 0);
        // TODO 3. 아래 _direction에 2번의 회전을 적용해, W가 카메라 앞쪽을 향하게 한다.
        // TODO 4. Rigidbody를 2번의 회전값으로 돌려, 몸이 항상 카메라 방향을 보게 한다.
        _direction = new Vector3(_moveInput.x, 0, _moveInput.y);
        _direction = target * _direction;
        _velocity = _direction * _moveSpeed;
        _velocity.y = _rigidbody.linearVelocity.y;
        _rigidbody.linearVelocity = _velocity;
        _rigidbody.MoveRotation(target);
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
        // 나중에 변신 후 벽에 붙었을때 사용
        if (_playerController.PlayerSensor.IsWall)
        {
            _rigidbody.AddForce(transform.up + _playerController.PlayerSensor.WallHit.normal * 20, ForceMode.Impulse);
            _rigidbody.AddForce(transform.up * _jumpForce, ForceMode.Impulse);
            return;
        }
        
        
        if (!_playerController.PlayerSensor.IsGrounded) return;
        
        _rigidbody.AddForce(transform.up * _jumpForce, ForceMode.Impulse);
    }
    
    private void CahceCompoenets()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _playerController = GetComponent<PlayerController>();
        _playerCamera = GetComponent<PlayerCamera>();
    }
}
