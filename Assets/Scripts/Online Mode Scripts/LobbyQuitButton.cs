using UnityEngine;

public class LobbyQuitButton : MonoBehaviour
{
    public void Quit()
    {
        Debug.Log("Lobby Quit Button Pressed.");

        if (LobbyManager.Instance != null)
        {
            LobbyManager.Instance.LeaveLobbyToMainMenu();
        }
        else
        {
            Debug.LogError("LobbyManager Instance not found!");
        }
    }
}


    