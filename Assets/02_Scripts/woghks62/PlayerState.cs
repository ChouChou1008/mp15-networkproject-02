using System;
using UnityEngine;

public class PlayerState : MonoBehaviour
{
    private PlayerForm _playerForm;
    private MoveState _moveState;
    private GroundType _groundType;
    private LifeState _lifeState;
    
    public PlayerForm PlayerForm => _playerForm;
    public MoveState MoveState => _moveState;
    public GroundType GroundType => _groundType;
    public LifeState LifeState => _lifeState;
    
    public event Action<PlayerForm>  OnPlayerFormChanged;   // 형태 변경 : 사람, 해파리
    public event Action<MoveState> OnMoveStateChanged;      // 움직임 변경 : 잠수,걷기,벽오르기 등
    public event Action<LifeState>  OnLifeStateChanged;     // 상태 변경 : 죽음, 무적, 생존

    public void SetPlayerForm(PlayerForm playerForm)
    {
        if(_playerForm == playerForm) return;
        _playerForm = playerForm;
        OnPlayerFormChanged?.Invoke(_playerForm);
    }

    public void SetMoveState(MoveState moveState)
    {
        if(_moveState == moveState) return;
        _moveState = moveState;
        OnMoveStateChanged?.Invoke(_moveState);
    }

    public void SetLifeState(LifeState lifeState)
    {
        if(_lifeState == lifeState) return;
        _lifeState = lifeState;
        OnLifeStateChanged?.Invoke(_lifeState);
    }
    
}