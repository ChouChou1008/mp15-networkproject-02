using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private InputActionReference _jumpAction;

    [SerializeField] private Vector2 _moveInput;
    [SerializeField] private int _moveSpeed;
    [SerializeField] private int _jumpForce;
    [SerializeField] private float _climbSpeed = 5f;            // 벽을 오르는 속도
    [SerializeField] private float _wallTopJumpForce = 6f;      // 벽 꼭대기에서 튀어오르는 속도

    private PlayerController _playerController;
    private Rigidbody _rigidbody;
    private PlayerCamera _playerCamera;
    
    private Vector3 _direction;
    private Vector3 _velocity;
    
    public int MoveSpeed { get => _moveSpeed; set => _moveSpeed = value; }
    public int JumpForce { get => _jumpForce; set => _jumpForce = value; }
    public Vector2 MoveInput => _moveInput;
    
    private void Awake() => CahceCompoenets();
    private void OnEnable() => BindInputEvents();

    public void Move()
    {
        if(!IsOwner) return;
        
        // 움직임 상태가 Climbing이면 _rigidbody의 useGravity를 끄고, 아니면 켠다. 켜 두면 벽에 가만히 있어도 미끄러진다.
        // Climbing이면 Climb()을 부르고 끝낸다.
        if (_playerController.PlayerState.MoveState == MoveState.Climbing)
        {
            _rigidbody.useGravity = false;
            Climb();
            return;
        }
        else
        {
            _rigidbody.useGravity = true;
        }
        
        // PlayerCamera의 Yaw로 Y축 기준 회전값(Quaternion)을 만든다.
        Quaternion target = Quaternion.Euler( 0,_playerCamera.Yaw, 0);
        // 아래 _direction에 이 회전을 적용해, W가 카메라 앞쪽을 향하게 한다.
        // Rigidbody를 이 회전값으로 돌려, 몸이 항상 카메라 방향을 보게 한다.
        _direction = new Vector3(_moveInput.x, 0, _moveInput.y);
        _direction = target * _direction;
        _velocity = _direction * _moveSpeed;
        _velocity.y = _rigidbody.linearVelocity.y;
        _rigidbody.linearVelocity = _velocity;
        _rigidbody.MoveRotation(target);
    }
    
    // 벽 꼭대기에 닿았을 때 PlayerController가 부른다.
    public void JumpFromWallTop()
    {
        if(!IsOwner) return;
        // _rigidbody의 linearVelocity에서 x와 z는 그대로 두고 y만 _wallTopJumpForce로 바꾼다. AddForce를 쓰면 오르던 속도에 더해져 너무 높이 뛴다.
        _rigidbody.linearVelocity = new Vector3(_rigidbody.linearVelocity.x, _wallTopJumpForce, _rigidbody.linearVelocity.z);
    }

    // 벽을 따라 움직인다. W/S는 위아래, A/D는 좌우이다. 입력이 없으면 멈춰서 붙어 있는다.
    private void Climb()
    {
        // PlayerSensor의 WallHit에서 벽의 normal을 가져온다.
        Vector3 normal = _playerController.PlayerSensor.WallHit.normal;
        
        // 벽을 따라 위로 가는 방향을 구한다. Vector3.ProjectOnPlane()으로 Vector3.up에서 벽을 뚫는 부분을 빼고 정규화한다.
        Vector3 direction = Vector3.ProjectOnPlane(Vector3.up, normal).normalized;
        
        // 벽을 바라볼 때의 오른쪽 방향을 구한다. Vector3.Cross()에 normal, Vector3.up 순서로 넣고 정규화한다. 순서를 바꾸면 왼쪽이 된다.
        Vector3 rightDirection = Vector3.Cross(normal, Vector3.up).normalized;
        
        // 위쪽 방향에 _moveInput.y를, 오른쪽 방향에 _moveInput.x를 곱해 더한다.
        direction *= _moveInput.y;
        rightDirection *= _moveInput.x;
        _direction = direction + rightDirection;
        
        // 더한 방향에 _climbSpeed를 곱해 _rigidbody의 linearVelocity에 넣는다.
        _velocity =  _direction * _climbSpeed;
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
        if(!IsOwner) return;
        // 움직임 상태가 Climbing이면 끝낸다. 오르는 중에는 점프하지 않는다.
        if(_playerController.PlayerState.MoveState == MoveState.Climbing) return;
        
        // 나중에 변신 후 벽에 붙었을때 사용
        /*
         if (_playerController.PlayerSensor.IsWall)
        {
            _rigidbody.AddForce(transform.up + _playerController.PlayerSensor.WallHit.normal * 20, ForceMode.Impulse);
            _rigidbody.AddForce(transform.up * _jumpForce, ForceMode.Impulse);
            return;
        }
        */
        
        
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
