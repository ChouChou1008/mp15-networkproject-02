using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using TMPro;
using Unity.Netcode;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine.UI;

public class SessionUI : MonoBehaviour
{
   [SerializeField] private int _maxPlayerCount;
   [SerializeField] private int _listSize;
   
   [SerializeField] private GameObject _sessionPanel;
   [SerializeField] private TMP_InputField _roomNameInput;
   [SerializeField] private TMP_InputField _joinCodeInput;
   [SerializeField] private Button _createButton;
   [SerializeField] private Button _refreshButton;
   [SerializeField] private Button _joinButton;
   //[SerializeField]private TextMeshProUGUI _roomCodeText;
   [SerializeField] private RoomPanel _roomPanel;
   
   [SerializeField] private Button[] _sessionButtons;
   
   private TextMeshProUGUI[] _sessionButtonTexts;

   private ISession _session;
   private void Awake() => CacheComponents();

   private void OnEnable()
   {
      BindButtonEvents();
      BindRoomPanelEvents();
   }

   private void Start()
   {
      BindNetworkEvents();
      RestoreRoom();
   }

   private void OnDisable()
   {
      UnBindButtonEvents();
      UnbindSessionEvents();
   }

   private void OnDestroy() => UnBindNetworkEvents();


   private void BindButtonEvents()
   {
      _createButton.onClick.AddListener(OnCreateButtonClicked);
      _refreshButton.onClick.AddListener(OnRefreshButtonClicked);
      _joinButton.onClick.AddListener(OnJoinButtonClicked);
   }

   private void UnBindButtonEvents()
   {
      _createButton.onClick.RemoveListener(OnCreateButtonClicked);
      _refreshButton.onClick.RemoveListener(OnRefreshButtonClicked);
      _joinButton.onClick.RemoveListener(OnJoinButtonClicked);
   }

   private void BindRoomPanelEvents()
   {
      _roomPanel.OnLeft += HandleRoomLeft;
   }

   private void UnbindSessionEvents()
   {
      _roomPanel.OnLeft -= HandleRoomLeft;
   }

   private void BindNetworkEvents()
   {
      NetworkManager.Singleton.OnConnectionEvent += HandleConnectionEvent;
   }

   private void UnBindNetworkEvents()
   {
      if (NetworkManager.Singleton == null) return;
      NetworkManager.Singleton.OnConnectionEvent -= HandleConnectionEvent;
   }

   private async void OnCreateButtonClicked()
   {
      if (!TryReadRoomName(out string roomName)) return;
      
      SetButtionInteractable(false);
      try
      {
         await SignInAsync();
         _session = await CreateSessionAsync(roomName);
         HideSessionPanel();
         ShowRoomPanel();
         // 로그인이 완료된 상황이라면
         // 룸 생성.

      }
      catch (ServicesInitializationException e)  //유니티 서비스
      {
         Debug.LogError($"Session UI: 서비스 초기화 실패- {e.Message}");
         SetButtionInteractable(true);
      }
      catch (SessionException e) //세션
      {
         Debug.LogError($"Session UI: 방 생성 실패 -{e.Error} / {e.Message}");
         SetButtionInteractable(true);
      }
      catch (RequestFailedException e) //응답
      {
         Debug.LogError($"Session UI: 로그인 실패 - {e.Message}");
         SetButtionInteractable(true);
      }
   }

   private async Task<ISession> CreateSessionAsync(string roomName)
   {
      SessionOptions options = new();
      options.Name = roomName;
      options.MaxPlayers = _maxPlayerCount;
      
      IHostSession session = await MultiplayerService.Instance.CreateSessionAsync(options.WithRelayNetwork()); 
      
      return session;
   }

   private async Task<IList<ISessionInfo>> QuerySessionAsync()
   {
      QuerySessionsOptions options = new();
      options.Count = _listSize;
      
      // 게임이 시작한 방을 refresh를 통해서 검색하지 못하게
      //FilterField.IsLocked와 "false" 같으면
      FilterOption filter = new(FilterField.IsLocked,"false",FilterOperation.Equal);
      options.FilterOptions.Add(filter);
      
      QuerySessionsResults results = await MultiplayerService.Instance.
         QuerySessionsAsync(options);
      return results.Sessions;
   }


   private async void OnRefreshButtonClicked()
   {
      SetButtionInteractable(false);

      try
      {
         await SignInAsync();
         IList<ISessionInfo> sessions = await QuerySessionAsync();
         ShowSessionList(sessions);
         

      }
      catch (ServicesInitializationException e) 
      {
         Debug.LogError($"Session UI: 서비스 초기화 실패- {e.Message}");
      }
      catch (SessionException e) //세션
      {
         Debug.LogError($"Session UI: 방 목록 조회 실패 -{e.Error} / {e.Message}");
      }
      catch (RequestFailedException e) 
      {
         Debug.LogError($"Session UI: 로그인 실패 - {e.Message}");
      }
      
      SetButtionInteractable(true);
   }

