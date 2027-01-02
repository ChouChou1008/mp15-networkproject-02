using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

// Diving 키를 누르는 동안 해파리, 떼면 사람 형태가 된다.
// 형태 값은 PlayerState가 가지고, 이 스크립트는 형태 변경 요청과 모델 교체를 맡는다.
// 잠수하는 동안에는 해파리 모델을 바닥에 절반쯤 박힌 높이로 내린다.
public class PlayerFormChanger : NetworkBehaviour
{
    [SerializeField] private InputActionReference _divingAction;
    [SerializeField] private GameObject _humanModel;
    [SerializeField] private GameObject _jellyFishModel;
    [SerializeField] private float _diveDepth = 1f;     // 잠수할 때 모델이 내려가는 깊이

    private PlayerState _playerState;
    private Vector3 _jellyFishStartPosition;            // 해파리 모델의 처음 위치 (부모 기준)
    
    private void Awake() => CacheComponents();

    public override void OnNetworkSpawn()
    {
        BindFormEvent();
        BindMoveEvent();
        BindInputEvents();
    }

    private void Start() => Init();

    // 입력을 끌 때 형태가 바뀔 수 있으므로, 형태 이벤트를 나중에 해제한다.
    public override void OnNetworkDespawn()
    {
        UnbindInputEvents();
        UnbindMoveEvent();
        UnbindFormEvent();
    }

    private void OnDivingPerformed(InputAction.CallbackContext ctx)
    {
        // _playerState의 SetPlayerForm()으로 해파리 형태로 바꾼다.
        _playerState.SetPlayerForm(PlayerForm.JellyFish);
    }

    private void OnDivingCanceled(InputAction.CallbackContext ctx)
    {
        // _playerState의 SetPlayerForm()으로 사람 형태로 바꾼다.
        _playerState.SetPlayerForm(PlayerForm.Human);
    }

    // 형태가 바뀌었을 때 PlayerState의 이벤트로 불린다.
    private void HandleFormChanged(PlayerForm playerForm)
    {
        // ChangeModel()에 바뀐 형태를 넘긴다.
        ChangeModel(playerForm);
    }

    private void ChangeModel(PlayerForm playerForm)
    {
        // playerForm이 해파리인지 bool 지역 변수에 담는다.
        bool isJellyFish = playerForm == PlayerForm.JellyFish;
        // 해파리이면 _humanModel을 끄고, 아니면 켠다. (SetActive)
        // _jellyFishModel은 _humanModel과 반대로 켜고 끈다.
        if (isJellyFish)
        {
            _humanModel.SetActive(false);
            _jellyFishModel.SetActive(true);
        }
        else
        {
            _jellyFishModel.SetActive(false);
            _humanModel.SetActive(true);
        }
        
    }

    // 움직임 상태가 바뀌었을 때 PlayerState의 이벤트로 불린다.
    private void HandleMoveStateChanged(MoveState moveState)
    {
        // moveState가 Diving인지를 ChangeModelHeight()에 넘긴다.
        if (moveState == MoveState.Diving)
        {
            ChangeModelHeight(true);
        }
        else
        {
            ChangeModelHeight(false);
        }
    }

    // 잠수 중이면 해파리 모델을 바닥에 박고, 아니면 처음 위치로 되돌린다.
    // 콜라이더는 Player에 있으므로 모델만 움직이면 이동에 영향이 없다.
    private void ChangeModelHeight(bool isDiving)
    {
        // _jellyFishStartPosition을 담은 Vector3 지역 변수를 만든다. 지금 위치에서 계산하면 잠수할 때마다 위치가 어긋날 수 있다.
        Vector3 position = _jellyFishStartPosition;
        // isDiving이면 지역 변수의 y에서 _diveDepth를 뺀다.
        if (isDiving)
        {
            position.y -= _diveDepth;
        }
        // _jellyFishModel의 localPosition에 지역 변수를 넣는다.
        _jellyFishModel.transform.localPosition = position;
        
    }

    private void BindInputEvents()
    {
        if(!IsOwner) return;
        // _divingAction의 액션을 켠다.
        _divingAction.action.Enable();
        // performed에 OnDivingPerformed를, canceled에 OnDivingCanceled를 등록한다.
        _divingAction.action.performed += OnDivingPerformed;
        _divingAction.action.canceled += OnDivingCanceled;
    }

    private void UnbindInputEvents()
    {
        if(!IsOwner) return;
        // _divingAction의 액션을 끈다. 누르던 중이면 이때 canceled가 불려 형태가 돌아오므로, 등록 해제보다 먼저 한다.
        _divingAction.action.Disable();
        // BindInputEvents()에서 등록한 것을 모두 해제한다.
        _divingAction.action.performed -= OnDivingPerformed;
        _divingAction.action.canceled -= OnDivingCanceled;
    }

    private void BindFormEvent()
    {
        // _playerState의 OnPlayerFormChanged에 HandleFormChanged를 등록한다.
        _playerState.OnPlayerFormChanged += HandleFormChanged;
    }

    private void UnbindFormEvent()
    {
        // BindFormEvent()에서 등록한 것을 해제한다.
        _playerState.OnPlayerFormChanged -= HandleFormChanged;
    }

    private void BindMoveEvent()
    {
        // _playerState의 OnMoveStateChanged에 HandleMoveStateChanged를 등록한다.
        _playerState.OnMoveStateChanged += HandleMoveStateChanged;
    }

    private void UnbindMoveEvent()
    {
        // BindMoveEvent()에서 등록한 것을 해제한다.
        _playerState.OnMoveStateChanged -= HandleMoveStateChanged;
        // 해제한 뒤에는 잠수가 끝나도 알 수 없으므로, ChangeModelHeight()로 모델을 처음 위치로 되돌린다.
        Init();
        ChangeModelHeight(false);
    }

    private void CacheComponents()
    {
        // 같은 오브젝트의 PlayerState를 _playerState에 넣는다.
        _playerState = GetComponent<PlayerState>();
        // _jellyFishModel의 localPosition을 _jellyFishStartPosition에 저장한다.
        _jellyFishStartPosition = _jellyFishModel.transform.localPosition;
    }

    private void Init()
    {
        // 시작할 때 모델이 현재 형태와 맞도록, _playerState의 PlayerForm으로 ChangeModel()을 부른다.
        ChangeModel(_playerState.PlayerForm);
        ChangeModelHeight(_playerState.MoveState == MoveState.Diving);
    }
}
