using System;
using Unity.Netcode;
using UnityEngine;

public class PlayerState : NetworkBehaviour
{
    private readonly NetworkVariable<PlayerForm> _playerForm = 
        new NetworkVariable<PlayerForm>(
            PlayerForm.Human,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);
    private readonly NetworkVariable<MoveState> _moveState
        = new NetworkVariable<MoveState>(
            MoveState.Ground,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);
    private GroundType _groundType;
    private LifeState _lifeState;
    
    public PlayerForm PlayerForm => _playerForm.Value;
    public MoveState MoveState => _moveState.Value;
    public GroundType GroundType => _groundType;
    public LifeState LifeState => _lifeState;
    
    public event Action<PlayerForm>  OnPlayerFormChanged;   // 형태 변경 : 사람, 해파리
    public event Action<MoveState> OnMoveStateChanged;      // 움직임 변경 : 잠수,걷기,벽오르기 등
    public event Action<LifeState>  OnLifeStateChanged;     // 상태 변경 : 죽음, 무적, 생존

    public override void OnNetworkSpawn()
    {
        BindFormEvent();
    }

    public override void OnNetworkDespawn()
    {
        UnbindFormEvent();
    }

    public void SetPlayerForm(PlayerForm playerForm)
    {
        if(_playerForm.Value == playerForm) return;
        _playerForm.Value = playerForm;
    }

    public void SetMoveState(MoveState moveState)
    {
        if(_moveState.Value == moveState) return;
        _moveState.Value = moveState;
        //OnMoveStateChanged?.Invoke(_moveState);
    }

    // 바닥 상태는 다른 스크립트가 읽기만 하므로 변경 이벤트가 없다.
    public void SetGroundType(GroundType groundType)
    {
        // _groundType에 받은 값을 넣는다.
        _groundType = groundType;
    }

    public void SetLifeState(LifeState lifeState)
    {
        if(_lifeState == lifeState) return;
        _lifeState = lifeState;
        OnLifeStateChanged?.Invoke(_lifeState);
    }

    private void HandleFormChange(PlayerForm prevPlayerForm, PlayerForm newPlayerForm)
    {
        OnPlayerFormChanged?.Invoke(newPlayerForm);
    }

    private void HandleStateChange(MoveState prevMoveState, MoveState newMoveState)
    {
        OnMoveStateChanged?.Invoke(newMoveState);
    }

    private void BindFormEvent()
    {
        _playerForm.OnValueChanged += HandleFormChange;
        _moveState.OnValueChanged += HandleStateChange;
    }

    private void UnbindFormEvent()
    {
        _playerForm.OnValueChanged -= HandleFormChange;
        _moveState.OnValueChanged -= HandleStateChange;
    }
    
}