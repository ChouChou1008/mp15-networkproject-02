using System;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Firebase;
using Firebase.Auth;
using UnityEditor.Build.Content;
using UnityEngine.SceneManagement;


public class LoginUI : MonoBehaviour
{
    [SerializeField] private string _nextSceneName;

    [SerializeField] private GameObject _loginPanel;
    [SerializeField] private TMP_InputField _emailText;
    [SerializeField] private TMP_InputField _passwordText;
    [SerializeField] private TMP_InputField _nameInput;
    [SerializeField] private Button _loginButton;
    [SerializeField] private Button _siginUpButton;
    [SerializeField] private TextMeshProUGUI _statusText;
    
    [SerializeField] private GameObject _signedPanel;
    [SerializeField] private TextMeshProUGUI _signedInText;
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _logOutButton;
    
    [SerializeField] private GameObject _verifyPanel;
    [SerializeField] private TextMeshProUGUI _verifyText;
    [SerializeField] private Button _checkButton;
    [SerializeField] private Button _resendButton;
    [SerializeField] private Button _verifyLogOutButton;
    
    private FirebaseAuth _auth;

    private void OnEnable() => BindButtonEvents();
    

    private async void Start()
    {
        await InitFirebaseAsync(); //완료될때까지 Start()에서 대기
    }
    private void OnDisable() => UnbindButtonEvents();

    private void OnDestroy()
    {
        UnbindAuthEvents();
    }

    private void BindButtonEvents()
    {
        _siginUpButton.onClick.AddListener(OnSignUpButtonClicked);
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
        _logOutButton.onClick.AddListener(OnLogOutButtonClicked);
        _checkButton.onClick.AddListener(OnCheckButtonClicked);
        _resendButton.onClick.AddListener(OnResendButtonClicked);
        _verifyLogOutButton.onClick.AddListener(OnLogOutButtonClicked);
        _playButton.onClick.AddListener(OnPlayerButtonClick);


        // FirebaseAuth.DefaultInstance.CurrentUser.DisplayName 플레이어 이름
    }

    private void UnbindButtonEvents()
    {
        _siginUpButton.onClick.RemoveListener(OnSignUpButtonClicked);
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
        _logOutButton.onClick.RemoveListener(OnLogOutButtonClicked);
        _checkButton.onClick.RemoveListener(OnCheckButtonClicked);
        _resendButton.onClick.RemoveListener(OnResendButtonClicked);
        _verifyLogOutButton.onClick.RemoveListener(OnLogOutButtonClicked);
        _playButton.onClick.RemoveListener(OnPlayerButtonClick);
    }

    private void BindAuthEvents()
    {
        _auth.StateChanged += HandleStateChanged;
    }

    private void UnbindAuthEvents()
    {
        _auth.StateChanged -= HandleStateChanged;
    }

    [SerializeField] private bool _isSavedLogin;
    private void HandleStateChanged(object sender,EventArgs e)
    {
        /*if (!_isSavedLogin)
        {
            if(_auth.CurrentUser !=null )_auth.SignOut();
        }*/
        ShowAuthState();
    }

    private void OnPlayerButtonClick()
    {
        SceneManager.LoadScene("Lobby");
    }

    private void ShowAuthState()
    {
        FirebaseUser user = _auth.CurrentUser; //로그인을 했다고 가정하고
        bool isLoggedIn = user != null;
        bool isVerified = isLoggedIn && user.IsEmailVerified; //로그와 이메일 체크
        
        _loginPanel.SetActive(!isLoggedIn);
        _verifyPanel.SetActive(isLoggedIn && !isVerified);
        _signedPanel.SetActive(isVerified);

        if (!isLoggedIn) return;
        string userName = string.IsNullOrEmpty(user.DisplayName) ? user.Email : user.DisplayName;
        _signedInText.text = $"Welcome! {userName}";
    }

