using UnityEngine;
using System.Collections;

public class ShooterBullet : MonoBehaviour
{
    [SerializeField] private float _speed;
    [SerializeField] private float _lifetime;
    [SerializeField] private LayerMask _hitLayer;
    [SerializeField] private Rigidbody _rigidbody;

    private Shooter _shooter; //쏜 무기
    private bool _isOwner; // 내 것인지

    private void Awake()
    {
        CacheComponents();
    }
    private void Start()
    {
        StartLifetime();
    }
    private void Update() => MoveForward();


    private void OnTriggerEnter(Collider other)
    {
        if ((_hitLayer.value & (1 << other.gameObject.layer)) != 0)
        {
            if (_isOwner)
            {
                Debug.Log($"충돌: {other.name}, 내 탄: {_isOwner}");
                _shooter.Hit(other, transform.position);
            }
        }
        Destroy(gameObject);
    }

    public void Init(Shooter shooter, bool isOwner)
    {
        _shooter = shooter;
        _isOwner = isOwner;
    }


    private void MoveForward()
    {
        transform.position += transform.forward * _speed * Time.deltaTime;
    }

    private void StartLifetime()
    {
        // 코루틴으로 일정 시간 후 중력 활성화
        StartCoroutine(DespawnAfterLifetime());

    }
    private IEnumerator DespawnAfterLifetime()
    {
        yield return new WaitForSeconds(_lifetime);
        _rigidbody.isKinematic = false;
        _rigidbody.useGravity = true;
    }

    private void CacheComponents()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }
}
