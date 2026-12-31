using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using Unity.Services.Multiplayer;
using UnityEngine.UI;
using Firebase.Auth;
using Firebase;

namespace MultiReference
{
public class RoomPanel : MonoBehaviour
{
    [SerializeField] private string _nameKey = "name";
    [SerializeField] private string _readyKey = "ready";
    [SerializeField] private string _readyTrue = "true";
    [SerializeField] private string _readyFalse = "false";
    
   [SerializeField] private int _minPlayers;
   [SerializeField] private int _idLength; 
   
   [SerializeField] private GameObject _roomPanel;
   [SerializeField] private GameStarter _gameStarter;
   [SerializeField] private TextMeshProUGUI _roomNameText;
   [SerializeField] private TextMeshProUGUI _roomCodeText;
   
   [SerializeField] private Button _startButton;
   [SerializeField] private Button _leaveButton;
   
   
   [Header("Player List")]
   [SerializeField] private GameObject[] _playerRows;
   [SerializeField] private TextMeshProUGUI[] _playerIdText;
   [SerializeField] private Button[] _readyButtons;
   [SerializeField] private TextMeshProUGUI[] _readyTexts;
   
   private ISession _session;
   private bool _isSaving;
   private bool _isStarting;

   // 로그인한 유저의 이름;
   private string MyName => FirebaseAuth.DefaultInstance.CurrentUser.DisplayName;

   public event Action OnLeft;
   
   private void OnEnable() =>BindButtonEvents();
   private void OnDisable() =>UnbindButtonEvents();
   private void OnDestroy() =>UnbindSessionEvents();
   

   public void Open(ISession session)
   {
     _session = session;   
     _isSaving = false;
     _isStarting = false;
     _roomPanel.SetActive(true);
     BindSessionEvents();
     ShowRoom();
     SaveMyName();
   }

   private void BindButtonEvents()
   {
       _startButton.onClick.AddListener(OnStartButtonClicked);
       _leaveButton.onClick.AddListener(OnLeaveButtonClicked);
       foreach (Button button in _readyButtons )
       {
           button.onClick.AddListener(OnReadyButtonClicked);
       }
   }

   private void UnbindButtonEvents()
   {
       _startButton.onClick.RemoveListener(OnStartButtonClicked);
       _leaveButton.onClick.RemoveListener(OnLeaveButtonClicked);
       foreach (Button button in _readyButtons )
       {
           button.onClick.RemoveListener(OnReadyButtonClicked);
       }
   }

   private void BindSessionEvents()
   {
       _session.Changed += HandleSessionChanged;
   }

   private void UnbindSessionEvents()
   {
       if (_session == null) return;
       _session.Changed -= HandleSessionChanged;
   }

   private void HandleSessionChanged()
   {
       if (_session.State != SessionState.Connected)
       {
           CloseRoom();
           return;
       }
       ShowRoom();
   }

   // 호스트에서 하는 일
   private async void OnStartButtonClicked()
   {
       //if(게임을 시작할 수 있는 상태가 아니라면 ) return; 대표적으로 다 ready가 아닐때, 내가 호스트가 아닐 때
       if(!CanStartGame()) return;
       _isStarting = true;
       ShowRoom();
       
       try
       {
           // 세션 잠금(완료될때까지 기다림)
           await LockSessionAsync();
           _gameStarter.GameStart();
       }
       catch(SessionException e)
       {
           // 로그
           Debug.LogError($"RoomPanel : 방 잠금 실패 - {e.Error} / {e.Message}");
           _isStarting = false;
           if(_session != null) ShowRoom();
       }
       
   }

   private async void OnReadyButtonClicked()
   {
       _isSaving = true;
       ShowRoom();
       
       try
       {
           string value = IsReady(_session.CurrentPlayer) ? _readyFalse : _readyTrue;
           PlayerProperty property = new(value, VisibilityPropertyOptions.Member);
           _session.CurrentPlayer.SetProperty(_readyKey, property);
           //VisibilityPropertyOptions: 는 Member끼리 보일 것이냐 아니면 Public을 전부다 보이게 할 것이냐


           await _session.SaveCurrentPlayerDataAsync();
           //playerProperty로 레디 상태 전달 (완료될때까지 기다림)
       }
       catch (SessionException e)
       {
           // 실패했을 때 그냥 로그
           Debug.LogError($"RoomPanel : 준비 상태 저장 실패 - {e.Error} / {e.Message}");
       }
       
       _isSaving = false;
       if(_session != null) ShowRoom();
   }

   // 방에서 나가기 버튼을 클릭한 순간  나머지 버튼을 다 잠금을 해야함!
   private async void OnLeaveButtonClicked()
   {
       try
       {
           //나가기 요청 (대기)
           // - 클라이언트
           // - 호스트가 나갈 때 방이 터져야 한다면?
           
           await LeaveSessionAsync();
           Debug.Log("RoomPanel : 방에서 나감");
           CloseRoom();
       }
       catch (SessionException e)
       {
           Debug.Log($"RoomPanel : 방 나가기 실패 - {e.Error} / {e.Message}");
       }
   }

