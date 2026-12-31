using UnityEngine;

// 잠수한 채 움직이면 지나간 자리에 잔물결을 남긴다. 멈춰 있으면 남기지 않는다. 플레이어마다 하나씩 붙인다.
// RPC를 쓰지 않으므로, 각자 화면에서 모든 플레이어의 SetDiving을 불러야 다른 사람의 물결도 보인다.
public class RippleEmitter : MonoBehaviour
{
    [Tooltip("이 거리(m)를 움직일 때마다 점을 하나 남긴다. 줄이면 촘촘해지지만 점이 모자라 고리가 일찍 끊길 수 있다")]
    [SerializeField, Range(0.1f, 3f)] private float _spacing = 0.8f;
    [Tooltip("발밑의 바닥을 찾을 레이어. 플레이어 자신의 레이어는 빼야 한다")]
    [SerializeField] private LayerMask _groundLayer;
    [Tooltip("발밑의 바닥을 찾는 레이의 길이(m)")]
    [SerializeField, Range(0.1f, 3f)] private float _rayLength = 0.5f;
    [Tooltip("잠수 중인지. 플레이어 없이 시험할 때 직접 켠다")]
    [SerializeField] private bool _isDiving;

    // 레이가 바닥 안에서 시작하지 않도록 조금 위에서 쏜다.
    private const float RAY_HEIGHT = 0.1f;

    // 마지막으로 점을 남긴 위치
    private Vector3 _lastPoint;

    private void Update() => LeaveRipple();

    // 잠수를 시작하거나 끝낼 때 부른다.
    public void SetDiving(bool isDiving)
    {
        // 마지막 위치를 맞추지 않으면, 잠수하자마자 예전 위치와의 거리 때문에 점이 하나 생긴다.
        _isDiving = isDiving;

        _lastPoint = transform.position;
    }

    private void LeaveRipple()
    {
        if (!_isDiving || MapManager.Instance == null) return;

        // _spacing보다 많이 움직였을 때만 점을 남긴다.
        float moveDistance = Vector3.Distance(_lastPoint, transform.position);

        if (moveDistance <= _spacing) return;
        _lastPoint = transform.position;

        if(Physics.Raycast(transform.position + Vector3.up * RAY_HEIGHT, Vector3.down, out RaycastHit hit, _rayLength, _groundLayer))
        {
            MapManager.Instance.AddRipple(hit.point, hit.normal);
        }

    }
}
