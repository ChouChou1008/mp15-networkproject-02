using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMoveTest : NetworkBehaviour
{
    [SerializeField] private InputActionReference _moveAction;
    [SerializeField] private float _moveSpeed;
    [SerializeField] private Color _myColor;
    [SerializeField] private Renderer _render;
    private Vector2 _moveInput;

    public override void OnNetworkSpawn()
    {
        InitOwnerPlayer();
    }
    private void Update()
    {
        Move();
    }
    public override void OnNetworkDespawn()
    {
        ReleaseOwnerPlayer();
    }
    private void BindInputevents()
    {
        _moveAction.action.performed += HandleMoveInput;
        _moveAction.action.canceled += HandleMoveInput;
    }
    private void UnbindInputevents()
    {
        _moveAction.action.performed -= HandleMoveInput;
        _moveAction.action.canceled -= HandleMoveInput;
    }
    private void HandleMoveInput(InputAction.CallbackContext ctx)
    {
        _moveInput = ctx.ReadValue<Vector2>();
    }
    private void InitOwnerPlayer()
    {
        // 자신의 플레이어라면
        if (!IsOwner) return;
        ApplyOwnerColor();// 컬러 변경
        ActivateInputAction();
        BindInputevents();// 인풋이벤트 활성화 + 바인드
    }
    private void ReleaseOwnerPlayer()
    {
        if (!IsOwner) return;
        // 자신의 플레이어 라면
        UnbindInputevents();
        DeactivateInputAction();
        // 인풋이벤트 언바인드 + 비활성화
    }
    private void Move()
    {
        if (!IsOwner) return;
        Vector3 directon = new Vector3(_moveInput.x, 0, _moveInput.y).normalized;
        transform.position += directon * _moveSpeed * Time.deltaTime;

        if (directon != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(directon);
        }
    }
    private void ActivateInputAction()
    {
        _moveAction.action.Enable();
    }
    private void DeactivateInputAction()
    {
        _moveAction.action.Disable();
    }
    private void ApplyOwnerColor()
    {
        _render.material.color = _myColor;
    }
}
