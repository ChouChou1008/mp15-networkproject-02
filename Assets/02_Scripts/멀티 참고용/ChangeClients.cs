using Unity.Netcode;
using UnityEngine;

public class ChangeClients : MonoBehaviour
{
    [SerializeField] private NetworkManager _networkManager;
    
    private ulong _recentClientId =0;
    private ulong _clientId = 1;
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.G))
        {
            ChangeClient();
        }
    }

    private void ChangeClient()
    {
        NetworkObject _clientplayerObject = NetworkManager.Singleton.ConnectedClients[_clientId].PlayerObject;
        NetworkObject _ownerPlayerObject = NetworkManager.Singleton.ConnectedClients[_recentClientId].PlayerObject;
        
        
        Debug.Log("Changing client");
    }
}
