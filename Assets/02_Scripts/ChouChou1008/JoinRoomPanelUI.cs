using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

public class JoinRoomPanelUI : MonoBehaviour
{
    [Header("JoinRoomPanel")]
    [SerializeField] private Button _refreshButton;

    [Header("방 목록 (세 배열의 순서를 같게 맞춘다)")]
    [SerializeField] private Button[] _roomButtons;
    [SerializeField] private TextMeshProUGUI[] _roomNameTexts;
    [SerializeField] private TextMeshProUGUI[] _memberTexts;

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
        // TODO 2: 아직 조회한 방이 없으므로 목록 칸을 모두 숨긴다.
        foreach (var button in _roomButtons)
        {
            button.gameObject.SetActive(false);
        }
    }

    private void BindButtonEvents()
    {
        // TODO 1: 새로고침 버튼을 등록한다. 방 버튼은 방마다 ID가 달라 SetRoomRow()에서 등록한다.
        _refreshButton.onClick.AddListener(OnRefreshButtonCheck);
        
    }

    private void UnbindButtonEvents()
    {
        // TODO 1: 새로고침 버튼을 해제한다.
        _refreshButton.onClick.RemoveListener(OnRefreshButtonCheck);
    }

    // 요청하는 동안 버튼을 잠가 중복 요청을 막는다.
    private void SetJoinRoomInteractable(bool isInteractable)
    {
        // TODO 3: 새로고침 버튼과 모든 방 버튼의 interactable을 바꾼다.
        _refreshButton.interactable = isInteractable;
        foreach (var button in _roomButtons)
        {
            button.interactable = isInteractable;
        }
    }

    // Unity 서비스 로그인. 이미 로그인했다면 아무 일도 하지 않아야 한다.
    private async Task SignInAsync()
    {
        // TODO 4: MakeRoomPanelUI의 SignInAsync()와 같은 순서로 작성한다.
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    // 참가할 수 있는 방 목록을 서버에서 가져온다.
    private async Task<IList<ISessionInfo>> QueryRoomsAsync()
    {
        // TODO 5: QuerySessionsOptions를 만들고, 가져올 개수를 목록 칸 수에 맞춘다.
        // TODO 5: 잠긴 방은 제외하는 조건을 넣는다. SessionUI의 QuerySessionAsync()를 참고한다.
        // TODO 5: MultiplayerService에 조회를 요청하고 기다린 뒤, 결과의 방 목록을 반환한다.
        // 아래 줄은 컴파일을 위한 임시 코드이므로 구현할 때 바꾼다.
        QuerySessionsOptions options = new QuerySessionsOptions();
        options.Count = _roomButtons.Length;   // 칸 수만큼만 가져온다
        options.FilterOptions = new List<FilterOption>
        {
            // 잠기지 않은 방만
            new FilterOption(FilterField.IsLocked, "false", FilterOperation.Equal)
        };

        QuerySessionsResults results =
            await MultiplayerService.Instance.QuerySessionsAsync(options);
        return results.Sessions;
    }

    // 가져온 방의 수만큼만 목록 칸을 보여준다.
    private void ShowRoomList(IList<ISessionInfo> rooms)
    {
        // TODO 6: 목록 칸을 반복하며, 방이 있는 칸은 켜고 SetRoomRow()로 채운다. 나머지는 끈다.
        for (int i = 0; i < _roomButtons.Length; i++)
        {
            bool hasRoom = i < rooms.Count;
            _roomButtons[i].gameObject.SetActive(hasRoom);

            if (hasRoom)
            {
                SetRoomRow(i, rooms[i]);
            }
        }
    }

    // 목록 한 칸에 방 이름과 인원을 표시하고, 클릭하면 그 방에 참가하게 한다.
    private void SetRoomRow(int index, ISessionInfo room)
    {
        // TODO 7: 방 이름과 "현재 인원/최대 인원"을 표시한다. 현재 인원은 최대 인원과 빈자리로 계산한다.
        // TODO 7: 버튼에 남아 있는 이전 방의 클릭 이벤트를 지우고, 이 방의 ID로 참가하도록 등록한다.
        //         지우지 않으면 새로고침할 때마다 이벤트가 쌓인다.
        int currentPlayers = room.MaxPlayers - room.AvailableSlots;

        _roomNameTexts[index].text = room.Name;
        _memberTexts[index].text = $"{currentPlayers}/{room.MaxPlayers}";

        string roomId = room.Id;
        _roomButtons[index].onClick.RemoveAllListeners();
        _roomButtons[index].onClick.AddListener(() => OnRoomButtonCheck(roomId));
    }

    private async void OnRefreshButtonCheck()
    {
        // TODO 8: 버튼을 잠그고, try 안에서 서비스 로그인, 방 조회, 목록 표시를 순서대로 실행한다.
        // TODO 8: catch에서 실패 원인을 로그로 남긴다. 성공과 실패 모두 마지막에 버튼 잠금을 푼다.
        SetJoinRoomInteractable(false);
        try
        {
            await SignInAsync();
            IList<ISessionInfo> rooms = await QueryRoomsAsync();
            ShowRoomList(rooms);
            Debug.Log($"조회한 방: {rooms.Count}개");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"방 목록 조회 실패 - {e.Message}");
        }
        finally
        {
            SetJoinRoomInteractable(true);
        }
    }

    private async void OnRoomButtonCheck(string roomId)
    {
        // TODO 9: 버튼을 잠그고, try 안에서 MultiplayerService에 방 ID로 참가를 요청한 뒤 기다린다.
        // TODO 9: catch에서 실패 원인을 로그로 남기고 버튼 잠금을 푼다.
        // 참가하면 NetworkManager가 방장이 있는 씬으로 옮겨 주므로 직접 씬을 바꾸지 않는다.
        SetJoinRoomInteractable(false);
        try
        {
            ISession session =
                await MultiplayerService.Instance.JoinSessionByIdAsync(roomId);
            Debug.Log($"방 참가 성공: {session.Name}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"방 참가 실패 - {e.Message}");
            SetJoinRoomInteractable(true);
        }
    }
}
