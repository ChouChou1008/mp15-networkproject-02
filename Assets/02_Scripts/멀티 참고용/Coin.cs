using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace MultiReference
{
    public class Coin : NetworkBehaviour
    {
        [SerializeField] private float _lifeTime;

        private void OnTriggerEnter(Collider other)
        {
            TryCollect(other);
        }

        public override void OnNetworkSpawn() => StartLifetime();

        private void TryCollect(Collider other)
        {
            if(!IsServer || !IsSpawned) return;
            if (!other.TryGetComponent(out PlayerStats stat)) return;
            stat.AddScore(1);
            NetworkObject.Despawn();
        }
        private void Update()
        {
            transform.Rotate(0f,90f * Time.deltaTime,0f);
        }
        private void StartLifetime()
        {
            if (!IsServer) return; // 서버에서만
            StartCoroutine(DespawnAfterLifeTime());
        }
    
        private IEnumerator DespawnAfterLifeTime()
        {
            yield return new WaitForSeconds(_lifeTime);
            NetworkObject.Despawn(); // 자기 자신을 
        }
    
        /*private void Start()
        {
            StartCoroutine(DspawnAfterLifeTime());
        }
        private IEnumerator DspawnAfterLifeTime()
        {
            yield return new WaitForSeconds(_lifeTime);
            Destroy(gameObject);
        }*/
    }
}
