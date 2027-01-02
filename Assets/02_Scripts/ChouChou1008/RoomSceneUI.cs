using System;
using TMPro;
using Unity.Netcode;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RoomSceneUI : MonoBehaviour
{
    private const string READY_KEY = "Ready"; // 플레이어 속성에서 준비 상태를 찾는 이름

    [SerializeField] private string _lobbySceneName;
    [SerializeField] private string _gameSceneName;

    [Header("방 정보")]
    [SerializeField] private TextMeshProUGUI _roomNameText;
    [SerializeField] private TextMeshProUGUI _roomCodeText;

    [Header("버튼 (준비와 시작은 같은 자리에 겹쳐 있다)")]
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _readyButton;
    [SerializeField] private Button _startButton;

    [Header("참가자 목록 (세 배열의 순서를 같게 맞춘다)")]
    [SerializeField] private GameObject[] _playerRows;
    [SerializeField] private TextMeshProUGUI[] _playerIdTexts;
    [SerializeField] private GameObject[] _playerReadyMarks;

    private ISession _session; // 지금 참가 중인 방
    private bool _isReturning; // 로비로 두 번 이동하는 것을 막는다

    private void OnEnable()
    {
        BindButtonEvents();
    }

    private void Start() => Init();

    private void OnDisable()
    {
        UnbindButtonEvents();
        UnbindSessionEvents();
    }

    private void BindButtonEvents()
    {
        _backButton.onClick.AddListener(OnBackButtonCheck);
        _readyButton.onClick.AddListener(OnReadyButtonCheck);
        _startButton.onClick.AddListener(OnStartButtonCheck);
    }

    private void UnbindButtonEvents()
    {
        _backButton.onClick.RemoveListener(OnBackButtonCheck);
        _readyButton.onClick.RemoveListener(OnReadyButtonCheck);
        _startButton.onClick.RemoveListener(OnStartButtonCheck);
    }

    private void BindSessionEvents()
    {
        _session.Changed += RefreshRoom;
        _session.RemovedFromSession += ReturnToLobby;
        _session.Deleted += ReturnToLobby;
    }

    private void UnbindSessionEvents()
    {
        if (_session == null) return;

        _session.Changed -= RefreshRoom;
        _session.RemovedFromSession -= ReturnToLobby;
        _session.Deleted -= ReturnToLobby;
    }

    // 참가 중인 방을 찾는다. 찾으면 true를 반환한다.
    private bool TryFindSession(out ISession session)
    {
        foreach (ISession joinedSession in MultiplayerService.Instance.Sessions.Values)
        {
            session = joinedSession;
            return true;
        }

        session = null;
        return false;
    }

    private void Init()
    {
        if (!TryFindSession(out _session))
        {
            Debug.LogWarning("참가 중인 방이 없습니다.");
            ReturnToLobby();
            return;
        }

        BindSessionEvents();
        RefreshRoom();
    }

    // 방 정보와 참가자 목록을 지금 상태로 다시 그린다.
    private void RefreshRoom()
    {
        ShowRoomInfo();
        ShowPlayerList();
    }

    private void ShowRoomInfo()
    {
        _roomNameText.text = _session.Name;
        _roomCodeText.text = _session.Code;

        _startButton.gameObject.SetActive(_session.IsHost);
        _readyButton.gameObject.SetActive(!_session.IsHost);
    }

    // 참가자 수만큼만 목록 칸을 보여준다.
    private void ShowPlayerList()
    {
        for (int i = 0; i < _playerRows.Length; i++)
        {
            bool hasPlayer = i < _session.Players.Count;
            _playerRows[i].SetActive(hasPlayer);

            if (hasPlayer)
            {
                SetPlayerRow(i, _session.Players[i]);
            }
        }
    }

    private void SetPlayerRow(int index, IReadOnlyPlayer player)
    {
        _playerIdTexts[index].text = player.Id;
        _playerReadyMarks[index].SetActive(IsReady(player));
    }

    // 플레이어가 준비했으면 true를 반환한다.
    private bool IsReady(IReadOnlyPlayer player)
    {
        return player.Properties.TryGetValue(READY_KEY, out PlayerProperty property)
               && property.Value == "true";
    }

    private async void OnReadyButtonCheck()
    {
        SetRoomInteractable(false);
        try
        {
            string nextValue = IsReady(_session.CurrentPlayer) ? "false" : "true";

            // Member: 같은 방 사람에게만 보인다
            _session.CurrentPlayer.SetProperty(
                READY_KEY,
                new PlayerProperty(nextValue, VisibilityPropertyOptions.Member));

            await _session.SaveCurrentPlayerDataAsync();
            RefreshRoom();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"준비 상태 변경 실패 - {e.Message}");
        }
        finally
        {
            SetRoomInteractable(true);
        }
    }

    // 방장을 뺀 참가자가 모두 준비했으면 true를 반환한다.
    private bool IsAllReady()
    {
        foreach (IReadOnlyPlayer player in _session.Players)
        {
            if (player.Id == _session.Host) continue; // 방장은 건너뛴다
            if (!IsReady(player)) return false;
        }

        return true;
    }

    private void OnStartButtonCheck()
    {
        if (!_session.IsHost) return;

        if (!IsAllReady())
        {
            Debug.LogWarning("아직 준비하지 않은 참가자가 있습니다.");
            return;
        }

        if (!NetworkManager.Singleton.IsServer)
        {
            Debug.LogWarning("서버가 아니어서 게임을 시작할 수 없습니다.");
            return;
        }

        SetRoomInteractable(false);

        SceneEventProgressStatus status = NetworkManager.Singleton.SceneManager.LoadScene(
            _gameSceneName,
            LoadSceneMode.Single);

        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogWarning($"게임 씬 이동 실패 - {status}");
            SetRoomInteractable(true);
        }
    }

    // 요청하는 동안 버튼을 잠가 중복 요청을 막는다.
    private void SetRoomInteractable(bool isInteractable)
    {
        _backButton.interactable = isInteractable;
        _readyButton.interactable = isInteractable;
        _startButton.interactable = isInteractable;
    }

    private void ReturnToLobby()
    {
        if (_isReturning) return;

        _isReturning = true;
        SceneManager.LoadScene(_lobbySceneName);
    }

    private async void OnBackButtonCheck()
    {
        SetRoomInteractable(false);
        try
        {
            await _session.LeaveAsync();
            ReturnToLobby();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"방 나가기 실패 - {e.Message}");
            SetRoomInteractable(true);
        }
    }
}