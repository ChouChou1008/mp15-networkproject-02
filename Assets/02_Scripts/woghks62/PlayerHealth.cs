using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// 플레이어의 체력과 사망을 맡는다.
// 체력은 방장(서버)만 바꾸고, 생존 상태는 각자 동기화된 체력을 보고 정한다.
public class PlayerHealth : NetworkBehaviour
{
    [SerializeField] private float _maxHealth = 100f;

    // 기본 설정이라 읽기는 모두, 쓰기는 서버만 할 수 있다.
    private readonly NetworkVariable<float> _currentHealth = new NetworkVariable<float>();

    private PlayerState _playerState;

    public float CurrentHealth => _currentHealth.Value;

    private void Awake() => CacheComponents();
    

    public override void OnNetworkSpawn()
    {
        // Init()으로 체력을 먼저 채운다. 순서가 바뀌면 서버가 체력 0을 보고 사망으로 처리한다.
        Init();
        // BindHealthEvent()로 체력 변경 이벤트를 구독한다.
        BindHealthEvent();
        // UpdateLifeState()를 한 번 부른다. 늦게 들어온 사람은 이미 정해진 체력에 대한 변경 이벤트를 받지 못한다.
        UpdateLifeState();
        
    }

    public override void OnNetworkDespawn()
    {
        // UnbindHealthEvent()로 구독을 해제한다.
        UnbindHealthEvent();
    }

    // 무기가 서버에서 부른다.
    public void TakeDamage(float damage)
    {
        // 서버가 아니면 끝낸다.
        if(!IsServer) return;
        // 피해량이 0 이하이면 끝낸다. 음수가 들어오면 체력이 늘어난다.
        if (damage <= 0) return;
        // 이미 체력이 0이면 끝낸다.
        if (_currentHealth.Value <= 0) return;
        // 체력에서 피해량을 뺀다. 0보다 작아지지 않게 한다.
        _currentHealth.Value -= damage;
        if (_currentHealth.Value <= 0)
        {
            _currentHealth.Value = 0;
        }
    }

    // 바다에 빠졌을 때처럼 남은 체력과 관계없이 바로 죽일 때 서버에서 부른다.
    public void Die()
    {
        // 서버가 아니면 끝낸다.
        if(!IsServer) return;
        // 체력을 0으로 만든다. 사망 상태는 UpdateLifeState()가 바꾸므로 여기서 바꾸지 않는다.
        _currentHealth.Value = 0;
    }

    // 체력이 바뀌면 서버와 모든 클라이언트에서 불린다.
    private void HandleHealthChanged(float previousHealth, float currentHealth)
    {
        // UpdateLifeState()를 부른다.
        UpdateLifeState();
    }

    private void UpdateLifeState()
    {
        // 체력이 0보다 크면 Alive, 아니면 Dead를 고른다.
        LifeState currentState = _currentHealth.Value > 0 ? LifeState.Alive : LifeState.Dead;
        // _playerState의 SetLifeState()에 넘긴다. 같은 상태면 이벤트가 다시 울리지 않는다.
        _playerState.SetLifeState(currentState);
    }

    private void BindHealthEvent()
    {
        // _currentHealth의 OnValueChanged에 HandleHealthChanged를 등록한다.
        _currentHealth.OnValueChanged += HandleHealthChanged;
    }

    private void UnbindHealthEvent()
    {
        // BindHealthEvent()에서 등록한 것을 해제한다.
        _currentHealth.OnValueChanged -= HandleHealthChanged;
    }

    private void CacheComponents()
    {
        // 같은 오브젝트의 PlayerState를 _playerState에 넣는다.
        _playerState = GetComponent<PlayerState>();
    }

    private void Init()
    {
        // 서버가 아니면 끝낸다. 클라이언트가 값을 쓰면 오류가 난다.
        if (!IsServer) return;
        // 현재 체력을 _maxHealth로 채운다.
        _currentHealth.Value = _maxHealth;
    }
    
    
    // ----------------------- test
    /*
     [SerializeField] private InputActionReference _testInput;
     
     private void Start() => Test();

    private void Test()
    {
        Debug2();
        _testInput.action.Enable();
        _testInput.action.performed += OnTest;
    }

    private void OnTest(InputAction.CallbackContext ctx)
    {
        TakeDamage(10);
        Debug2();
    }

    private void Debug2()
    {
        Debug.Log($"현재 피 : {_currentHealth.Value}");
    }
    */
}
