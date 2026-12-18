using UnityEngine;
using UnityEngine.SceneManagement;

public class GameModeUI : MonoBehaviour
{
    public void PlayOnline()
    {
        SceneManager.LoadScene("LobbyTutorial_Done");
    }

    public void PlayOffline()
    {
        SceneManager.LoadScene("OfflineSetupScene");
    }
}