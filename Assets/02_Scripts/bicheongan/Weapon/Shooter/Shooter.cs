using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class Shooter : NetworkBehaviour
{
    [SerializeField] private InputActionReference _inputKey;
    [SerializeField] private float _likAmount;
    [SerializeField] private LikTank _checkLik;
    [SerializeField] private float _shotDelay;
    [SerializeField] private int _weaponDamage;
    [SerializeField] private ShooterBullet _bullet;
    [SerializeField] private Transform _muzzle;

    private float _nextShot;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;
        ActivateInputActions();
        CacheComponents();
    }
    private void Update()
    {
        if (!IsOwner) return;
        if (!_inputKey.action.IsPressed()) return;
        Fire();
    }
    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;
        DeactivateInputActions();
    }
    private void ActivateInputActions()
    {
        _inputKey.action.Enable();
    }
    private void DeactivateInputActions()
    {
        _inputKey.action.Disable();
    }

    private void Fire()
    {
        if (Time.time < _nextShot) return;
        _nextShot = Time.time + _shotDelay;
        if (!_checkLik.UseLik(_likAmount)) return;
        ShowBulletRpc();
    }

    // 생성된 총알을 클라이언트와 호스트에게 보여준다.
    [Rpc(SendTo.ClientsAndHost)]
    private void ShowBulletRpc()
    {
        Debug.Log(" 생성 시작");
        ShooterBullet bullet = Instantiate(_bullet, _muzzle.position, _muzzle.rotation);
        bullet.Init(this, IsOwner);
    }

    public void Hit(Collider other, Vector3 hitPosition)
    {
        if (other.TryGetComponent(out Playerhealth health))
        {
            HitPlayerRpc(health);
            return;
        }
        PaintRpc(hitPosition);
    }

    //서버에 데미지 전달 요청
    [Rpc(SendTo.Server)]
    private void HitPlayerRpc(NetworkBehaviourReference target)
    {
        if (!target.TryGet(out Playerhealth targetObject)) return;
        if (targetObject.OwnerClientId == OwnerClientId) return; // 자기 자신 제외(임시) 무기가 어디에 장착 되는지에 따라 변경


        targetObject.TakeDamage(_weaponDamage);
    }

    // 서버에 색칠 임시 요청
    [Rpc(SendTo.Server)]
    private void PaintRpc(Vector3 hitPosition)
    {
        Debug.Log($"서버 칠 요청: {hitPosition}");
    }

    private void CacheComponents()
    {
        _checkLik = GetComponentInParent<LikTank>();
    }
}
