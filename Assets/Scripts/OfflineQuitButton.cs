using UnityEngine;
using UnityEngine.SceneManagement;

public class OfflineQuitButton : MonoBehaviour
{
    public void QuitGame()
    {
        Debug.Log("Offline quit button pressed.");

       SceneManager.LoadScene("OfflineSetupScene");
    }
}

