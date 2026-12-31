using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class JoinRoom : MonoBehaviour
{
    [SerializeField] private string _gameScene;

    public void InRoom()
    {
        SceneEventProgressStatus status = 
            NetworkManager.Singleton.SceneManager.LoadScene(_gameScene, LoadSceneMode.Single);
        
        if (status == SceneEventProgressStatus.Started) return;

        Debug.LogWarning($"Game start: 게임 씬 로드 실패 - {status}");
    }
}
