using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// 슬로셔 무기. 입력을 받아 잉크 덩어리를 퍼붓고, 피해와 칠하기를 서버에 요청한다.
// 맞았는지는 쏜 사람의 화면에서 판정한다. (Shooter와 같은 방식)
public class Slosher : NetworkBehaviour
{
    [SerializeField] private InputActionReference _inputKey;
    [SerializeField] private SlosherBullet _bullet;
    [SerializeField] private Transform _muzzle;
    [SerializeField] private float _likAmount;
    [SerializeField] private float _shotDelay;
    [SerializeField] private float _weaponDamage;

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
    public void Hit(Collider other, Vector3 position, Vector3 normal)
    {
        // TODO 1: other에 Playerhealth가 있으면 HitPlayerRpc를 부르고 끝낸다.
        if (other.TryGetComponent(out Playerhealth health))
        {
            HitPlayerRpc(health);
            return;
        }
        // TODO 2: 없으면 지형에 맞은 것이므로 RequestPaint를 부른다.
        RequestPaint(position, normal);
    }

    public void RequestPaint(Vector3 position, Vector3 normal)
    {
        // TODO: PaintRpc로 서버에 칠하기를 요청한다.
        PaintRpc(position, normal);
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
        bullet.Setup(this, IsOwner);
    }

    [Rpc(SendTo.Server)]
    private void HitPlayerRpc(NetworkBehaviourReference target)
    {
        if (!target.TryGet(out Playerhealth targetObject)) return;
        if (targetObject.OwnerClientId == OwnerClientId) return;

        targetObject.TakeDamage(_weaponDamage);
        // TODO: [합칠 때] 팀 정보가 생기면 아군도 제외한다.
    }

    [Rpc(SendTo.Server)]
    private void PaintRpc(Vector3 position, Vector3 normal)
    {
#if UNITY_EDITOR
        Debug.Log($"서버 칠 요청: {position} / {normal}");
#endif
        // TODO: [합칠 때] 맵의 Paint가 완성되면 MapManager.Instance.Paint를 부른다. 칠할 반지름과 팀이 필요하다.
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
