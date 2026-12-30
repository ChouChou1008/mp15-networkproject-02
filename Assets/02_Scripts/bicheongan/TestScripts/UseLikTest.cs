using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class UseLikTest : NetworkBehaviour
{
    [SerializeField] private InputActionReference _inputKey;
    [SerializeField] private float _likAmount;
    [SerializeField] private LikTank _checkLik;

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;
        ActivateInputActions();
    }
    private void Update()
    {
        if (!IsOwner) return;
        if (!_inputKey.action.IsPressed()) return;
        Fire();
    }
    public override void OnNetworkDespawn()
    {
        if (!IsOwner) return;
        DeactivateInputActions();
    }
    private void ActivateInputActions()
    {
        _inputKey.action.Enable();
    }
    private void DeactivateInputActions()
    {
        _inputKey.action.Disable();
    }

    private void Fire()
    {
        if (!_checkLik.UseLik(_likAmount)) return;

    }
}
