using UnityEngine;

public class DisconnectButton : MonoBehaviour
{
    public void Disconnect()
    {
        Debug.Log("Disconnect button pressed.");

        if (LobbyManager.Instance == null)
            return;

        if (LobbyManager.Instance.IsLobbyHost())
        {
            LobbyManager.Instance.HostLeaveGame();
        }
        else
        {
            LobbyManager.Instance.ClientLeaveGame();
        }
    }
}






