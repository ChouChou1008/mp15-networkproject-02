using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace MultiReference
{
    public class PlayerRespawn : NetworkBehaviour
    {
        private PlayerStats _stats;
        private NetworkTransform  _networkTransform;
        private Vector3 _spawnPosition;
    

        private void Awake() => CacheComponent();
        public override void OnNetworkSpawn() => BindStatEvents();
        public override void OnNetworkDespawn()=> UnbindStatEvents();
   
        public void SetSpawnPosition(Vector3 spawnPosition) => _spawnPosition = spawnPosition;
    
        private void BindStatEvents()
        {
            if (!IsServer) return;
            _stats.OnDied += HandleDied;
        }

        private void UnbindStatEvents()
        {
            if (!IsServer) return;
            _stats.OnDied -= HandleDied;
        }

        private void HandleDied()
        {
            Respawn();
        }
    

        private void Respawn()
        {
            _stats.ResetHealth();
            // 스폰 지점으로 옮기기.
            TeleportRpc(_spawnPosition);

        }
        //RPC로, 오저쪽에서 '_spawnPosition' 으로 옮긴다.
        [Rpc(SendTo.Owner)]
        private void TeleportRpc(Vector3 position)
        {
            _networkTransform.Teleport(position,  
                Quaternion.identity,transform.localScale);
        }
    

    
        private void CacheComponent()
        {
            _stats = GetComponent<PlayerStats>();
            _networkTransform = GetComponent<NetworkTransform>();
        }
    }
}
