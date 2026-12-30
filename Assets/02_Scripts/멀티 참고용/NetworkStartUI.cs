using System.Threading.Tasks;
using TMPro;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace MultiReference
{
    public class NetworkStartUI : MonoBehaviour
    {
        // 호스트를 뺀 최대 접속 인원
        private const int MAX_CONNECTIONS = 3;
        private const string CONNECTION_TYPE = "dtls"; // 접속방식 절대 틀리면 안됨
    
        [SerializeField] private Button _hoseBtn;
        [SerializeField] private Button _clientBtn;
        [SerializeField] private TMP_InputField _joinCodeInput;
        [SerializeField] private TextMeshProUGUI _joinCodeText;
    
        private UnityTransport _transport;
    

        private void OnEnable()
        {
            BingButtonEvents();
        }

        private void Start()
        {
            CacheComponents(); // Awake()에서 호출 x
            BindNetworkEvents();
        }

        private void OnDisable()
        {
            UnbingButtonEvents();
        }
        private void OnDestroy() => UnbindNetworkEvents();
    
    

        private void BingButtonEvents()
        {
            _hoseBtn.onClick.AddListener(OnHoseButtonClicked);
            _clientBtn.onClick.AddListener(OnClientButtonClicked);
        }

        private void UnbingButtonEvents()
        {
            _hoseBtn.onClick.RemoveListener(OnHoseButtonClicked);
            _clientBtn.onClick.RemoveListener(OnClientButtonClicked);
        }

        // A
        private async void OnHoseButtonClicked()
        {
          SetButtonsInteractable(false);

          try
          {
              await SignInAsync();
              string joinCode = await StartHostWithRelayAsync();
              _joinCodeText.text = $"join Code : {joinCode}";
              HideStartButton();
              Debug.Log($"NetworkStartUI : 호스트 시작, 조인코드 - [{joinCode}]");
          }
          catch (ServicesInitializationException e)
          { 
              Debug.LogError($"NetworkStartUI : 서브스 초기화 실패 - [{e.Message}]");
              SetButtonsInteractable(true);
          }
          catch (RequestFailedException e)
          {
              Debug.LogError($"NetworkStartUI : 호스트 시작 실패 - [{e.Message}]");
              SetButtonsInteractable(true);
          }
        }
        //NetworkManage.Singleton.StartHost & StartClient()가 bool 타입을 반환함
        //즉 Host & Client를 시작을 하면 true ,불러오기가 실패하면 false가 되는 구조

        // B
        private async void OnClientButtonClicked()
        {
            string joinCode = _joinCodeInput.text.Trim();
            if (string.IsNullOrEmpty(joinCode))
            {
                Debug.LogWarning("참가 코드를 입력해야 함");
                return;
            }
            SetButtonsInteractable(false);

            try
            {
                await SignInAsync();
                await StartClientWithRelayAsync(joinCode);
                _joinCodeText.text = $"join Code : {joinCode}";
                HideStartButton();
            }
            catch (ServicesInitializationException e)
            {
                Debug.LogError($"NetworkStartUI : 서비스 초기화 실패 - [{e.Message}]");
                SetButtonsInteractable(true);
            }
            catch (RelayServiceException e)
            {
                Debug.LogError($"NetworkStartUI : 참가 실패 - [{e.Message}]");
                SetButtonsInteractable(true);
            }
            catch (RequestFailedException e)
            {
                Debug.LogError($"NetworkStartUI : 클라이언트 시작 실패 - [{e.Message}]");
                SetButtonsInteractable(true);
            }
        }

        private async Task<string> StartHostWithRelayAsync()
        {
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MAX_CONNECTIONS);
            string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
        
        
            _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, CONNECTION_TYPE));
            NetworkManager.Singleton.StartHost();
            return joinCode;
        }

        private async Task StartClientWithRelayAsync(string joinCode)
        {
            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(joinCode);
            _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, CONNECTION_TYPE));
            NetworkManager.Singleton.StartClient();
        }

        private async Task SignInAsync() // 비동기
        {
            // 만약 유니티 상태가 초기화 상태가 아닌 상태이면
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync(); // 아닌 상태이면 초기화를 해!!
            } // 완료할 때까지 대기

            // 로그인이 안될들 때 
            if (!AuthenticationService.Instance.IsSignedIn)
            {
                // 로그인이 안될어 있을 때 -> 일단 익명으로 시도하자? 
                // 시도될 때까지 대기한다?
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
                Debug.Log($"NetworkStartUI : 로그인 완료 -[PlayerId :" +
                          $" {AuthenticationService.Instance.PlayerId} ");
            }
        }

        private void CacheComponents()
        {
            _transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        }
        private void HideStartButton()
        {
            _hoseBtn.gameObject.SetActive(false);
            _clientBtn.gameObject.SetActive(false);
        }

        private void SetButtonsInteractable(bool isInteractable)
        {
            _hoseBtn.interactable = isInteractable;
            _clientBtn.interactable = isInteractable;
        }
    
        private void BindNetworkEvents()
        {
            NetworkManager.Singleton.OnConnectionEvent += HandleConnectionEvent;
        }

        private void UnbindNetworkEvents()
        {
            if (NetworkManager.Singleton == null) return; // 네트워크가 먼저 파괴되면 안되기 때문에
            NetworkManager.Singleton.OnConnectionEvent -= HandleConnectionEvent;
        }

    
        //어떤 클라이언트를 알기 위해서 eventData.ClientId로 접근해서 해당 클라이언트 확인
        private void HandleConnectionEvent(NetworkManager networkManager,
            ConnectionEventData eventData) 
        {
            Debug.Log($"NetworkStartUI: 접속 - {eventData.EventType} , 클라이언트: {eventData.ClientId} , LocalClientID :" +
                      $"{NetworkManager.Singleton.LocalClientId}");
        
        }
    }
}
