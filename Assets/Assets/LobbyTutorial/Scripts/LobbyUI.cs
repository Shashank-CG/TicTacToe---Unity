using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Services.Authentication;
using Unity.Services.Lobbies.Models;
using UnityEngine;
using UnityEngine.UI;
using Unity.Netcode;

public class LobbyUI : MonoBehaviour {


    public static LobbyUI Instance { get; private set; }


    [SerializeField] private Transform playerSingleTemplate;
    [SerializeField] private Transform container;
    [SerializeField] private TextMeshProUGUI lobbyNameText;
    [SerializeField] private TextMeshProUGUI playerCountText;
    [SerializeField] private TextMeshProUGUI gameModeText;
    [SerializeField] private Button changeMarineButton;
    [SerializeField] private Button changeNinjaButton;
    [SerializeField] private Button changeZombieButton;
    [SerializeField] private Button leaveLobbyButton;   
    [SerializeField] private Button changeGameModeButton;
    [SerializeField] private Button startGameButton;
    [SerializeField] private TextMeshProUGUI connectionStatusText;
    [SerializeField] private Button matchTypeButton;
    [SerializeField] private TextMeshProUGUI matchTypeText;

    private LobbyManager lobbyManager;


    private void NetworkConnectionChanged() 
    {
    UpdateConnectionStatus();
    }


    private void Awake() {
        Instance = this;

        startGameButton.gameObject.SetActive(false);
        connectionStatusText.gameObject.SetActive(false);   

        playerSingleTemplate.gameObject.SetActive(false);

        changeMarineButton.onClick.AddListener(() => {
            LobbyManager.Instance.UpdatePlayerCharacter(LobbyManager.PlayerCharacter.Marine);
        });
        changeNinjaButton.onClick.AddListener(() => {
            LobbyManager.Instance.UpdatePlayerCharacter(LobbyManager.PlayerCharacter.Ninja);
        });
        changeZombieButton.onClick.AddListener(() => {
            LobbyManager.Instance.UpdatePlayerCharacter(LobbyManager.PlayerCharacter.Zombie);
        });

        leaveLobbyButton.onClick.AddListener(() => {
            LobbyManager.Instance.LeaveLobby();
        });

        changeGameModeButton.onClick.AddListener(() => {
            LobbyManager.Instance.ChangeGameMode();
        });
        startGameButton.onClick.AddListener(() => {
            LobbyManager.Instance.StartGame();
        });

        matchTypeButton.onClick.AddListener(() =>
        {
            string nextMatchType =
                LobbyManager.Instance.GetLobbyMatchType() == "BestOf3"
                    ? "BestOf5"
                    : "BestOf3";

            LobbyManager.Instance.UpdateLobbyMatchType(nextMatchType);
        });
    }

    
    private void Start()
    {
        lobbyManager = LobbyManager.Instance;

        if (lobbyManager == null)
        {
            Debug.LogError("LobbyManager instance not found!");
            return;
        }

        lobbyManager.OnJoinedLobby += UpdateLobby_Event;
        lobbyManager.OnJoinedLobbyUpdate += UpdateLobby_Event;
        lobbyManager.OnLobbyGameModeChanged += UpdateLobby_Event;
        lobbyManager.OnLeftLobby += LobbyManager_OnLeftLobby;
        lobbyManager.OnKickedFromLobby += LobbyManager_OnLeftLobby;

        lobbyManager.OnNetworkConnectionChanged += NetworkConnectionChanged;

        // Check whether we already have an active lobby.
        Lobby existingLobby = lobbyManager.GetJoinedLobby();

        if (existingLobby != null)
        {
            Debug.Log("Restoring existing lobby: " + existingLobby.Name);
            UpdateLobby(existingLobby);
        }
        else
        {
            Debug.Log("No active lobby found. Showing initial screen.");
            Hide();
        }
    }


    private void OnDestroy() 
    {
        if (lobbyManager == null) return;

        lobbyManager.OnJoinedLobby -= UpdateLobby_Event;
        lobbyManager.OnJoinedLobbyUpdate -= UpdateLobby_Event;
        lobbyManager.OnLobbyGameModeChanged -= UpdateLobby_Event;
        lobbyManager.OnLeftLobby -= LobbyManager_OnLeftLobby;
        lobbyManager.OnKickedFromLobby -= LobbyManager_OnLeftLobby;

        lobbyManager.OnNetworkConnectionChanged -= NetworkConnectionChanged;
    }

    
    
