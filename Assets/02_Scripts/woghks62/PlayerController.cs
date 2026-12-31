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
            // _playerState의 SetGroundType()으로 바닥 상태를 아군 땅으로 바꾼다.
            _playerState.SetGroundType(GroundType.TeamGround);
            Debug.Log("속도 증가");
            // 속도, 점프 힘 변화 값 임시
            _playerMovement.MoveSpeed = 8;
            _playerMovement.JumpForce = 8;
        }
        else if (MapManager.Instance.IsPaintedBy(_enemyTeam, hit))
        {
            // 발판이 상대 팀 색일때
            // 바닥 상태를 적군 땅으로 바꾼다.
            _playerState.SetGroundType(GroundType.EnemyGround);
            Debug.Log("속도 감소");
            _playerMovement.MoveSpeed = 2;
            _playerMovement.JumpForce = 2;
        }
        else
        {
            // 비어 있는 땅일때
            // 바닥 상태를 빈 바닥으로 바꾼다.
            _playerState.SetGroundType(GroundType.EmptyGround);
            Debug.Log("속도 원래 대로");
            _playerMovement.MoveSpeed = 5;
            _playerMovement.JumpForce = 5;
        }
    }
    
    // 해파리 형태로 우리 팀 색 바닥에 서 있을 때만 잠수할 수 있다.
    // 매번 다시 확인하므로, 잠수 중에 조건이 하나라도 어긋나면 잠수에서 나온다.
    private bool CanDive()
    {
        // _playerState의 형태가 해파리가 아니면 false를 돌려준다.
        if(_playerState.PlayerForm != PlayerForm.JellyFish) return false;
        
        // _playerSensor가 땅에 닿아 있지 않으면 false를 돌려준다. 공중에서는 바닥 상태가 마지막으로 밟은 값으로 남아 있다.
        if(!_playerSensor.IsGrounded) return false;
        
        // _playerState의 바닥 상태가 아군 땅이 아니면 false를 돌려준다.
        if(_playerState.GroundType != GroundType.TeamGround) return false;
        
        return true;
    }

    private void UpdateMoveState()
    {
        // CanDive()가 true이면 움직임 상태를 Diving으로 바꾸고 끝낸다. 벽 옆에서도 잠수할 수 있도록 아래의 벽 검사보다 먼저 한다.
        if (CanDive())
        {
            _playerState.SetMoveState(MoveState.Diving);
            return;
        }
        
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
