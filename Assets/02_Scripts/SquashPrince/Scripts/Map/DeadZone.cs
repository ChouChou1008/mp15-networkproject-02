using Unity.Netcode;
using UnityEngine;

// 바다에 빠진 플레이어를 찾는다. 스플래툰처럼 물에 빠지면 죽고 리스폰한다.
// 물 표면보다 조금 아래에 Is Trigger를 켠 넓은 콜라이더를 두고 함께 붙인다.
// 트리거가 확실히 동작하도록 Is Kinematic을 켠 Rigidbody도 붙인다.
public class DeadZone : MonoBehaviour
{
    [SerializeField] private MapData _mapData;

    private void OnTriggerEnter(Collider other)
    {
        // 죽음은 방장만 판정해야 두 번 죽지 않는다.
        if (!NetworkManager.Singleton.IsServer) return;

        // 총알 등 플레이어가 아닌 것은 무시한다.
        if ((_mapData.PlayerLayer & (1 << other.gameObject.layer)) != 0)
        {
#if UNITY_EDITOR
            Debug.Log($"[DeadZone] {other.name}이(가) 바다에 빠졌다. 여기서 죽는 함수를 호출해야 한다.");
#endif

            // TODO: [합칠 때] 플레이어 담당의 죽는 함수를 호출한다. 예) player.Die()
            // 리스폰 위치로 옮기는 일은 죽음 처리에서 MapManager.GetSpawnPoint를 불러서 한다. 여기서 직접 옮기지 않는다.

        }
    }
}
