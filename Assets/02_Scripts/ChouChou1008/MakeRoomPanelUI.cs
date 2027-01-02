using System;
using System.Threading.Tasks;
using Firebase;
using TMPro;
using Unity.Netcode;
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
        SelectMemberCount(0);   // 2:2, 최대 4명
        SelectPrivate(false); 
        
    }

    private void BindButtonEvents()
    {
        _makeRoomButton.onClick.AddListener(OnCreateRoomButtonCheck);
        _battleMemberChoise[0].onClick.AddListener(OnTwoVsTwoButtonCheck);
        _battleMemberChoise[1].onClick.AddListener(OnThreeVsThreeButtonCheck);
        _battleMemberChoise[2].onClick.AddListener(OnFourVsFourButtonCheck);
        _privateRoom.onClick.AddListener(OnPrivateRoomButtonCheck);
        _publicRoom.onClick.AddListener(OnPublicRoomButtonCheck);
        
    }

    private void UnbindButtonEvents()
    {
        _makeRoomButton.onClick.RemoveListener(OnCreateRoomButtonCheck);
        _battleMemberChoise[0].onClick.RemoveListener(OnTwoVsTwoButtonCheck);
        _battleMemberChoise[1].onClick.RemoveListener(OnThreeVsThreeButtonCheck);
        _battleMemberChoise[2].onClick.RemoveListener(OnFourVsFourButtonCheck);
        _privateRoom.onClick.RemoveListener(OnPrivateRoomButtonCheck);
        _publicRoom.onClick.RemoveListener(OnPublicRoomButtonCheck);
        
    }

    private bool NextScene()
    {
        if (!NetworkManager.Singleton.IsServer)
        {
            Debug.LogWarning("서버가 아니어서 씬을 이동할 수 없습니다.");
            return false;
        }

        SceneEventProgressStatus status = NetworkManager.Singleton.SceneManager.LoadScene(
            _nextSceneName,
            LoadSceneMode.Single);
        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogWarning($"씬 이동 실패 - {status}");
            return false;
        }

        return true;
    }

    private void OnTwoVsTwoButtonCheck()
    {
        SelectMemberCount(0);
    }

    private void OnThreeVsThreeButtonCheck()
    {
        SelectMemberCount(1);
    }

    private void OnFourVsFourButtonCheck()
    {
        SelectMemberCount(2);
    }

    // 방의 최대 인원을 저장하고, 선택한 인원 버튼만 강조한다.
    private void SelectMemberCount(int buttonIndex)
    {
        for (int i = 0; i < _battleMemberChoise.Length; i++)
        {
            _battleMemberChoise[i].image.color = Color.white;
        }
        switch (buttonIndex)
        {
            case 0:
                _maxPlayerCount =  4;
                break;
            case 1:
                _maxPlayerCount =  6;
                break;
            case 2:
                _maxPlayerCount =  8;
                break;
        }
        _battleMemberChoise[buttonIndex].image.color = Color.chartreuse;
    }
    

    private void OnPublicRoomButtonCheck()
    {
        SelectPrivate(false);
    }

    private void OnPrivateRoomButtonCheck()
    {
        SelectPrivate(true);
    }

    // 공개 여부를 저장하고, 선택한 버튼만 강조한다.
    private void SelectPrivate(bool isPrivate)
    {
        _isPrivate = isPrivate;
        if (isPrivate)
        {
            _privateRoom.image.color = Color.green;
            _publicRoom.image.color = Color.white;
        }
        else
        {
            _publicRoom.image.color = Color.green;
            _privateRoom.image.color = Color.white;
        }
    }

    // 방 이름을 읽는다. 사용할 수 있는 이름이면 true를 반환한다.
    private bool TryReadRoomName(out string roomName)
    {

        roomName = _makeRoomName.text.Trim();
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
        SessionOptions options = new SessionOptions();
        options.Name = roomName;
        options.MaxPlayers = _maxPlayerCount;
        options.IsPrivate =  _isPrivate;
        
        IHostSession session = await MultiplayerService.Instance.CreateSessionAsync(options.WithRelayNetwork());
        return session;
    }

    // 방 만들기 전체 순서를 관리한다.
    private async void OnCreateRoomButtonCheck()
    {
        if (!TryReadRoomName(out string roomName)) return;
        SetMakeRoomInteractable(false);
        try
        {
            await SignInAsync();
            _session = await CreateSessionAsync(roomName);
            Debug.Log($"방 코드 : {_session.Code}");
            if (!NextScene())                                // 4번
            {
                await _session.LeaveAsync();
                _session = null;
                SetMakeRoomInteractable(true);
            }

        }
        catch (Exception e)
        {
            Debug.LogWarning($"로그 실패 - {e.Message}");
            SetMakeRoomInteractable(true);
            
        }
    }
}
