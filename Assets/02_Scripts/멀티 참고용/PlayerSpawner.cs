using System.Collections.Generic;
using Unity.Netcode;
using Unity.Networking.Transport;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MultiReference
{
    public class PlayerSpawner : NetworkBehaviour
    {
        [SerializeField] private string _gameSceneName;
        [SerializeField] private NetworkObject _playerPrefab;
        [SerializeField] private Transform[] _spawnPoints;
    
        private Dictionary<ulong,NetworkObject> _spawnObjects = new Dictionary<ulong, NetworkObject>();
        private Dictionary<ulong, int> _slotByClient = new Dictionary<ulong, int>(); 
        //clientId가 몇번 째 스폰 구역이 있는지?

        public override void OnNetworkSpawn()
        {
            BindNetworkEvents();
        }

        public override void OnNetworkDespawn()
        {
            UnbindNetworkEvents();
        }

        private void BindNetworkEvents()
        {
            if(!IsServer) return;
            NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
            NetworkManager.OnConnectionEvent += HandleConnectionEvent;
            //연결되었을 때, 게임 도중에 입장
        }

        private void UnbindNetworkEvents()
        {
            if(!IsServer) return;
            NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;
            NetworkManager.OnConnectionEvent -= HandleConnectionEvent;
        }

        private void HandleConnectionEvent(NetworkManager manager, ConnectionEventData  eventData)
        {
            if (eventData.EventType == ConnectionEvent.ClientConnected)
            {
                SpawnPlayer(eventData.ClientId);
            }
            else if (eventData.EventType == ConnectionEvent.ClientDisconnected)
            // 클라이언트 가 중간에 빡종한 경우
            {
                _spawnObjects[eventData.ClientId].Despawn();
                ReleaseSlot(eventData.ClientId);
            }
        }

        private void HandleLoadEventCompleted(string sceneName, 
            LoadSceneMode loadSceneMode, List<ulong> clientsCompleted,
            List<ulong> clientsTimeOut)
        {
            if (sceneName != _gameSceneName) return;

            foreach (ulong clientId in clientsCompleted)
            {
                SpawnPlayer(clientId); 
            }
        }
        // 플레이어 스폰
        private  void SpawnPlayer(ulong clientId)
        {
            if (_slotByClient.ContainsKey(clientId)) return; // 이 위치에 이미 스폰이 되어 있으면
        
            int slot = FindEmptySlot();
            if (slot == -1)
            {
                Debug.LogWarning($"PlayerSpawner : 빈 스폰지점 없음 - {clientId}");
                return;
            }
            _slotByClient.Add(clientId, slot);
            _spawnObjects[clientId] = _playerPrefab;
        
            Transform point = _spawnPoints[slot];
            NetworkObject player = Instantiate(_playerPrefab, point.position, point.rotation);
            player.SpawnAsPlayerObject(clientId, false);
            player.GetComponent<PlayerRespawn>().SetSpawnPosition(point.position);
        }

        // 빈 슬롯 찾는 기능.
        private int FindEmptySlot()
        {
            for (int i = 0; i < _spawnPoints.Length; i++)
            {
                if (!_slotByClient.ContainsValue(i)) return i;
            }

            return -1;
        }
    
        // 슬롯을 빈 공간으로 두는 기능.

        private void ReleaseSlot(ulong clientId)
        {
            _slotByClient.Remove(clientId);
        }
    }
}
