using Unity.Netcode;
using UnityEngine;

// 롤러 테스트용. 플레이어 대신 바닥 상태를 확인해 롤러의 공격 방식을 정한다. 키는 롤러가 읽는다.
// PlayerController가 같은 일을 하게 되면 이 스크립트는 뗀다.
public class RollerAttackTest : NetworkBehaviour
{
    [SerializeField] private Roller _roller;
    [SerializeField] private PlayerSensor _playerSensor;

    private void Update() => UpdateAttackMode();

    private void UpdateAttackMode()
    {
        // TODO 1: Owner가 아니면 끝낸다.
        if(!IsOwner) return;
        // TODO 2: _playerSensor의 Sense를 불러 바닥 상태를 갱신한다. PlayerController가 있으면 대신 불러 주므로 필요 없다.
        _playerSensor.Sense();
        // TODO 3: 공중이면 true, 땅이면 false로 롤러의 SetVerticalMode를 부른다.
        if(!_playerSensor.IsGrounded)
        {
            _roller.SetVerticalMode(true);
            return;
        }
        _roller.SetVerticalMode(false);
        
    }
}
