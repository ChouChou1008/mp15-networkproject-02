using Unity.Netcode;
using UnityEngine;

public class PlayerSensor : NetworkBehaviour
{
    [SerializeField] private LayerMask _wallLayer;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private float _wallCheckDistance;
    [SerializeField] private float _groundCheckDistance;
    
    [SerializeField] private bool _isWall;
    [SerializeField] private bool _isGrounded;
    
    private PlayerState _playerState;
    private RaycastHit _wallhit;
    private RaycastHit _groundhit;
    
    public RaycastHit WallHit => _wallhit;
    public RaycastHit GroundHit => _groundhit;
    public bool IsWall => _isWall;
    public bool IsGrounded => _isGrounded;
    
    private void Awake() => CacheComponents();

    public void Sense()
    {
        CheckWall();
        CheckGround();
    }
    
    private void CheckWall()
    {
        // 레이의 방향은 GetWallCheckDirection()이 정한다.
        _isWall = Physics.Raycast(
            transform.position + new Vector3(0,0.1f,0),
            GetWallCheckDirection(),
            out _wallhit,
            _wallCheckDistance,
            _wallLayer);
        // 레이가 맞았더라도 맞은 면이 바닥이면 _isWall을 false로 바꾼다. FieldGrid.IsFloor()에 _wallhit의 normal을 넘기면 바닥인지 알 수 있다.
        if (FieldGrid.IsFloor(_wallhit.normal))
        {
            _isWall = false;
        }
    }

    // 벽을 찾을 레이의 방향이다.
    // 오르는 중에는 카메라를 돌려도 붙어 있도록 몸의 앞쪽이 아니라 붙어 있는 벽 쪽을 본다.
    private Vector3 GetWallCheckDirection()
    {
        // _playerState의 움직임 상태가 Climbing이면 _wallhit의 normal을 뒤집어 돌려준다. normal은 벽에서 바깥으로 나오는 방향이다.
        if (_playerState.MoveState == MoveState.Climbing)
        {
            return -_wallhit.normal;
        }
        // 아니면 몸의 앞쪽 방향을 돌려준다.
        return transform.forward;
    }

    private void CheckGround()
    {
        _isGrounded = Physics.Raycast(
            transform.position + new Vector3(0,0.1f,0),
            Vector3.down,
            out _groundhit,
            _groundCheckDistance,
            _groundLayer);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position + new Vector3(0,0.1f,0), transform.forward * _wallCheckDistance);
        Gizmos.DrawRay(transform.position, Vector3.down * _groundCheckDistance);
    }

    private void CacheComponents()
    {
        // 같은 오브젝트의 PlayerState를 _playerState에 넣는다.
        _playerState = GetComponent<PlayerState>();
    }
}
