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
    [SerializeField] private float _paintRadius = 0.5f;

    private Team _team = Team.Blue; //임시팀 지우기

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
        // TODO [서버 판정 1]: 방장의 총알만 판정하게 한다.
        if (!IsServer) return;
        bullet.Init(this, IsServer);
    }
    public void Hit(Collider other, Vector3 point, Vector3 direction, Vector3 normal)
    {
        if (other.TryGetComponent(out Playerhealth health))
        {
            HitPlayer(health);
            return;
        }
        MapManager.Instance.PaintShot(point, direction, normal, _paintRadius, _team);
    }

    private void HitPlayer(NetworkBehaviourReference target)
    {
        if (!target.TryGet(out Playerhealth targetObject)) return;
        if (targetObject.OwnerClientId == OwnerClientId) return; // 자기 자신 제외(임시) 무기가 어디에 장착 되는지에 따라 변경

        targetObject.TakeDamage(_weaponDamage);
    }


    private void CacheComponents()
    {
        _checkLik = GetComponentInParent<LikTank>();
    }
}
