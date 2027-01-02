using Unity.Netcode;
using UnityEngine;

public class PlayerController : NetworkBehaviour
{
    [SerializeField] private PlayerSensor _playerSensor;
    [SerializeField] private PlayerState _playerState;
    [SerializeField] private PlayerMovement _playerMovement;

    [SerializeField] private Team _team;
    [SerializeField] private Team _enemyTeam;

    [SerializeField] private int _diveMoveSpeed = 8;    // 잠수 중 이동 속도
    
    public PlayerSensor PlayerSensor => _playerSensor;
    public PlayerState PlayerState => _playerState;
    public PlayerMovement PlayerMovement => _playerMovement;
    public Team Team => _team;
    public Team EnemyTeam => _enemyTeam;

    private void Awake() => CacheComponents();

    private void Start() => TeamCheck();

    private void FixedUpdate()
    {
        if(!IsOwner) return;
        
        _playerSensor.Sense();          // 플레이어 앞, 아래로 레이 체크 (벽, 바닥)
        CheckGroundColor(_playerSensor.GroundHit);
        UpdateMoveState();              // 위에서 레이로 체크한 값으로 플레이어 움직임 상태 변환
        // ApplyDiveSpeed()를 부른다. 이번에 바뀐 움직임 상태로 정한 속도를 Move()가 바로 쓸 수 있는 자리에 둔다.
        ApplyDiveSpeed();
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
            // 잠수 중이 아니면 빈 바닥과 같은 값을 넣고 끝낸다. 사람 형태는 아군 땅에서도 빨라지지 않는다.
            if (_playerState.MoveState != MoveState.Diving)
            {
                _playerMovement.MoveSpeed = 5;
                _playerMovement.JumpForce = 5;
                return;
            }
            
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
    
    // 잠수 중일 때만 이동 속도를 올린다.
    // 잠수가 끝나면 CheckGroundColor()가 바닥에 맞는 속도로 되돌리므로, 여기서는 되돌리지 않는다.
    private void ApplyDiveSpeed()
    {
        // _playerState의 움직임 상태가 Diving이 아니면 끝낸다.
        if (_playerState.MoveState != MoveState.Diving) return;
        // _playerMovement의 MoveSpeed에 _diveMoveSpeed를 넣는다.
        _playerMovement.MoveSpeed = _diveMoveSpeed;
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

    // 해파리 형태로 우리 팀 색 벽 앞에 있을 때만 오를 수 있다. 오르기 시작할 때는 W를 눌러야 한다.
    // 매번 다시 확인하므로, 오르는 중에 조건이 하나라도 어긋나면 벽에서 떨어진다.
    private bool CanClimb()
    {
        // _playerState의 형태가 해파리가 아니면 false를 돌려준다.
        if(_playerState.PlayerForm != PlayerForm.JellyFish) return false;
        // _playerSensor가 벽을 찾지 못했거나 _team이 None이면 false를 돌려준다.
        if(!_playerSensor.IsWall || _team == Team.None) return false;
        // 땅에 닿아 있거나 아직 Climbing 상태가 아닐 때, W 입력(_playerMovement.MoveInput.y)이 0 이하이면 false를 돌려준다. 벽 옆에 서 있기만 할 때는 잠수해야 한다.
        if (_playerSensor.IsGrounded || _playerState.MoveState != MoveState.Climbing)
        {
            if(_playerMovement.MoveInput.y <= 0) return false;
        }
        // _playerSensor의 WallHit이 _team의 색인지를 MapManager의 IsPaintedBy()로 확인해 돌려준다.
        return MapManager.Instance.IsPaintedBy(_team, _playerSensor.WallHit);
    }

    // 오르던 벽에서 떨어질 때 한 번 불린다. 왜 떨어졌는지에 따라 다르게 처리한다.
    private void LeaveWall()
    {
        // 땅에 닿아 있으면 끝낸다. 벽을 타고 바닥까지 내려온 것이다.
        if(_playerSensor.IsGrounded) return;
        // 벽이 아직 앞에 있으면 칠이 끊긴 것이므로, 사람 형태로 바꾸고 끝낸다.
        if (_playerSensor.IsWall)
        {
            _playerState.SetPlayerForm(PlayerForm.Human);
            return;
        }
        // 벽이 없고 W를 누르고 있으면 꼭대기에 닿은 것이므로, _playerMovement의 JumpFromWallTop()을 부른다.
        if (_playerMovement.MoveInput.y > 0)
        {
            _playerMovement.JumpFromWallTop();   
        }
    }

    private void UpdateMoveState()
    {
        // CanClimb()이 true이면 움직임 상태를 Climbing으로 바꾸고 끝낸다. 우리 팀 색 바닥에 서서도 오를 수 있도록 아래의 잠수 검사보다 먼저 한다.
        if (CanClimb())
        {
            _playerState.SetMoveState(MoveState.Climbing);
            return;
        }
        // 여기까지 왔는데 움직임 상태가 아직 Climbing이면 방금 떨어진 것이므로 LeaveWall()을 부른다.

        if (_playerState.MoveState == MoveState.Climbing)
        {
            LeaveWall();   
        }
        
        // CanDive()가 true이면 움직임 상태를 Diving으로 바꾸고 끝낸다.
        if (CanDive())
        {
            _playerState.SetMoveState(MoveState.Diving);
            return;
        }
        

        if (_playerSensor.IsGrounded)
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
