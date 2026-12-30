using System;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;

namespace MultiReference
{
    public class NetworkMove : MonoBehaviour
    {
        [SerializeField] private InputActionReference _moveAction;
        [SerializeField] private float _speed = 3f;
    
        private NetworkObject _networkObject;
        private NetworkTransform _networkTransform;
    
        private Vector2 _moveInput;
    
        private void OnEnable()
        {
            _moveAction.action.Enable();
            BindActionEvents();
        }

        private void Awake()
        {
            _networkTransform = GetComponent<NetworkTransform>();
            _networkObject = GetComponent<NetworkObject>();
        }

        private void start()
        {
          _networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;  
      
        } 

        private void Update()
        {
            Move();
        }

        private void OnDisable()
        {
            _moveAction.action.Disable();
            UnBindActionEvents();
        }
        private void BindActionEvents()
        {
            _moveAction.action.performed += OnMove;
            _moveAction.action.canceled += OnMove;
       
        }
        private void UnBindActionEvents()
        {
            _moveAction.action.performed -= OnMove;
            _moveAction.action.canceled -= OnMove;
       
        }

        private void OnMove(InputAction.CallbackContext context)
        {
  
            _moveInput = context.ReadValue<Vector2>();
        }

        private void Move()
        {
            if(!_networkObject.IsOwner) return;
            Vector3 move = new Vector3(_moveInput.x, 0, _moveInput.y);
            transform.position += move * _speed * Time.deltaTime;
        }
    
    }
}