   // 방나가기 할 때 호스트 / 클라이언트 작동 방식
   private async Task LeaveSessionAsync()
   {
       if (_session.IsHost) //호스트인 경우
       {
           await _session.AsHost().DeleteAsync();
           return;
       }
       await _session.LeaveAsync(); //클라이언트라면 이것만 있으면됨!!
   }

   // 게임 시작도중에 방 참가하기 방지
   private async Task LockSessionAsync()
   {
       IHostSession host = _session.AsHost();
       host.IsLocked = true;
       await host.SavePropertiesAsync(); 
       Debug.Log("RoomPanel : 방 잠금");
   }

   private async Task UnlockSessionAsync()
   {
       if (_session == null || !_session.IsHost || !_session.IsLocked) return;
       IHostSession host = _session.AsHost();
       host.IsLocked = false;
       await host.SavePropertiesAsync(); 
       Debug.Log("RoomPanel : 방 장금 해제");
   }
   
   
   
   public void ShowRoom()
   {
       _roomNameText.text = $"RoomName : {_session.Name}";
       _roomCodeText.text = $"RoomCode : {_session.Code}";

       ShowPlayers();
       ShowstartButton();
       // 플레이어 리스 최신화. -> 한명이 플레이어가 ready 또는 방탈출 등 
       // 모든 행동들을 다 최신화할 필요하가 있음.
   }

   private void ShowPlayers()
   {
       IReadOnlyList<IReadOnlyPlayer> players = _session.Players;

       for (int i = 0; i < _playerRows.Length; i++)
       {
           bool hasPlayer = i < players.Count;
           _playerRows[i].SetActive(hasPlayer);
           if(!hasPlayer) continue;
       
           SetPlayerRow(i, players[i]);
           
       }
   }

   private void ShowstartButton()
   {
       _startButton.gameObject.SetActive(_session.IsHost);
       _startButton.interactable = CanStartGame();
   }

   private void CloseRoom()
   {
       if (_session == null) return;
       
       UnbindSessionEvents();
       _session = null;
       _roomPanel.SetActive(false);
       OnLeft?.Invoke();
   }

   private void SetPlayerRow(int index, IReadOnlyPlayer player)
   {
       string host = player.Id == _session.Host ? "(Host)" : ""; //호스트이면 호스트로 표기
       _playerIdText[index].text =$"{ResolvePlayerName(player)} - {host}";   //<=$"{player.Id.Substring(0,_idLength)}){host}";
       _readyTexts[index].text = IsReady(player) ? "Ready" : "Not Ready";
       // Id를 일정길이만큼 유지
       //_readyTexts[index].text = ""

       bool isMine = player.Id == _session.CurrentPlayer.Id;
       _readyButtons[index].interactable = isMine && !_isSaving && !_isStarting;

   }

   private bool IsReady(IReadOnlyPlayer player)
   {
       if (!player.Properties.TryGetValue(_readyKey, out PlayerProperty property)) return false; 
       return property.Value == _readyTrue;
   }

   private bool CanStartGame()
   {
       //호스트일것, 시작상태가 이닐것
       if(!_session.IsHost || _isStarting || _isSaving) return false;
       return AreAllPlayersReady();
   }
   private bool AreAllPlayersReady()
   {
       // 플레이어 정보값을 받아오는
       IReadOnlyList<IReadOnlyPlayer> players = _session.Players;
       if(players.Count < _minPlayers) return false;

       foreach (IReadOnlyPlayer player in players )
       {
           if(!IsReady(player)) return false;
       }
       
       return true;
   }

   private async void SaveMyName()
   {
       _isSaving = true;
       ShowRoom();
       try
       {
           PlayerProperty nameProperty = new(ResolveMyName(),VisibilityPropertyOptions.Member);
           PlayerProperty readProperty = new(_readyFalse, VisibilityPropertyOptions.Member);
           _session.CurrentPlayer.SetProperty(_nameKey,nameProperty);
           _session.CurrentPlayer.SetProperty(_readyKey,readProperty);
           await _session.SaveCurrentPlayerDataAsync();
           
           
           Debug.Log($"RoomPanel : 이름 저장 - {nameProperty.Value}");
           await UnlockSessionAsync();
       }
       catch (SessionException e)
       {
           Debug.LogError($"RoomPanel : 이름 저장 실패 - {e.Error} / {e.Message}");
       }
       _isSaving = false;
       if(_session != null) ShowRoom();
       
   }

   private string ResolveMyName()
   {
       FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
       return user == null? "" : user.DisplayName;
   }

   private string ResolvePlayerName(IReadOnlyPlayer player) // 다른 Client의 이름을 보여주는
   {
       string shortId = player.Id.Substring(0,_idLength);

       if (!player.Properties.TryGetValue(_nameKey, out PlayerProperty property))
       {
           return shortId;
       }
       return string.IsNullOrEmpty(property.Value) ?shortId : property.Value;
   }
}


}