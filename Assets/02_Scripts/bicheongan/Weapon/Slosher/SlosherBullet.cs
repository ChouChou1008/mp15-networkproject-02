using UnityEngine;
using System.Collections;
using Unity.VisualScripting;

// 슬로셔가 퍼붓는 잉크 덩어리. 포물선으로 날아가며 아래 바닥을 칠하고, 부딪히면 사라진다.
// 모든 플레이어의 화면에 있지만, 피해와 칠하기는 쏜 사람의 덩어리만 요청한다.
public class SlosherBullet : MonoBehaviour
{
    [SerializeField] private LayerMask _groundLayer; // 경로를 칠할 때 찾을 바닥
    [SerializeField] private float _forwardSpeed;
    [SerializeField] private float _upSpeed;
    [SerializeField] private float _lifetime; // 맵 밖으로 떨어진 덩어리를 지울 시간
    [SerializeField] private float _paintInterval; // 경로를 칠하는 간격(m)
    [SerializeField] private float _groundCheckDistance; // 아래 바닥을 찾는 거리(m)

    private Slosher _slosher; // 쏜 무기
    private Rigidbody _rigidbody;
    private Vector3 _lastPaintPosition; // 마지막으로 경로를 칠한 위치
    private Vector3 _direction;

    private bool _canJudge; // 내가 쏜 것인지

    private void Awake() => CacheComponent();
    private void Start() => Init();
    private void Update() => PaintPath();

    private void FixedUpdate()
    {
        _direction = _rigidbody.linearVelocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (_canJudge)
        {
            ContactPoint contactPoint = collision.GetContact(0);
#if UNITY_EDITOR
            Debug.Log($"충돌: {collision.gameObject.name}, 내 탄: {_canJudge}");
#endif
            _slosher.Hit(collision.collider, contactPoint.point, _direction, contactPoint.normal);
        }

        Destroy(gameObject);
    }

    public void Setup(Slosher slosher, bool canJudge)
    {
        _slosher = slosher;
        _canJudge = canJudge;
    }

    private void PaintPath()
    {
        if (!_canJudge) return;
        // TODO 2: 마지막으로 칠한 위치에서 _paintInterval만큼 움직이지 않았으면 끝낸다.
        Vector3 currentPosition = transform.position;
        if (Vector3.Distance(currentPosition, _lastPaintPosition) < _paintInterval) return;
        // TODO 3: 마지막으로 칠한 위치를 지금 위치로 바꾼다.
        _lastPaintPosition = currentPosition;
        // TODO 4: 아래로 레이를 쏴 _groundCheckDistance 안에 바닥이 있으면 _slosher.RequestPaint를 부른다.
        if(Physics.Raycast(currentPosition,Vector3.down, out RaycastHit hit, _groundCheckDistance, _groundLayer))
        {
            _slosher.RequestPaint(hit.point, Vector3.down, hit.normal);
        }
    }

    private void CacheComponent()
    {
        _rigidbody= GetComponent<Rigidbody>();
    }

    private void Init()
    {
        // TODO 1: 마지막으로 칠한 위치를 지금 위치로 정한다.
        Vector3 p0 = transform.position;
        _lastPaintPosition = p0;
        // TODO 2: 앞쪽 속도와 위쪽 속도를 더해 _rigidbody의 처음 속도로 넣는다. 그 뒤는 중력이 포물선을 만든다.
        Vector3 p1 = (transform.forward* _forwardSpeed) + (transform.up* _upSpeed);
        _rigidbody.linearVelocity = p1;
        StartLifetime();
    }
    private void StartLifetime()
    {
        StartCoroutine(DespawnAfterLifetime());
    }
    private IEnumerator DespawnAfterLifetime()
    {
        yield return new WaitForSeconds(_lifetime);
        Destroy(gameObject);
    }
}
