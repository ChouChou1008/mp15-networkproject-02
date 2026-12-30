using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MultiReference
{
    public class PlayerAttack : NetworkBehaviour
    {
        [SerializeField] private float _fireCooldown;
        [SerializeField] private InputActionReference _attackAction;
        [SerializeField] private NetworkObject _projectilePrefab;
        [SerializeField] private Transform _mazzleTransform;
    
        private float _nextFireTime;
        public override void OnNetworkSpawn() => InitOwnerAttack();

        public override void OnNetworkDespawn() => ReleaseOwnerAttack();

        private void InitOwnerAttack()
        {
            if (!IsOwner) return;
            ActivateInputActions();
            BindInputEvents();
        }

        private void ReleaseOwnerAttack()
        {
            if (!IsOwner) return;
            UnbindInputEvents();
            DeactivateInputActions();
        }

        private void ActivateInputActions()
        {
            _attackAction.action.Enable();
        }

        private void DeactivateInputActions()
        {
            _attackAction.action.Disable();
        }

        private void BindInputEvents()
        {
            // 공격 키가 눌렸을 때의 기능 바인딩
            _attackAction.action.performed += HandleAttack;
            _attackAction.action.canceled += HandleAttack;
        }

        private void UnbindInputEvents()
        {
            _attackAction.action.performed -= HandleAttack;
            _attackAction.action.canceled -= HandleAttack;
        }
    
        // '서버'만 발사체를 생성할 수 있다.
        //    -> 키 입력에 대한 반응이되, 로직은 서버에서 처리.

        private void HandleAttack(InputAction.CallbackContext context)
        {
            FireRPC(_mazzleTransform.forward);
        }

        [Rpc(SendTo.Server,InvokePermission = RpcInvokePermission.Owner)] 
        private void FireRPC(Vector3 direction)
        {
            // 연사 제한에 걸리면 ㄴㄴ
            if (!TryUseCooldown()) return;
            SpawnProjectile(direction);
        }

        private void SpawnProjectile(Vector3 direction)
        {
            NetworkObject projectile = _projectilePrefab.InstantiateAndSpawn(
                NetworkManager,
                NetworkManager.ServerClientId,
                false,
                false,
                false,
                _mazzleTransform.position,
                Quaternion.LookRotation(direction)
                );
            /*NetworkObject projectile = Instantiate(_projectilePrefab, direction, Quaternion.identity);
            projectile.Spawn();*/
            //projectile.GetComponent<프로젝타일>().초기화.이동.... 수행
            projectile.GetComponent<Projecttile>().Init(OwnerClientId);
        }
        private bool TryUseCooldown()
        {
            if(Time.time < _nextFireTime) return false;
            _nextFireTime= Time.time + _fireCooldown;
            return true;
        }
    
    }
}
