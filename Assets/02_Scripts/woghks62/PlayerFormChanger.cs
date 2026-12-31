using UnityEngine;
using UnityEngine.InputSystem;

// Diving 키를 누르는 동안 해파리, 떼면 사람 형태가 된다.
// 형태 값은 PlayerState가 가지고, 이 스크립트는 형태 변경 요청과 모델 교체를 맡는다.
public class PlayerFormChanger : MonoBehaviour
{
    [SerializeField] private InputActionReference _divingAction;
    [SerializeField] private GameObject _humanModel;
    [SerializeField] private GameObject _jellyFishModel;

    private PlayerState _playerState;

    private void Awake() => CacheComponents();

    private void OnEnable()
    {
        BindFormEvent();
        BindInputEvents();
    }

    private void Start() => Init();

    // 입력을 끌 때 형태가 바뀔 수 있으므로, 형태 이벤트를 나중에 해제한다.
    private void OnDisable()
    {
        UnbindInputEvents();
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

    private void BindInputEvents()
    {
        // _divingAction의 액션을 켠다.
        _divingAction.action.Enable();
        // performed에 OnDivingPerformed를, canceled에 OnDivingCanceled를 등록한다.
        _divingAction.action.performed += OnDivingPerformed;
        _divingAction.action.canceled += OnDivingCanceled;
    }

    private void UnbindInputEvents()
    {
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

    private void CacheComponents()
    {
        // 같은 오브젝트의 PlayerState를 _playerState에 넣는다.
        _playerState = GetComponent<PlayerState>();
    }

    private void Init()
    {
        // 시작할 때 모델이 현재 형태와 맞도록, _playerState의 PlayerForm으로 ChangeModel()을 부른다.
        ChangeModel(_playerState.PlayerForm);
    }
}
