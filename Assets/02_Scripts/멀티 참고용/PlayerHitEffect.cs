using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

namespace MultiReference
{
    public class PlayerHitEffect : NetworkBehaviour
    {
       private ParticleSystem _particleSystem;
   
       private void Awake()
       {
          _particleSystem = GetComponent<ParticleSystem>();
       }
   
       [Rpc(SendTo.ClientsAndHost)]
       public void PlayEffectRpc()
       {
          // 파트클을 활성화 시키던..
          // 코루틴이나 애니메이션을 색갈을 바꾸던
          _particleSystem.Play();
          StartCoroutine(ParticalTime());
       }

       private IEnumerator ParticalTime()
       {
          yield return  new WaitForSeconds(1f);
          StopEffectRpc();
       }
       public void  StopEffectRpc()
       {
          _particleSystem.Stop();
       }
    }
}
