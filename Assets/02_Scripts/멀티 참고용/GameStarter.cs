using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameStarter : MonoBehaviour
{
    [SerializeField] private string _gameSceneName = "Game";


    public void GameStart()
    {
        SceneEventProgressStatus status = 
        NetworkManager.Singleton.SceneManager.LoadScene(_gameSceneName, LoadSceneMode.Single);
        
        if (status == SceneEventProgressStatus.Started) return;

        Debug.LogWarning($"Game start: 게임 씬 로드 실패 - {status}");
    }
    
}
