using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MultiReference
{
    public class GameStarter : MonoBehaviour
    {
        [SerializeField] private string _gameSceneName = "Game";
        [SerializeField] private Button _startButton;

    
        private void OnEnable() => BindButtonEvents();
        private void Start() => BindNetwoorkEvents();
        private void OnDisable() => UnbindButtonEvents();
        private void OnDestroy() => UnbindButtonEvents();
    
    
        private void BindNetwoorkEvents()
        {
            NetworkManager.Singleton.OnServerStarted += ShowStartGameButton;
        }

        private void UnbindNetwoorkEvents()
        {
            NetworkManager.Singleton.OnServerStarted -= ShowStartGameButton;
        }
        private void OnStartGameButtonClicked()
        {
            //게임 시작 처리
            GameStart();
        }

        private void GameStart()
        {
            SceneEventProgressStatus status = 
            NetworkManager.Singleton.SceneManager.LoadScene(_gameSceneName, LoadSceneMode.Single);
        
            if (status == SceneEventProgressStatus.Started) return;

            Debug.LogWarning($"Game start: 게임 씬 로드 실패 - {status}");

        }
    
        private void ShowStartGameButton()
        {
            //버튼 활성화
            _startButton.gameObject.SetActive(true);
        }
    
        private void BindButtonEvents()
        {
            _startButton.onClick.AddListener(OnStartGameButtonClicked);
        }

        private void UnbindButtonEvents()
        {
            _startButton.onClick.RemoveListener(OnStartGameButtonClicked);
        }


    }
}
