
using UnityEngine;
using UnityEngine.UI;
using Unity.Services.Authentication;
using Unity.Services.Core;

public class AuthenticateUI : MonoBehaviour
{
    [SerializeField] private Button authenticateButton;

    private void Awake()
    {
        authenticateButton.onClick.AddListener(() =>
        {
            LobbyManager.Instance.Authenticate(
                EditPlayerName.Instance.GetPlayerName()
            );

            Hide();
        });
    }

    private void Start()
    {
        // Don't show authentication if the player is already signed in.
        if (UnityServices.State == ServicesInitializationState.Initialized &&
            AuthenticationService.Instance.IsSignedIn)
        {
            Hide();
        }
    }

    private void Hide()
    {
        gameObject.SetActive(false);
    }
}
