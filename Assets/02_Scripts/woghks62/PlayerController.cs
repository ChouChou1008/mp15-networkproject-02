using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private PlayerSensor _playerSensor;
    [SerializeField] private PlayerState _playerState;
    [SerializeField] private PlayerMovement _playerMovement;
    
    public PlayerSensor PlayerSensor => _playerSensor;
    public PlayerState PlayerState => _playerState;

    private void Awake() => CacheComponents();

    private void FixedUpdate()
    {
        _playerSensor.Sense();          // 플레이어 앞, 아래로 레이 체크 (벽, 바닥)
        UpdateMoveState();              // 위에서 레이로 체크한 값으로 플레이어 움직임 상태 변환
        _playerMovement.Move();         
    }
    
    
    private void UpdateMoveState()
    {
        if (_playerSensor.IsWall)
        {
            _playerState.SetMoveState(MoveState.Climbing);
        }
        else if (_playerSensor.IsGrounded)
        {
            _playerState.SetMoveState(MoveState.Ground);
        }
        else
        {
            _playerState.SetMoveState(MoveState.Airborne);
        }
    }
    
    private void CacheComponents()
    {
        _playerSensor = GetComponent<PlayerSensor>();
        _playerState = GetComponent<PlayerState>();
        _playerMovement = GetComponent<PlayerMovement>();
    }
}
