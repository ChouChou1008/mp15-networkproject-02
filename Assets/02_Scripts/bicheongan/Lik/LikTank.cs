using Unity.Netcode;
using UnityEngine;

public class LikTank : NetworkBehaviour
{
    [Header("잉크양 설정")]
    [SerializeField] private float _maxInk;
    [SerializeField] private float _currentLik;

    [Header("잉크 획복 설정")]
    [SerializeField] private float _recoveryDelay;
    [SerializeField] private float _recoverySeconds;

    private float _lastInputTime; // 마지막 입력 시간 저장

    public override void OnNetworkSpawn()
    {
        _currentLik = _maxInk;
    }

    private void Update()
    {
        RecoveryInk();
    }

    private void RecoveryInk()
    {
        if (!IsOwner) return;
        if (Time.time - _lastInputTime < _recoveryDelay) return; // 사용시점으로 회복 막음
        if (_maxInk < _currentLik) return;
        _currentLik += _recoverySeconds * Time.deltaTime;
        if (_maxInk <= _currentLik)
        {
            _currentLik = _maxInk;
        }
    }

    public bool UseLik(float useInk)
    {
        _lastInputTime = Time.time; // 마지막 입력 시간 저장
        if (useInk > _currentLik) return false;
        _currentLik -= useInk;
        Debug.Log($"잉크 사용{useInk}, 남은 양{_currentLik}");
        return true;
    }
}
