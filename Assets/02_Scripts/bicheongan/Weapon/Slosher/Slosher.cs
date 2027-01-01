using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// 슬로셔 무기. 입력을 받아 잉크 덩어리를 퍼붓고, 피해와 칠하기를 서버에 요청한다.
// TODO [서버 판정 6]: 다 바꾼 뒤 아래 설명과 Hit 위의 설명을 바뀐 구조에 맞게 고친다.
public class Slosher : NetworkBehaviour
{
    [SerializeField] private InputActionReference _inputKey;
    [SerializeField] private SlosherBullet _bullet;
    [SerializeField] private Transform _muzzle;
    [SerializeField] private float _likAmount;
    [SerializeField] private float _shotDelay;
    [SerializeField] private float _weaponDamage;

    [SerializeField] private float _paintRadius = 0.5f;

    private Team _team = Team.Blue; //임시팀 지우기

    private LikTank _likTank;
    private float _nextShot;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;
        ActivateInputAction();
        CacheComponent();
    }

    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;
        DeactivateInputAction();
    }

    private void Update() => HandleFireInput();

    // SlosherBullet이 무언가에 부딪혔을 때 부른다. 쏜 사람의 덩어리만 부른다.
    public void Hit(Collider other, Vector3 point, Vector3 direction, Vector3 normal)
    {
        // TODO 1: other에 Playerhealth가 있으면 HitPlayerRpc를 부르고 끝낸다.
        if (other.TryGetComponent(out Playerhealth health))
        {
            // TODO [서버 판정 3]: 여기는 이제 서버에서 실행된다. RPC로 요청하지 말고 바로 피해를 준다. 자기 자신은 맞지 않아야 한다.
            HitPlayer(health);
            return;
        }
        // TODO 2: 없으면 지형에 맞은 것이므로 RequestPaint를 부른다.
        RequestPaint(point, direction, normal);
    }

    public void RequestPaint(Vector3 point, Vector3 direction, Vector3 normal)
    {
        MapManager.Instance.PaintShot(point, direction, normal, _paintRadius, _team);
    }

    private void HandleFireInput()
    {
        if (!IsOwner) return;
        if (!_inputKey.action.IsPressed()) return;
        Fire();
    }

    private void Fire()
    {
        if (Time.time < _nextShot) return;
        _nextShot = Time.time + _shotDelay;
        if (!_likTank.UseLik(_likAmount)) return;
        ShowBulletRpc();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void ShowBulletRpc()
    {
        SlosherBullet bullet = Instantiate(_bullet, _muzzle.position, _muzzle.rotation);
        // TODO [서버 판정 2]: 방장 화면의 덩어리만 판정하도록 두 번째 값을 바꾼다.
        bullet.Setup(this, IsServer);
    }

    private void HitPlayer(NetworkBehaviourReference target)
    {
        if (!IsServer) return;
        if (!target.TryGet(out Playerhealth targetObject)) return;
        if (targetObject.OwnerClientId == OwnerClientId) return;

        targetObject.TakeDamage(_weaponDamage);
        // TODO: [합칠 때] 팀 정보가 생기면 아군도 제외한다.
    }

    private void ActivateInputAction()
    {
        _inputKey.action.Enable();
    }

    private void DeactivateInputAction()
    {
        _inputKey.action.Disable();
    }

    private void CacheComponent()
    {
        _likTank = GetComponentInParent<LikTank>();
    }
}
