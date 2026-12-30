using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [SerializeField] private PlayerSensor _playerSensor;
    [SerializeField] private PlayerState _playerState;
    [SerializeField] private PlayerMovement _playerMovement;

    [SerializeField] private Team _team;
    [SerializeField] private Team _enemyTeam;
    
    public PlayerSensor PlayerSensor => _playerSensor;
    public PlayerState PlayerState => _playerState;
    public PlayerMovement PlayerMovement => _playerMovement;
    public Team Team => _team;
    public Team EnemyTeam => _enemyTeam;

    private void Awake() => CacheComponents();

    private void Start() => TeamCheck();

    private void FixedUpdate()
    {
        _playerSensor.Sense();          // 플레이어 앞, 아래로 레이 체크 (벽, 바닥)
        CheckGroundColor(_playerSensor.GroundHit);
        UpdateMoveState();              // 위에서 레이로 체크한 값으로 플레이어 움직임 상태 변환
        _playerMovement.Move();         
    }

    private void TeamCheck()
    {
        if(_team == Team.None) return;
        
        if (_team == Team.Blue)  _enemyTeam = Team.Red;
        else if (_team == Team.Red) _enemyTeam = Team.Blue;
    }
    
    private void CheckGroundColor(RaycastHit hit)
    {
        if (!_playerSensor.IsGrounded) return;
        if (_team == Team.None) return;
        
        if (MapManager.Instance.IsPaintedBy(_team, hit))
        {
            // 발판이 같은 팀 색일때
            Debug.Log("속도 증가");
            // 속도, 점프 힘 변화 값 임시
            _playerMovement.MoveSpeed = 8;
            _playerMovement.JumpForce = 8;
        }
        else if (MapManager.Instance.IsPaintedBy(_enemyTeam, hit))
        {
            // 발판이 상대 팀 색일때
            Debug.Log("속도 감소");
            _playerMovement.MoveSpeed = 2;
            _playerMovement.JumpForce = 2;
        }
        else
        {
            // 비어 있는 땅일때
            Debug.Log("속도 원래 대로");
            _playerMovement.MoveSpeed = 5;
            _playerMovement.JumpForce = 5;
        }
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
