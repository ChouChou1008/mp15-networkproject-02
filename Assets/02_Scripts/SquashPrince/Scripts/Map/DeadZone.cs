using UnityEngine;

// 바다에 빠진 플레이어를 찾는다. 스플래툰처럼 물에 빠지면 죽고 리스폰한다.
// 물 표면보다 조금 아래에 Is Trigger를 켠 넓은 콜라이더를 두고 함께 붙인다.
// 트리거가 확실히 동작하도록 Is Kinematic을 켠 Rigidbody도 붙인다.
public class DeadZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        // TODO 1: 방장이 아니면 끝낸다. 죽음은 방장만 판정해야 두 번 죽지 않는다.
        // TODO 2: other가 플레이어인지 확인한다. 총알 등은 무시한다.

#if UNITY_EDITOR
        Debug.Log($"[DeadZone] {other.name}이(가) 바다에 빠졌다. 여기서 죽는 함수를 호출해야 한다.");
#endif

        // TODO 3: [합칠 때] 플레이어 담당의 죽는 함수를 호출한다. 예) player.Die()
        // 리스폰 위치로 옮기는 일은 죽음 처리에서 MapManager.GetSpawnPoint를 불러서 한다. 여기서 직접 옮기지 않는다.
    }
}