    private async Task InitFirebaseAsync()
    {
        SetButtonInteractable(false);
        _statusText.text = "Connecting...";

        //의존성 체크  서비스가 잘 연결되었는가
        DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync();
        // DependencyStatus를 반환

        if (status != DependencyStatus.Available)
        {
            Debug.LogError($"LoginUI : Firebase 준비 실패 - {status}");
            _statusText.text = "Firebase is ne available";
            return;
        }


        _auth = FirebaseAuth.DefaultInstance; //
        
        // 자동 로그인 초기화 -> 방법: 1.초기화씬 따로 만들어서
        /*2. if (!_isSavedLogin)
        {
            if(_auth.CurrentUser !=null )_auth.SignOut();
        }*/
        
        BindAuthEvents();
        _statusText.text = "";
        SetButtonInteractable(true);
    }

    private async void OnSignUpButtonClicked()
    {
        string playerName = _nameInput.text.Trim();
        if (string.IsNullOrEmpty(playerName))
        {
            _statusText.text = "Enter player name";
            return;
        }
        SetButtonInteractable(false);
        _statusText.text = "Signing Up...";

        try
        { // 이메일과 비번
           AuthResult result  = await _auth.CreateUserWithEmailAndPasswordAsync(
                _emailText.text.Trim(),
                _passwordText.text.Trim());

           await SetDisplayName(result.User, playerName);
           ShowAuthState();
           await SendVerificationMailAsync(result.User);
           
           Debug.Log($"LoginUI : 가입완료 - {result.User.UserId} / {playerName}");
           
           Debug.Log($"LoginUI : 가입 완료 - {result.User.UserId}");
           _statusText.text = "";
           
           
        }
        catch (FirebaseException e)
        {
            // AuthError로 변환가능
            Debug.LogWarning($"LoginUI : 가입 실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _statusText.text = "Sign up failed.";
        }
        SetButtonInteractable(true);
    }

    private async void OnCheckButtonClicked()
    {
        SetButtonInteractable(false);
        try
        {
            await _auth.CurrentUser.ReloadAsync(); //정보갱신
            if (!_auth.CurrentUser.IsEmailVerified)
                //인증이 안되면
            {
                _verifyText.text = "Not Verified";
            }
            ShowAuthState();
        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"LoginUI: 인증 확인 실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _verifyText.text = "Failed to check.";
        }
        SetButtonInteractable(true);
    }

    private async void OnResendButtonClicked()
    {
        SetButtonInteractable(false);
        await SendVerificationMailAsync(_auth.CurrentUser);
        SetButtonInteractable(true);
    }

    private async Task SendVerificationMailAsync(FirebaseUser user)
    {
        try
        {
            await user.SendEmailVerificationAsync();
            Debug.Log($"LoginUI : 인증 메일 전송 - {user.Email}");
            _verifyText.text = $"Main Sent to {user.Email}";
        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"LoginUI : 인증 메일 전송실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _verifyText.text = $"Failed to send mail";
        }
    }
    
    
    private async Task SetDisplayName(FirebaseUser user ,string name)
    {
        UserProfile profile = new();
        profile.DisplayName = name;
        await user.UpdateUserProfileAsync(profile);
    }
    private void OnLogOutButtonClicked()
    {
        _auth.SignOut();
        _emailText.text = "";
        _passwordText.text = "";
        _statusText.text = "Logged Out.";
        _verifyText.text = " Verified Out";
        Debug.Log("LogOut");
    }

    private async void OnLoginButtonClicked()
    {
        SetButtonInteractable(false);
        _statusText.text = "Logining in...";

        try
        {
            AuthResult result = await _auth.SignInWithEmailAndPasswordAsync(
                _emailText.text.Trim(),
                _passwordText.text.Trim());
            Debug.Log($"LoginUI : 로그인 완료 - {result.User.UserId}");
            _statusText.text = "";
        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"LoginUI : 로그인 실패 - {(AuthError)e.ErrorCode} / {e.Message})");
            _statusText.text = "Login in Failed.";
        }
        
        
        SetButtonInteractable(true);
    }
    private void SetButtonInteractable(bool isInteractable)
    {
        _siginUpButton.interactable = isInteractable;
        _loginButton.interactable = isInteractable;
        _checkButton.interactable = isInteractable;
        _logOutButton.interactable = isInteractable;
        _resendButton.interactable = isInteractable;
    }
    
  
}
