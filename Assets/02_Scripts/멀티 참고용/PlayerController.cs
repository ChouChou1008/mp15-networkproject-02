using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MultiReference
{
    public class PlayerController : NetworkBehaviour
    {
        [SerializeField] private InputActionReference _moveAction;
        [SerializeField] private float _moveSpeed;
        [SerializeField] private Color _myColor;
        [SerializeField] private Renderer _renderer;
    
        private Vector2 _moveInput;

        // 스폰을 됐다면 무족건 실행한다점! 스폰할 때마다 똑같이 작동한다!
        public override void OnNetworkSpawn() => InitOwnerPlayer(); 
        // Network에서 구독
        public override void OnNetworkDespawn()=> ReleaseOwnerPlayer();
        // Network에서 해제
    
        private void InitOwnerPlayer()
        {
            if (!IsOwner) return; 
            AppleOwnerColor();
            ActivateInputActions();
            BindInputActions();
            // 컬러 변경
            // 인풋이벤트 활성화 + 바인드
        }
        private void ReleaseOwnerPlayer()
        {
            if (!IsOwner) return;
            UnbindInputActions();
            DeactivateInputActions();
            // 인풋이벤트 언바인드 + 비활성화
        }

        private void BindInputActions()
        {
            _moveAction.action.performed += HandleMove;
            _moveAction.action.canceled += HandleMove;
        }

        private void UnbindInputActions()
        {
            _moveAction.action.performed -= HandleMove;
            _moveAction.action.canceled -= HandleMove;
        }

        private void Update()
        {
            Move();
        }

        private void HandleMove(InputAction.CallbackContext ctx)
        {
            _moveInput = ctx.ReadValue<Vector2>();
        }

        private void Move()
        {
            Vector3 direction = new Vector3(_moveInput.x, 0, _moveInput.y);
            transform.position += direction * _moveSpeed * Time.deltaTime;
        }
    

        private void ActivateInputActions()
        {
            _moveAction.action.Enable();
        }

        private void DeactivateInputActions()
        {
            _moveAction.action.Disable();
        }

        private void AppleOwnerColor()
        {
            _renderer.material.color = _myColor;
        }
    }
}
