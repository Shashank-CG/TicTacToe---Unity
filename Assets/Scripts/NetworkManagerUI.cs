using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;

public class NetworkManagerUI : MonoBehaviour
{
   [SerializeField] private Button startHostButton;
   [SerializeField] private Button startClientButton;

    private void Awake()
    {
        startHostButton.onClick.AddListener(StartHost);
        startClientButton.onClick.AddListener(StartClient);
    }

    private void StartHost()
    {
        if (!HasNetworkManager())
        {
            return;
        }

        if (NetworkManager.Singleton.StartHost())
        {
            gameObject.SetActive(false);
        }
        else
        {
            Debug.LogError("Failed to start as host. Check the NetworkManager configuration.", this);
        }
    }

    private void StartClient()
    {
        if (!HasNetworkManager())
        {
            return;
        }

        if (NetworkManager.Singleton.StartClient())
        {
            gameObject.SetActive(false);
        }
        else
        {
            Debug.LogError("Failed to start as client. Check the NetworkManager configuration.", this);
        }
    }

    private bool HasNetworkManager()
    {
        if (NetworkManager.Singleton != null)
        {
            return true;
        }

        Debug.LogError("Cannot start the game: no NetworkManager exists in the scene.", this);
        return false;
    }

}
