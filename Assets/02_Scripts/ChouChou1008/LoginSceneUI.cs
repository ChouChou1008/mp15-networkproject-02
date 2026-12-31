using System;
using System.Threading.Tasks;
using Firebase;
using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LoginSceneUI : MonoBehaviour
{
    [SerializeField] private string _nextSceneName;

    [Header("Login Panel")] [SerializeField]
    private GameObject _loginPanel;

    [SerializeField] private TextMeshProUGUI _statusText;
    [SerializeField] private TMP_InputField _emailText;
    [SerializeField] private TMP_InputField _passwordText;
    [SerializeField] private TMP_InputField _nameInput;
    [SerializeField] private Button _signUpButton;
    [SerializeField] private Button _loginButton;

    [Header("SignPanel")] [SerializeField] private GameObject _signUpPanel;
    [SerializeField] private TextMeshProUGUI _signedInText;
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _logoutButton;

    [Header("VerifyPanel")] [SerializeField]
    private GameObject _verifyPanel;

    [SerializeField] private TextMeshProUGUI _verifyText;
    [SerializeField] private Button _checkButton;
    [SerializeField] private Button _resendButton;
    [SerializeField] private Button _verifylogOutButton;



    private FirebaseAuth _auth;

    private void OnEnable() => BindButtonEvents();

    private async void Start() => await InitFirebaseAsync();

    private void OnDisable()
    {
        UnBindButtonEvents();
    }

    private void OnDestroy() => UnbindAuthEvents();

    private void BindAuthEvents()
    {
        _auth.StateChanged += HandleStateChanged;
    }

    private void UnbindAuthEvents()
    {
        _auth.StateChanged -= HandleStateChanged;
    }

    private void BindButtonEvents()
    {
        _signUpButton.onClick.AddListener(OnSignUpButtonClicked);
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
        _playButton.onClick.AddListener(OnPlayerButtonClick);
        _logoutButton.onClick.AddListener(OnLogOutButtonClicked);
        _checkButton.onClick.AddListener(OnCheckButtonClick);
        _resendButton.onClick.AddListener(OnResendButtonClick);
        _verifylogOutButton.onClick.AddListener(OnLogOutButtonClicked);
    }

    private void UnBindButtonEvents()
    {
        _signUpButton.onClick.RemoveListener(OnSignUpButtonClicked);
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
        _playButton.onClick.RemoveListener(OnPlayerButtonClick);
        _logoutButton.onClick.RemoveListener(OnLogOutButtonClicked);
        _checkButton.onClick.RemoveListener(OnCheckButtonClick);
        _resendButton.onClick.RemoveListener(OnResendButtonClick);
        _verifylogOutButton.onClick.RemoveListener(OnLogOutButtonClicked);
    }

    private void HandleStateChanged(object sender, EventArgs e)
    {
        ShowAuthState();
    }

    
    private void OnPlayerButtonClick()
    {
        SceneManager.LoadScene(_nextSceneName);
    }
    private async void OnSignUpButtonClicked()
    {
        //지금은 단순이 NameInputField에 값이 없으면 입력을 해라고 하며
        //이메일과 비번을 입력을 했는지 체크를 안하고있다?
        string playerName = _nameInput.text.Trim();
        if (string.IsNullOrEmpty(playerName))
        {
            _statusText.text = "Enter Player Name";
            return;
        }
        SetButtonInteractable(false);  //왜 false인가? -> 입력을 했는데 true아닌가?
        _statusText.text = "Signing Up....";

        try
        {
            //이메일과 비번을 입력하면 현제 이 계정은 회원가입한 상태를 반환
            AuthResult result = await _auth.CreateUserWithEmailAndPasswordAsync(
                _emailText.text.Trim(),
                _passwordText.text.Trim());
            Debug.Log($"로그인 결과: - {result}");
            
            await SetDisplayName(result.User, playerName);
            ShowAuthState();
            await SendVerificationMailAsync(result.User);
            
            Debug.Log($"LoginUI : 가입완료 - {result.User.UserId} / {playerName}");
           
            Debug.Log($"LoginUI : 가입 완료 - {result.User.UserId}");
            _statusText.text = "";

        }
        catch (FirebaseException e)
        {
            Debug.LogWarning($"LoginUI : 가입 실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _statusText.text = "Sign up failed.";
        }
        SetButtonInteractable(true);
    }
    
    
    private async Task SetDisplayName(FirebaseUser user, string name)
    {
        //UserProfile는 닉네입, 사진주소 담는 용도 => 특정 함수호출할 때 사용하는 매개변수
        //FirebaseUser는 고유ID,이메일,닉네임 -> 얘는 안됌
        UserProfile profile = new();
        profile.DisplayName = name;
        await user.UpdateUserProfileAsync(profile); 
        // 로그인한 유저의 프로필(닉네임)을 Firebase에서 바꾸는 함수
    }

    private void ShowAuthState()
    {
        FirebaseUser user = _auth.CurrentUser; //지금 로그인한 유저
        bool isLoggedIn = user != null;
        bool isVerified = isLoggedIn && user.IsEmailVerified; // 유저 인증까지 완료한 상태
        
        _loginPanel.SetActive(!isLoggedIn);
        _verifyPanel.SetActive(isLoggedIn && !isVerified);
        _signUpPanel.SetActive(isVerified);

        if (!isLoggedIn) return;
        String userName = string.IsNullOrEmpty(user.DisplayName) ? user.Email : user.DisplayName;
        _signedInText.text = $"Welcome -{userName}";
    }

    private async Task InitFirebaseAsync()
    {
        SetButtonInteractable(false);
        _statusText.text = "Connection...";
        
        DependencyStatus status = await FirebaseApp.CheckAndFixDependenciesAsync();

        if (status != DependencyStatus.Available)
        {
            Debug.LogError($"LoginUI : Firebase 준비 실패 - {status}");
            _statusText.text = "Firebase is ne available";
            return;
        }
        
        _auth =FirebaseAuth.DefaultInstance;
        // 자동 로그인 초기화 -> 방법: 1.초기화씬 따로 만들어서
        /*2. if (!_isSavedLogin)
        {
            if(_auth.CurrentUser !=null )_auth.SignOut();
        }*/
        
        BindAuthEvents();
        _statusText.text = "";
        SetButtonInteractable(true);
        
    }
    

    private async Task SendVerificationMailAsync(FirebaseUser user)
    {
        try
        {
            await user.SendEmailVerificationAsync(); //이메일로 인증 링크 전송
            Debug.Log($"LoginUI : 인증 메일 전송 - {user.Email}");
            _verifyText.text = $"Main Sent to {user.Email}";
        }
        catch (FirebaseException e)
        {
            //단순 e.ErrorCode에서 (AuthError)e.ErrorCode로 변경하면 숫자에러에서 숫자에 해당한 enum에러 문자열로 반환
            Debug.LogWarning($"LogiinUI : 인증 메일 전송실패 - {(AuthError)e.ErrorCode} / {e.Message}");
            _verifyText.text = "Failed to Send mail";
        }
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
            Debug.LogWarning($"로그인 실패 - {(AuthError)e.ErrorCode} / {e.Message})");
            _statusText.text = "Failed to Login";
        }
        
    }

    private async void OnCheckButtonClick()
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

    private async void OnResendButtonClick()
    {
        SetButtonInteractable(false);
        await SendVerificationMailAsync(_auth.CurrentUser);
        SetButtonInteractable(true);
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

    private void SetButtonInteractable(bool isInteractable) //await를 하는 동안 입력받지 않음.
    {
        _signUpButton.interactable = isInteractable;
        _loginButton.interactable = isInteractable;
        _checkButton.interactable = isInteractable;
        _logoutButton.interactable = isInteractable;
        _resendButton.interactable = isInteractable;
        
    }
}
