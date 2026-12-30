using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace MultiReference
{
    public class CoinSpawner : NetworkBehaviour
    {
        [SerializeField] private float _spawnAreaSize;
        [SerializeField] private Vector3 _gizmoOffset;
        [SerializeField] private NetworkObject _coinPrefab;
        [SerializeField] private float _spawnInterval;
    
    
        private Coroutine _SpawnCoroutine;

        public override void OnNetworkSpawn() => StartSpawning();
        public override void OnNetworkDespawn() => StopSpawning();
    
    

        private void StartSpawning()
        {
            if (!IsServer) return;
            _SpawnCoroutine = StartCoroutine(SpawnRoutine());
        }

        private IEnumerator SpawnRoutine()
        {
            while (true)
            {
                Spawn();
                yield return new WaitForSeconds(_spawnInterval);
            }
        }

        private void Spawn()
        {
            float half =  _spawnAreaSize / 2;
            float x = Random.Range(-half, half);
            float y = Random.Range(-half, half);
            Vector3 position = new Vector3(x,0,y);

            _coinPrefab.InstantiateAndSpawn(
                NetworkManager.Singleton,
                NetworkManager.ServerClientId,
                true,
                false,
                false,
                position,
                Quaternion.identity
            );
        }

        private void StopSpawning()
        {
            if(!IsServer)  return;
        
            StopCoroutine(_SpawnCoroutine);
        }
    
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.orange;
            Vector3 center = transform.position + _gizmoOffset;
            Gizmos.DrawWireCube(center, new Vector3(_spawnAreaSize, 0.1f,_spawnAreaSize));
        
        }

    }
}
