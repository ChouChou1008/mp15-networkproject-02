using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

public class ChangeOwner : MonoBehaviour
{
   [SerializeField] private NetworkObject _prefabs;
   [SerializeField] private NetworkTransform _spawnPoint;
   [SerializeField] private NetworkObject _lastBox;

   private void Update()
   {
      ReadSpawnKey();
   }

   private void ReadSpawnKey()
   {
      
   }

   private void SpawnBox()
   {
      if (!NetworkManager.Singleton.IsServer) return;
      //NetworkObject box = Instantiate(_prefabs,_spawnPoint,Quaternion.identity);
      
   }
}
