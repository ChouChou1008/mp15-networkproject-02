using System.Collections.Generic;
using UnityEngine;

// 롤러를 휘두를 때 날아가는 잉크 덩어리. 포물선으로 날아가다 부딪히면 사라진다.
// 모든 화면에 있지만 방장 화면의 덩어리만 피해와 칠하기를 판정한다.
public class RollerBullet : MonoBehaviour
{
    [SerializeField] private float _forwardSpeed;
    [SerializeField] private float _upSpeed;
    [SerializeField] private float _lifetime; // 맵 밖으로 떨어진 덩어리를 지울 시간(초)

    private HashSet<Playerhealth> _hitTargets; // 같은 휘두르기의 덩어리들이 함께 쓰는, 이미 맞은 대상
    private Roller _roller; // 휘두른 무기
    private Rigidbody _rigidbody;
    private bool _canJudge; // 방장 화면의 덩어리인지

    private void Awake() => CacheComponent();
    private void Start() => Init();

    private void OnCollisionEnter(Collision collision)
    {
        // TODO 1: _canJudge가 true이면
        if(_canJudge == true)
        {
            //   1-1: 부딪힌 지점의 위치와 방향을 얻는다.
            ContactPoint contactPoint = collision.GetContact(0);
            //   1-3: _roller.Hit을 부른다.
            _roller.Hit(collision.collider, contactPoint.point, contactPoint.normal, _hitTargets);
        }
        // TODO 2: 판정 여부와 관계없이 덩어리를 없앤다.
        Destroy(gameObject);
    }

    // 만든 직후 Roller가 부른다. Start보다 먼저 실행된다.
    public void Setup(Roller roller, bool canJudge, HashSet<Playerhealth> hitTargets)
    {
        // TODO: 받은 값을 필드에 저장한다.
        _roller = roller;
        _canJudge = canJudge;
        _hitTargets = hitTargets;
    }

    private void CacheComponent()
    {
        // TODO: Rigidbody를 찾아 _rigidbody에 넣는다.
        _rigidbody = GetComponent<Rigidbody>();
    }

    private void Init()
    {
        // TODO 2: 앞쪽 속도와 위쪽 속도를 더해 _rigidbody의 처음 속도로 넣는다.
        Vector3 p0 = (transform.forward * _forwardSpeed) + (transform.up * _upSpeed);
        _rigidbody.linearVelocity = p0;
        // TODO 3: _lifetime 뒤에 덩어리를 없앤다. Destroy의 두 번째 값을 쓰면 코루틴이 필요 없다.
        Destroy(gameObject, _lifetime);

    }
}
