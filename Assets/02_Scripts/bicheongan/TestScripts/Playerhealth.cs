using Unity.Netcode;
using UnityEngine;

public class Playerhealth : NetworkBehaviour
{
    [SerializeField] private float _maxHealth = 100f;

    private NetworkVariable<float> _health = new();

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;
        _health.Value = _maxHealth;
    }

    // 체력은 서버만 바꿀 수 있다
    public void TakeDamage(float damage)
    {
        if (!IsServer) return;
        _health.Value = Mathf.Max(_health.Value - damage, 0f);
        Debug.Log($"{name} 피해 {damage}, 남은 체력 {_health.Value}");
    }

}
