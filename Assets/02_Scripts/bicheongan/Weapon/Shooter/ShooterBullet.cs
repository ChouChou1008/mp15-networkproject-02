using UnityEngine;
using System.Collections;

public class ShooterBullet : MonoBehaviour
{
    [SerializeField] private float _speed;
    [SerializeField] private float _lifetime;
    [SerializeField] private float _GravityTime = 2;
    [SerializeField] private LayerMask _hitLayer;
    [SerializeField] private Rigidbody _rigidbody;

    private Shooter _shooter; //쏜 무기
    private bool _canJudge;

    private Vector3 _direction;

    private void Awake()
    {
        CacheComponents();
    }
    private void Start()
    {
        StartLifetime();
        MoveForward();
    }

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
            _shooter.Hit(collision.collider, contactPoint.point, _direction, contactPoint.normal);
        }
        Destroy(gameObject);
    }

    public void Init(Shooter shooter, bool canJudge)
    {
        _shooter = shooter;
        _canJudge = canJudge;
    }


    private void MoveForward()
    {
        _rigidbody.linearVelocity = transform.forward * _speed;
    }

    private void StartLifetime()
    {
        StartCoroutine(DespawnAfterLifetime());
        StartCoroutine(ActiveGravity());
    }
    private IEnumerator ActiveGravity()
    {
        yield return new WaitForSeconds(_GravityTime);
        _rigidbody.useGravity = true;
    }
    private IEnumerator DespawnAfterLifetime()
    {
        yield return new WaitForSeconds(_lifetime);
        Destroy(gameObject);
    }

    private void CacheComponents()
    {
        _rigidbody = GetComponent<Rigidbody>();
    }
}