    private void UpdateConnectionStatus()
    {
        Debug.Log(
            "START BUTTON CHECK | " +
            "IsLobbyHost: " + LobbyManager.Instance.IsLobbyHost() +
            " | IsServer: " + (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer) +
            " | ConnectedClients: " + (NetworkManager.Singleton != null
                ? NetworkManager.Singleton.ConnectedClients.Count.ToString()
                : "No NetworkManager") +
            " | Button Active: " + startGameButton.gameObject.activeSelf +
            " | Button Interactable: " + startGameButton.interactable
        );
        if (startGameButton == null)
            return;

        bool isLobbyHost =
            LobbyManager.Instance != null &&
            LobbyManager.Instance.IsLobbyHost();

        // Only the lobby host should see the Start Game button.
        startGameButton.gameObject.SetActive(isLobbyHost);

        // Always disable it first.
        startGameButton.interactable = false;

        if (connectionStatusText == null)
            return;

        if (NetworkManager.Singleton == null)
        {
            connectionStatusText.text = "Connecting...";
            return;
        }

        if (isLobbyHost && NetworkManager.Singleton.IsServer)
        {
            bool bothPlayersConnected =
                LobbyManager.Instance.AreBothPlayersConnected();

            startGameButton.interactable = bothPlayersConnected;

            connectionStatusText.text = bothPlayersConnected
                ? "Both players connected! Ready to start."
                : "Waiting for another player...";
        }
        else if (NetworkManager.Singleton.IsConnectedClient)
        {
            connectionStatusText.text =     
                "Connected! Waiting for host to start...";
        }
        else
        {
            connectionStatusText.text = "Connecting to host...";
        }
    }



    private void LobbyManager_OnLeftLobby(object sender, System.EventArgs e) {
        ClearLobby();
        Hide();
    }

    private void UpdateLobby_Event(object sender, LobbyManager.LobbyEventArgs e) {
        UpdateLobby();
    }

    private void UpdateLobby() {
        UpdateLobby(LobbyManager.Instance.GetJoinedLobby());
    }

    private void UpdateLobby(Lobby lobby)
    {
        Debug.Log("STEP 1: UpdateLobby called.");

        if (this == null || container == null || playerSingleTemplate == null)
        {
            Debug.LogError("STEP 2: Lobby UI references are missing!");
            return;
        }

        Debug.Log("STEP 2: UI references are valid.");

        ClearLobby();

        foreach (Player player in lobby.Players)
        {
            Transform playerSingleTransform = Instantiate(playerSingleTemplate, container);
            playerSingleTransform.gameObject.SetActive(true);

            LobbyPlayerSingleUI lobbyPlayerSingleUI =
                playerSingleTransform.GetComponent<LobbyPlayerSingleUI>();

            lobbyPlayerSingleUI.SetKickPlayerButtonVisible(
                LobbyManager.Instance.IsLobbyHost() &&
                player.Id != AuthenticationService.Instance.PlayerId
            );

            lobbyPlayerSingleUI.UpdatePlayer(player);
        }

        Debug.Log("STEP 3: Player list created.");

        changeGameModeButton.gameObject.SetActive(false);

        lobbyNameText.text = lobby.Name;
        playerCountText.text = lobby.Players.Count + "/" + lobby.MaxPlayers;
        gameModeText.text = "Tic Tac Toe";

        matchTypeText.text = LobbyManager.Instance.GetLobbyMatchType() == "BestOf5"
        ? "Best of 5"
        : "Best of 3";

        matchTypeButton.interactable = LobbyManager.Instance.IsLobbyHost();


        Show();

        Debug.Log("STEP 4: Lobby UI activated. ActiveInHierarchy = " +
                gameObject.activeInHierarchy);
    
        UpdateConnectionStatus();
    }

    private void ClearLobby() 
    {
        if (container == null || playerSingleTemplate == null) 
        {
            return;
        }

        foreach (Transform child in container) 
        {
            if (child == playerSingleTemplate) continue;

            Destroy(child.gameObject);
        }
    }

    private void Hide()
    {
        startGameButton.gameObject.SetActive(false);
        connectionStatusText.gameObject.SetActive(false);
        gameObject.SetActive(false);
    }
    private void Show()
    {
        gameObject.SetActive(true);

        startGameButton.gameObject.SetActive(true);
        connectionStatusText.gameObject.SetActive(true);

        UpdateConnectionStatus();
    }

}