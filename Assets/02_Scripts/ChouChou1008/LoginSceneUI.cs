using System;
using System.Threading.Tasks;
using Firebase.Auth;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LoginSceneUI : MonoBehaviour
{
    [SerializeField] private string _nextSceneName;
 
    [Header("Login Panel")]
    [SerializeField] private GameObject _loginPanel;
    [SerializeField] private TextMeshProUGUI _statusText;
    [SerializeField] private TMP_InputField _emailText;
    [SerializeField] private TMP_InputField _passwordText;
    [SerializeField] private TMP_InputField _nameInput;
    [SerializeField] private Button _signUpButton;
    [SerializeField] private Button _loginButton;

    [Header("SignPanel")]
    [SerializeField] private GameObject _signUpPanel;
    [SerializeField] private TextMeshProUGUI _signedInText;
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _logoutButton;
    
    [Header("VerifyPanel")]
    [SerializeField] private GameObject _verifyPanel;
    [SerializeField] private TextMeshProUGUI _verifyText;
    [SerializeField] private Button _checkButton;
    [SerializeField] private Button _resendButton;
    [SerializeField] private Button _logOutButton;
    
    
    
    private FirebaseAuth _auth;
    
    private void OnEnable()=>BindButtonEvents();

    private void OnDisable()
    {
        UnBindButtonEvents();
    }

    private void BindButtonEvents()
    {
        _signUpButton.onClick.AddListener(OnSignUpButtonClicked);
        _loginButton.onClick.AddListener(OnLoginButtonClicked);
    }
    private void UnBindButtonEvents()
    {
        _signUpButton.onClick.RemoveListener(OnSignUpButtonClicked);
        _loginButton.onClick.RemoveListener(OnLoginButtonClicked);
    }

    private async void OnSignUpButtonClicked()
    {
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
            //로그인을 성공 체크
            AuthResult result = await _auth.CreateUserWithEmailAndPasswordAsync(
                _emailText.text.Trim(),
                _passwordText.text.Trim());
            Debug.Log($"로그인 결과: - {result}");
            
            await SetDisplayName(result.User, playerName);
            ShowAuthState();
            
        }
        catch (Exception e)
        {
            
        }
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

    private async void OnLoginButtonClicked()
    {
        
    }

    private void SetButtonInteractable(bool isInteractable)
    {
        _signUpButton.interactable = isInteractable;
        _loginButton.interactable = isInteractable;
        
    }
}
