using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace MultiReference
{
    public class Projecttile : NetworkBehaviour
    {
       [SerializeField] private float _speed;
       [SerializeField] private float _lifetime;
       [SerializeField] private int _damage;
       [SerializeField] private Color _color;
   
       private ulong _shooterClientId;

       private void OnTriggerEnter(Collider other)=> TryHit(other);
   
       public override void OnNetworkSpawn() => StartLifetime();

       public void Update() => MoveForward();
   
       public override void OnNetworkDespawn()
       {
          // 이건 사용하지않음. 사용하지 않은 이유는
       }

       public void Init(ulong shooterClientId)
       {
          _shooterClientId = shooterClientId;
       }

       private void TryHit(Collider other)
       {
          if(!IsServer || !IsSpawned) return;
     
          if(other.isTrigger) return;
      
          if (other.TryGetComponent(out PlayerStats stats))
          {
             if (stats.OwnerClientId == _shooterClientId) return;
             stats.TakeDamage(_damage);
         
             //피격이된다는 -> NetworkVariable로
         
             Debug.Log($"{_shooterClientId} 공격 -> {stats.OwnerClientId}");
             other.GetComponent<PlayerHitEffect>().PlayEffectRpc();
             //효과 출력. 몇초 동안 색갈이 변경 또는 partical;
          }
          NetworkObject.Despawn();
       }

       private void MoveForward()
       {
          if(!IsServer) return;
          transform.position += transform.forward * _speed * Time.deltaTime;
      
       }

       private void StartLifetime()
       {
          if (!IsServer) return;
          // 코루틴으로 일정 시간 후 파괴하기.
          StartCoroutine(DespawnAfterLifetime());

       }
   
   
       private IEnumerator DespawnAfterLifetime()
       {
          yield return new WaitForSeconds(_lifetime);
          if (!IsSpawned) yield break;
          NetworkObject.Despawn();
       }
    }
}
