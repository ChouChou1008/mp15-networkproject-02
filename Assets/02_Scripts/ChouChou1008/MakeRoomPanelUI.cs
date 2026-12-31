using System.Threading.Tasks;
using Firebase;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.LowLevelPhysics2D;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MakeRoomPanelUI : MonoBehaviour
{
    [SerializeField] private string _nextSceneName;

    [Header("MakeRoomPanel")]
    [SerializeField] private Image _mapImage;
    [SerializeField] private TMP_InputField _makeRoomName;
    [SerializeField] private Button[] _battleMemberChoise; //0. 2:2 1. 3:3 2. 4:4
    [SerializeField] private Button _publicRoom;
    [SerializeField] private Button _privateRoom;
    [SerializeField] private Button _makeRoomButton;
    
    [SerializeField] private Button _roomSceneBack;

    private int _maxPlayerCount; // 두 팀을 합친 방의 최대 인원
    private bool _isPrivate; // true면 목록에 보이지 않고 코드로만 참가하는 방
    
    private ISession _session;

    private void OnEnable()
    {
        BindButtonEvents();
    }

    private void Start() => Init();

    private void OnDisable()
    {
        UnbindButtonEvents();
    }

    private void Init()
    {
        // TODO 2, 3: 처음에 선택되어 있을 인원과 공개 여부를 정한다.
    }

    private void BindButtonEvents()
    {
        _makeRoomButton.onClick.AddListener(NextScene);
        _battleMemberChoise[0].onClick.AddListener(OnTwoVsTwoButtonCheck);
        _battleMemberChoise[1].onClick.AddListener(OnThreeVsThreeButtonCheck);
        _battleMemberChoise[2].onClick.AddListener(OnFourVsFourButtonCheck);
        _privateRoom.onClick.AddListener(OnPrivateRoomButtonCheck);
        _publicRoom.onClick.AddListener(OnPublicRoomButtonCheck);
        // TODO 1: 인원 버튼 3개와 공개, 비공개 버튼을 등록한다.
        // TODO 9: 만들기 버튼이 NextScene() 대신 OnCreateRoomButtonCheck()를 부르게 한다.
    }

    private void UnbindButtonEvents()
    {
        _makeRoomButton.onClick.RemoveListener(NextScene);
        _battleMemberChoise[0].onClick.RemoveListener(OnTwoVsTwoButtonCheck);
        _battleMemberChoise[1].onClick.RemoveListener(OnThreeVsThreeButtonCheck);
        _battleMemberChoise[2].onClick.RemoveListener(OnFourVsFourButtonCheck);
        _privateRoom.onClick.RemoveListener(OnPrivateRoomButtonCheck);
        _publicRoom.onClick.RemoveListener(OnPublicRoomButtonCheck);
        
        // TODO 1: 만들기 버튼을 포함해 등록한 버튼을 모두 해제한다. 등록한 메서드와 이름이 같아야 한다.
    }

    private void NextScene()
    {
        // TODO 8: 아래 방식은 내 화면만 이동한다. 참가자도 함께 이동하도록 NetworkManager의 씬 이동으로 바꾼다.
        //         JoinRoom의 InRoom()을 참고한다.
        SceneManager.LoadScene(_nextSceneName);
    }

    private void OnTwoVsTwoButtonCheck()
    {
        // TODO 2: 2 : 2 버튼 번호로 SelectMemberCount()를 호출한다.
        SelectMemberCount(4);
    }

    private void OnThreeVsThreeButtonCheck()
    {
        // TODO 2: 3 : 3 버튼 번호로 SelectMemberCount()를 호출한다.
        SelectMemberCount(6);
    }

    private void OnFourVsFourButtonCheck()
    {
        // TODO 2: 4 : 4 버튼 번호로 SelectMemberCount()를 호출한다.
        SelectMemberCount(8);
    }

    // 방의 최대 인원을 저장하고, 선택한 인원 버튼만 강조한다.
    private void SelectMemberCount(int buttonIndex)
    {
        // TODO 2: 버튼 번호(0, 1, 2)를 두 팀을 합친 인원(4, 6, 8)으로 바꿔 _maxPlayerCount에 저장한다.
        // TODO 2: _battleMemberChoise를 반복하며 선택한 버튼만 강조한다. LobbySessionUI의 ShowImage() 반복문을 참고한다.
        _maxPlayerCount =  buttonIndex;
        
    }

    private void OnPublicRoomButtonCheck()
    {
        // TODO 3: SelectPrivate()에 공개 방에 맞는 값을 넘긴다.
        SelectPrivate(!_isPrivate);
    }

    private void OnPrivateRoomButtonCheck()
    {
        // TODO 3: SelectPrivate()에 비공개 방에 맞는 값을 넘긴다.
        SelectPrivate(_isPrivate);
    }

    // 공개 여부를 저장하고, 선택한 버튼만 강조한다.
    private void SelectPrivate(bool isPrivate)
    {
        // TODO 3: 받은 값을 _isPrivate에 저장한다.
        // TODO 3: _publicRoom과 _privateRoom 중 선택한 버튼만 강조한다.
        _isPrivate = isPrivate;
        if (isPrivate)
        {
            _privateRoom.image.color = Color.green;
        }
        else
        {
            _publicRoom.image.color = Color.green;
        }
    }

    // 방 이름을 읽는다. 사용할 수 있는 이름이면 true를 반환한다.
    private bool TryReadRoomName(out string roomName)
    {
        // TODO 4: _makeRoomName의 글자에서 앞뒤 공백을 없애 roomName에 넣는다.
        // TODO 4: 비어 있으면 경고를 남기고 false, 아니면 true를 반환한다.
        // 아래 두 줄은 컴파일을 위한 임시 코드이므로 구현할 때 바꾼다.

        roomName = _makeRoomName.ToString().Trim();
        if (string.IsNullOrEmpty(roomName))
        {
            Debug.LogWarning("방 이름을 다시 입력하세요.");
            return false;
        }

        return true;
    }

    // 요청하는 동안 버튼을 잠가 방이 여러 번 만들어지는 것을 막는다.
    private void SetMakeRoomInteractable(bool isInteractable)
    {
        // TODO 5: 인원, 공개, 비공개, 만들기 버튼의 interactable을 바꾼다.
        for (int i = 0; i < _battleMemberChoise.Length; i++)
        {
            _battleMemberChoise[i].interactable = isInteractable;
        }
        _privateRoom.interactable = isInteractable;
        _publicRoom.interactable = isInteractable;
        _makeRoomButton.interactable = isInteractable;
        _roomSceneBack.interactable = isInteractable;
    }

    // Unity 서비스 로그인. Firebase 로그인과 별개이다.
    private async Task SignInAsync()
    {
        // TODO 6: UnityServices.State를 확인해, 초기화되지 않았으면 초기화를 기다린다.
        // TODO 6: AuthenticationService의 로그인 여부를 확인해, 로그인 전이면 익명 로그인을 기다린다.
        // 초기화가 끝나야 AuthenticationService를 쓸 수 있으므로 순서를 지킨다.
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();  
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"{AuthenticationService.Instance.PlayerId} : 로그인 완려");
        }
        
    }

    // Relay를 사용하는 방을 만들고, 만들어진 방을 반환한다.
    private async Task<ISession> CreateSessionAsync(string roomName) 
    {
        // TODO 7: SessionOptions를 만들고 방 이름, 최대 인원, 비공개 여부를 넣는다.
        // TODO 7: 옵션에 WithRelayNetwork()를 붙여 MultiplayerService에 방 생성을 요청하고 기다린다.
        // 아래 줄은 컴파일을 위한 임시 코드이므로, 만들어진 방을 반환하도록 바꾼다.
        SessionOptions options = new SessionOptions();
        options.Name = roomName;
        options.MaxPlayers = _maxPlayerCount;
        
        IHostSession session = await MultiplayerService.Instance.CreateSessionAsync(options.WithRelayNetwork());
        return session;
    }

    // 방 만들기 전체 순서를 관리한다.
    private async void OnCreateRoomButtonCheck()
    {
        // TODO 9: 방 이름을 읽고, 사용할 수 없으면 여기서 끝낸다. 버튼을 잠그기 전에 확인한다.
        // TODO 9: 버튼을 잠근다.
        // TODO 9: try 안에서 서비스 로그인, 방 생성, NextScene()을 순서대로 실행한다.
        // TODO 9: 방 생성이 끝나면 방 코드를 로그로 확인한다.
        // TODO 9: catch에서 실패 원인을 로그로 남기고 버튼 잠금을 푼다.
        //         잡을 예외 종류와 순서는 SessionUI의 OnCreateButtonClicked()를 참고한다.

        if (!TryReadRoomName(out string roomName)) return;
        SetMakeRoomInteractable(false);
        try
        {
            await SignInAsync();
            _session = await MultiplayerService.Instance.JoinSessionByCodeAsync(roomName);
            NextScene();

        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"로그 실패 - {e.Message}");
            SetMakeRoomInteractable(true);
            
        }
    }
}
