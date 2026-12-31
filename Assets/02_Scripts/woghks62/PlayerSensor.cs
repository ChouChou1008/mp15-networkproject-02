using UnityEngine;

public class PlayerSensor : MonoBehaviour
{
    [SerializeField] private LayerMask _wallLayer;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private float _wallCheckDistance;
    [SerializeField] private float _groundCheckDistance;
    
    [SerializeField] private bool _isWall;
    [SerializeField] private bool _isGrounded;
    
    private RaycastHit _wallhit;
    private RaycastHit _groundhit;
    
    public RaycastHit WallHit => _wallhit;
    public RaycastHit GroundHit => _groundhit;
    public bool IsWall => _isWall;
    public bool IsGrounded => _isGrounded;
    
    public void Sense()
    {
        CheckWall();
        CheckGround();
    }
    
    private void CheckWall()
    {
        _isWall = Physics.Raycast(
            transform.position + new Vector3(0,0.1f,0),
            transform.forward,
            out _wallhit,
            _wallCheckDistance,
            _wallLayer);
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
}