   private async void OnJoinButtonClicked()
   {
      if (!TryReadRoomCode(out string roomCode)) return;
      
      SetButtionInteractable(false);
      try
      {
         await SignInAsync();
         _session = await MultiplayerService.Instance.JoinSessionByCodeAsync(roomCode);
         ShowRoomPanel();
         HideSessionPanel();
         
         // 조인 시도
      }
      catch (ServicesInitializationException e)
      {
         Debug.LogError($"SessionUI : 서비스 초기화 실패 - {e.Message}");
         SetButtionInteractable(true);
      }
      catch (SessionException e)
      {
         Debug.LogError($"SessionUI : 방 참가 실패 -{e.Error} / {e.Message}");
         SetButtionInteractable(true);
      }
      catch ( RequestFailedException e)
      {
         Debug.LogError($"SessionUI : 로그인 실패 - {e.Message}");
         SetButtionInteractable(true);
      }
   }

   private void HandleConnectionEvent(NetworkManager networkManager, ConnectionEventData eventData)
   {
      Debug.Log($"SessionUI: {eventData.EventType}, 클라이언트: {eventData.ClientId}");
   }

   private bool TryReadRoomName(out string roomName)
   {
      roomName = _roomNameInput.text.Trim(); // Trim() 공백없이

      if (!string.IsNullOrEmpty(roomName)) return true;

      Debug.LogWarning("SessionUI : 방 이름을 입력하세요");// 혹은 UI 띄워서 알려주거나
      return false;
      
   }

   private void ShowSessionList(IList<ISessionInfo> sessions)
   {
      for (int i = 0; i < _sessionButtons.Length; i++)
      {
         bool hasSession = i < sessions.Count;
         _sessionButtons[i].gameObject.SetActive(hasSession);
         if (!hasSession) continue;
         
         
         SetSessionButton(i,sessions[i]);
         // 정보 넣어주기
         
      }
   }

   private void SetSessionButton(int index, ISessionInfo info)
   {
      int playerCont = info.MaxPlayers - info.AvailableSlots;
      _sessionButtonTexts[index].text = $"{info.Name} - ({playerCont} / {info.MaxPlayers})";

      string sessionId = info.Id;
      _sessionButtons[index].onClick.RemoveAllListeners();
      
      // 섹션 Id Add추가해서 입장하기
      _sessionButtons[index].onClick.AddListener(()=> OnSessionButtonClicked(sessionId));
      
   }

   private async void OnSessionButtonClicked(string sessionId)
   {
      SetButtionInteractable(false);
      try
      {
         _session = await MultiplayerService.Instance.JoinSessionByIdAsync(sessionId);
         ShowRoomPanel();
         HideSessionPanel();
      }
      catch (SessionException e)
      {
         Debug.Log($"SessionUI : 방 참가 실패 - {e.Error} / {e.Message}");
         SetButtionInteractable(true);
      }

    
   }



   private bool TryReadRoomCode(out string roomCode)
   {
      roomCode = _joinCodeInput.text.Trim();
      if (!string.IsNullOrEmpty(roomCode)) return true;
         
      Debug.LogWarning("SessionUI : 방 코드를 입력하세요");
      return false;
   }

   private async Task SignInAsync()
   {
      if (UnityServices.State != ServicesInitializationState.Initialized)
      {
         await UnityServices.InitializeAsync();
      }

      if (!AuthenticationService.Instance.IsSignedIn)
      {
         await AuthenticationService.Instance.SignInAnonymouslyAsync();
         Debug.Log($"SessionUI: 로그인 완료, PlayedId: {AuthenticationService.Instance.PlayerId}");
      }
   }
   // 버튼 잠금
   private void SetButtionInteractable(bool isInteractable)
   {
      _createButton.interactable = isInteractable;
      _refreshButton.interactable = isInteractable;
      _joinButton.interactable = isInteractable;

      for (int i = 0; i < _sessionButtons.Length; i++)
      {
         _sessionButtons[i].interactable = isInteractable;
      }
   } 
   
   private void HideSessionPanel()
   {
      SetButtionInteractable(true);
      _sessionPanel.SetActive(false);     
   }
   
   private void ShowRoomPanel()
   {
      //_roomCodeText.text = $"Room Code: {_session.Code}";
      _roomPanel.Open(_session);
   }
   

   private void CacheComponents()
   {
      _sessionButtonTexts = new TextMeshProUGUI[_sessionButtons.Length];

      for (int i = 0; i < _sessionButtons.Length; i++)
      {
         _sessionButtonTexts[i] = _sessionButtons[i].GetComponentInChildren<TextMeshProUGUI>();
      }
   }

   private void HandleRoomLeft()
   {
      _session = null;
      _sessionPanel.SetActive(true);
   }

   private void RestoreRoom()
   {
      // 연결이 없으면 복원할 방도 없음 (첫 진입 시엔 서비스 초기화 전이라 MultiplayerService.Instance가 null)
      if (!NetworkManager.Singleton.IsListening) return;

      _session = MultiplayerService.Instance.Sessions.Values.FirstOrDefault();
      if (_session == null) return;

      HideSessionPanel();
      ShowRoomPanel();
   }
}
