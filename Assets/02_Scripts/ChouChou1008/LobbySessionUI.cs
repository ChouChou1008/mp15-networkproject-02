using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LobbySessionUI : MonoBehaviour
{
    [Header("로비/온라인/방 만들기/방찾기")]
    [SerializeField] private GameObject _mainLobby;
    [SerializeField] private GameObject _onlinePanel;
    [SerializeField] private GameObject _makeRoomPanel;
    [SerializeField] private GameObject _joinRoomPanel;
    
    [Header("MainLobby")]
    [SerializeField] private Button _onlineButton;
    [SerializeField] private Button _settingButton;
    [SerializeField] private Button _quitButton;
    [SerializeField] private TextMeshProUGUI _playerName;

    [Header("Weapon")]
    [SerializeField] private Button[]  _weapons; //0.슈터 1.롤러 2.슬로셔
    
    [SerializeField] private Image _ShooterImage;
    [SerializeField] private Image _RollerImage;
    [SerializeField] private Image _SlosherImage;
    
    [Header("Settings")]
    [SerializeField] private GameObject _settingPanel;
    
    
    [Header("온라인")]
    [SerializeField] private Button _makeRoom;
    [SerializeField] private Button _joinRoom;
    [SerializeField] private TMP_InputField _inputField;
    [SerializeField] private Button _checkButton;
    [SerializeField] private Button _backButton;
    
    [SerializeField] private Image _onlineImage;
    [SerializeField] private Image _joinRoomImage;
    [SerializeField] private Image _inputImage;
    
    [Header("MakeRoomPanel")]
    [SerializeField] private Button _makeRoomButton;
    
    [Header("JoinRoomPanel")]
    [SerializeField] private Button _joinRoomButton;
    

    private void OnEnable()
    {
        BindButtonEvents();
    }

    private void OnDisable()
    {
        UnbindButtonEvents();
    }
    private void BindButtonEvents()
    {
        _onlineButton.onClick.AddListener(OnOnlineButtonCheck);
        _settingButton.onClick.AddListener(OnSettingButtonCheck);
        _quitButton.onClick.AddListener(OnQuitButtonCheck);
    }
    private void UnbindButtonEvents()
    {
        _onlineButton.onClick.RemoveListener(OnOnlineButtonCheck);
        _settingButton.onClick.RemoveListener(OnSettingButtonCheck);
        _quitButton.onClick.RemoveListener(OnQuitButtonCheck);
        
    }
    private void OnOnlineButtonCheck()
    {
    }
    private void OnSettingButtonCheck()
    {
    }
    private void OnQuitButtonCheck()
    {
    }

    
}
