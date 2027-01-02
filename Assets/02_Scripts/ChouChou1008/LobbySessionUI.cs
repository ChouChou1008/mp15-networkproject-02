using System;
using Firebase;
using Firebase.Auth;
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
    [SerializeField] private Button _makeRoomSetting;
    [SerializeField] private Button _joinRoom;
    [SerializeField] private TMP_InputField _inputField;
    [SerializeField] private Button _checkButton;
    [SerializeField] private Button _backButton;
    
    [SerializeField] private Image[] _weaponsImage;
    
    [Header("방 패널의 뒤로 가기")]
    [SerializeField] private Button _makeRoomPanelBack;
    [SerializeField] private Button _joinRoomPanelBack;

    private int _currentWeaponIndex; // 지금 선택된 무기 번호 (_weapons 배열과 같은 순서)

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
        MainLobbySetPlayingName();
        SelectWeapon(0);
    }

    private void BindButtonEvents()
    {
        _onlineButton.onClick.AddListener(OnOnlineButtonCheck);
        //_settingButton.onClick.AddListener(OnSettingButtonCheck);
        _quitButton.onClick.AddListener(OnQuitButtonCheck);
        
        _makeRoomSetting.onClick.AddListener(OnMakeRoomButtonCheck);
        _joinRoom.onClick.AddListener(OnJoinRoomButtonCheck);
        _backButton.onClick.AddListener(OnOnlineBackButtonCheck);
        
        
        // 무기
        _weapons[0].onClick.AddListener(OnShooterButtonCheck);
        _weapons[1].onClick.AddListener(OnRollerButtonCheck);
        _weapons[2].onClick.AddListener(OnSlosherButtonCheck);
        
        _makeRoomPanelBack.onClick.AddListener(OnRoomBackButtonCheck);
        // TODO: 방 찾기의 뒤로 가기 버튼(_joinRoomPanelBack)도 같은 메서드로 등록한다.
        _joinRoomPanelBack.onClick.AddListener(OnRoomBackButtonCheck);
    }
    private void UnbindButtonEvents()
    {
        _onlineButton.onClick.RemoveListener(OnOnlineButtonCheck);
        //_settingButton.onClick.RemoveListener(OnSettingButtonCheck);
        _quitButton.onClick.RemoveListener(OnQuitButtonCheck);
        
        _makeRoomSetting.onClick.RemoveListener(OnMakeRoomButtonCheck);
        _joinRoom.onClick.RemoveListener(OnJoinRoomButtonCheck);
        _backButton.onClick.RemoveListener(OnOnlineBackButtonCheck);
        
        
        _weapons[0].onClick.RemoveListener(OnShooterButtonCheck);
        _weapons[1].onClick.RemoveListener(OnRollerButtonCheck);
        _weapons[2].onClick.RemoveListener(OnSlosherButtonCheck);
        
        _makeRoomPanelBack.onClick.RemoveListener(OnRoomBackButtonCheck);
        _joinRoomPanelBack.onClick.RemoveListener(OnRoomBackButtonCheck);
        // TODO: 방 찾기의 뒤로 가기 버튼(_joinRoomPanelBack)도 해제한다.
    }

    // 로비의 패널 중 하나만 보이게 하는 공통 메서드
    private void ShowPanel(GameObject targetPanel)
    {
        _mainLobby.SetActive(false);
        _onlinePanel.SetActive(false);
        _makeRoomPanel.SetActive(false);
        _joinRoomPanel.SetActive(false);
        targetPanel.SetActive(true);
    }

    private void OnOnlineButtonCheck()
    {
        ShowPanel(_onlinePanel);
    }
    
    private void OnQuitButtonCheck()
    {
        Application.Quit();
    }

    private void OnMakeRoomButtonCheck()
    {
       ShowPanel(_makeRoomPanel);
    }

    private void OnJoinRoomButtonCheck()
    {
        ShowPanel(_joinRoomPanel);
    }

    private void OnOnlineBackButtonCheck()
    {
        ShowPanel(_mainLobby);
    }
    

    // 방 만들기와 방 찾기 패널의 뒤로 가기 버튼이 함께 사용한다.
    private void OnRoomBackButtonCheck()
    {
       ShowPanel(_onlinePanel);
    }

    private void OnShooterButtonCheck()
    {
        SelectWeapon(0);
        ShowImage(0);
    }

    private void OnRollerButtonCheck()
    {
        SelectWeapon(1);
        ShowImage(1);
    }

    private void OnSlosherButtonCheck()
    {
        SelectWeapon(2);
        ShowImage(2);
    }

    private void ShowImage(int imageIndex)
    {
        for (int i = 0; i < _weaponsImage.Length; i++)
        {
            if(imageIndex == i) _weaponsImage[imageIndex].enabled = true;
            else _weaponsImage[i].enabled = false;
        }
    }

    private void SelectWeapon(int weaponIndex)
    {
        WeaponChange( _currentWeaponIndex,weaponIndex);
        ShowImage(weaponIndex);
        _currentWeaponIndex = weaponIndex;
    }

    private void WeaponChange(int currentnum, int number) //무기 교체 버튼 클릭시
    {
        _weapons[currentnum].image.color = Color.white;
        _weapons[number].enabled = true;
        _weapons[number].image.color = Color.chartreuse;
    }

    private  void MainLobbySetPlayingName()
    {
            FirebaseUser user =  FirebaseAuth.DefaultInstance.CurrentUser;
            if (user == null)
            {
                _playerName.text = $"플레이어 정보가 없음!!";
                return;
            }
        
            string name = user.DisplayName;
            if(name == " ") Debug.Log("이름이 빈 문자열");
      
            _playerName.text = string.IsNullOrWhiteSpace(user.DisplayName)
                ? user.Email
                : user.DisplayName;
    }
    
    
}
