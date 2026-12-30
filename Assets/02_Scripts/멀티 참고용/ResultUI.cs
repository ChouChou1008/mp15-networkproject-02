using System.Runtime.InteropServices.WindowsRuntime;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MultiReference
{
    public class ResultUI : MonoBehaviour
    {
    
        [SerializeField] private TextMeshProUGUI _resultText;

        private void Start() => ShowMyScore();

        private void ShowMyScore()
        {
            NetworkObject player = NetworkManager.Singleton.LocalClient.PlayerObject;
            PlayerStats stats = player.GetComponent<PlayerStats>();
            _resultText.text = $"My Score : {stats.Score}";
        }
    
    }
}
