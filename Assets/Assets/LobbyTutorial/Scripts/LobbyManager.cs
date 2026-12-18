using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine.SceneManagement;
using System.Threading.Tasks;

public class LobbyManager : MonoBehaviour {


    public static LobbyManager Instance { get; private set; }


    public const string KEY_PLAYER_NAME = "PlayerName";
    public const string KEY_PLAYER_CHARACTER = "Character";
    public const string KEY_GAME_MODE = "GameMode";
    public const string KEY_RELAY_CODE = "RelayCode";
    public const string KEY_MATCH_TYPE = "MatchType";
    private const string GAME_SCENE_NAME = "GameScene";



    public event EventHandler OnLeftLobby;

    public event EventHandler<LobbyEventArgs> OnJoinedLobby;
    public event EventHandler<LobbyEventArgs> OnJoinedLobbyUpdate;
    public event EventHandler<LobbyEventArgs> OnKickedFromLobby;
    public event EventHandler<LobbyEventArgs> OnLobbyGameModeChanged;
    public event Action OnNetworkConnectionChanged;
    public class LobbyEventArgs : EventArgs {
        public Lobby lobby;
    }

    public event EventHandler<OnLobbyListChangedEventArgs> OnLobbyListChanged;
    public class OnLobbyListChangedEventArgs : EventArgs 
    {
        public List<Lobby> lobbyList;
    }


    public enum GameMode {
        CaptureTheFlag,
        Conquest,
        TicTacToe
    }

    public enum PlayerCharacter {
        Marine,
        Ninja,
        Zombie
    }



    private float heartbeatTimer;
    private float lobbyPollTimer;
    private float refreshLobbyListTimer = 5f;
    private Lobby joinedLobby;
    private string playerName;

    private bool networkCallbacksRegistered;
    private bool isLobbyPolling;
    public bool AreBothPlayersConnected() {
    return NetworkManager.Singleton != null &&
           NetworkManager.Singleton.IsServer &&
           NetworkManager.Singleton.ConnectedClients.Count == 2;
}


   
private static LobbyManager instance;

private void Awake()
{
    if (Instance != null && Instance != this)
    {
        Destroy(gameObject);
        return;
    }

    Instance = this;
    DontDestroyOnLoad(gameObject);
}


    private void Update() {
        //HandleRefreshLobbyList(); // Disabled Auto Refresh for testing with multiple builds
        HandleLobbyHeartbeat();
        HandleLobbyPolling();
    }

    
    public async void Authenticate(string playerName)
    {
        this.playerName = playerName;

        try
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                InitializationOptions initializationOptions = new InitializationOptions();
                initializationOptions.SetProfile("default");

                await UnityServices.InitializeAsync(initializationOptions);
            }

            // Reuse the existing authentication session.
            if (AuthenticationService.Instance.IsSignedIn)
            {
                Debug.Log("Already signed in! " + AuthenticationService.Instance.PlayerId);
                RefreshLobbyList();
                return;
            }

            AuthenticationService.Instance.SignedIn -= AuthenticationService_SignedIn;
            AuthenticationService.Instance.SignedIn += AuthenticationService_SignedIn;

            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
        catch (Exception e)
        {
            Debug.LogError("Authentication failed: " + e);
        }
    }

    private void AuthenticationService_SignedIn()
    {
        Debug.Log("Signed in! " + AuthenticationService.Instance.PlayerId);
        RefreshLobbyList();
    }


    private void RegisterNetworkCallbacks() 
    {
    if (networkCallbacksRegistered) return;

    NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
    NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

    networkCallbacksRegistered = true;
    }

    private void OnClientConnected(ulong clientId)
    {
        Debug.Log("Client connected: " + clientId);
        OnNetworkConnectionChanged?.Invoke();
    }


    private async Task RemoveDisconnectedPlayerFromLobby()
    {
        if (joinedLobby == null || !IsLobbyHost())
            return;

        string lobbyId = joinedLobby.Id;
        string hostPlayerId = AuthenticationService.Instance.PlayerId;

        Player disconnectedPlayer = joinedLobby.Players.Find(
            player => player.Id != hostPlayerId
        );

        if (disconnectedPlayer == null)
        {
            Debug.LogWarning("Could not find the disconnected player in the lobby.");
            return;
        }

        try
        {
            Debug.Log("Removing disconnected player: " + disconnectedPlayer.Id);

            await LobbyService.Instance.RemovePlayerAsync(
                lobbyId,
                disconnectedPlayer.Id
            );

            // Update the local lobby without making another server request.
            if (joinedLobby != null && joinedLobby.Id == lobbyId)
            {
                joinedLobby.Players.Remove(disconnectedPlayer);

                OnJoinedLobbyUpdate?.Invoke(
                    this,
                    new LobbyEventArgs { lobby = joinedLobby }
                );
            }

            Debug.Log("Disconnected player removed successfully.");
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Failed to remove disconnected player: " + e);
        }
    }
   
    private void LogAvailableScenes()
    {
        string sceneInfo = "AVAILABLE BUILD SCENES:\n";

        int totalScenes =
            UnityEngine.SceneManagement.SceneManager.sceneCountInBuildSettings;

        sceneInfo += "Total scenes: " + totalScenes + "\n";

        for (int i = 0; i < totalScenes; i++)
        {
            string path =
                UnityEngine.SceneManagement.SceneUtility
                .GetScenePathByBuildIndex(i);

            sceneInfo += "Scene " + i + ": " + path + "\n";
        }

        Debug.Log(sceneInfo);
    }


    
    
    
    private async void OnClientDisconnected(ulong clientId)
    {
        Debug.Log("Client disconnected: " + clientId);

        // Check whether the host disconnected from this client.
        if (clientId == NetworkManager.ServerClientId &&
            NetworkManager.Singleton != null &&
            !NetworkManager.Singleton.IsServer)
        {
            Debug.LogWarning("HOST DISCONNECTED! Returning client to lobby screen.");

            // Shut down the disconnected network session.
            if (NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }

            // Leave the old Unity Lobby.
            await LeaveLobbyAfterHostDisconnect();

            // Return to the lobby scene.
            SceneManager.LoadScene(
                "LobbyTutorial_Done",
                LoadSceneMode.Single
            );

            return;
        }

        // Existing host-side client disconnection handling.
        else if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsServer)
        {
            Debug.LogWarning("CLIENT DISCONNECTED!");

            await RemoveDisconnectedPlayerFromLobby();

            if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.SceneManager.LoadScene(
                    "LobbyTutorial_Done",
                    LoadSceneMode.Single
                );
            }
        }

        OnNetworkConnectionChanged?.Invoke();
    }


    private async Task LeaveLobbyAfterHostDisconnect()
    {
        if (joinedLobby == null)
            return;

        string lobbyId = joinedLobby.Id;
        string playerId = AuthenticationService.Instance.PlayerId;

        try
        {
            Debug.Log("Leaving old lobby after host disconnection...");

            await LobbyService.Instance.RemovePlayerAsync(
                lobbyId,
                playerId
            );

            Debug.Log("Successfully left the old lobby.");
        }
        catch (LobbyServiceException e)
        {
            Debug.LogWarning("Could not leave old lobby: " + e.Message);
        }
        finally
        {
            joinedLobby = null;

            OnLeftLobby?.Invoke(this, EventArgs.Empty);
        }
    }


    public async void HostLeaveGame()
    {
        if (!IsLobbyHost())
            return;

        string lobbyId = joinedLobby.Id;

        Debug.Log("Host is leaving. Deleting lobby...");

        try
        {
            await LobbyService.Instance.DeleteLobbyAsync(lobbyId);
            Debug.Log("Lobby deleted successfully.");
        }
        catch (LobbyServiceException e)
        {
            Debug.LogWarning("Could not delete lobby: " + e.Message);
        }

        joinedLobby = null;

        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        SceneManager.LoadScene(
            "LobbyTutorial_Done",   
            LoadSceneMode.Single
        );

        OnLeftLobby?.Invoke(this, EventArgs.Empty);
    }


    public async void ClientLeaveGame()
    {
        if (joinedLobby == null)
            return;

        string lobbyId = joinedLobby.Id;
        string playerId = AuthenticationService.Instance.PlayerId;

        try
        {
            Debug.Log("Client is leaving the game...");

            await LobbyService.Instance.RemovePlayerAsync(
                lobbyId,
                playerId
            );

            Debug.Log("Client successfully left the lobby.");
        }
        catch (LobbyServiceException e)
        {
            Debug.LogWarning("Could not leave lobby: " + e.Message);
        }
        finally
        {
            joinedLobby = null;

            if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }

            SceneManager.LoadScene(
                "LobbyTutorial_Done",
                LoadSceneMode.Single
            );

            OnLeftLobby?.Invoke(this, EventArgs.Empty);
        }
    }


    private void HandleRefreshLobbyList() 
    {
        if (UnityServices.State == ServicesInitializationState.Initialized && AuthenticationService.Instance.IsSignedIn) {
            refreshLobbyListTimer -= Time.deltaTime;
            if (refreshLobbyListTimer < 0f) {
                float refreshLobbyListTimerMax = 5f;
                refreshLobbyListTimer = refreshLobbyListTimerMax;

                RefreshLobbyList();
            }
        }
    }

    private async void HandleLobbyHeartbeat() 
    {
        if (IsLobbyHost()) {
            heartbeatTimer -= Time.deltaTime;
            if (heartbeatTimer < 0f) {
                float heartbeatTimerMax = 15f;
                heartbeatTimer = heartbeatTimerMax;

                Debug.Log("Heartbeat");
                await LobbyService.Instance.SendHeartbeatPingAsync(joinedLobby.Id);
            }
        }
    }

    
    
    private async void HandleLobbyPolling()
    {
        if (joinedLobby == null || isLobbyPolling)
            return;

        lobbyPollTimer -= Time.deltaTime;

        if (lobbyPollTimer > 0f)
            return;

        // Poll every 3 seconds instead of every 1.1 seconds.
        lobbyPollTimer = 3f;
        isLobbyPolling = true;

        string lobbyId = joinedLobby.Id;

        try
        {
            Lobby updatedLobby =
                await LobbyService.Instance.GetLobbyAsync(lobbyId);

            // Make sure we're still dealing with the same lobby.
            if (joinedLobby == null || joinedLobby.Id != lobbyId)
                return;

            joinedLobby = updatedLobby;

            OnJoinedLobbyUpdate?.Invoke(
                this,
                new LobbyEventArgs { lobby = joinedLobby }
            );

            if (!IsPlayerInLobby())
            {
                Debug.Log("Kicked from Lobby!");

                Lobby oldLobby = joinedLobby;

                if (NetworkManager.Singleton != null &&
                    NetworkManager.Singleton.IsClient &&
                    NetworkManager.Singleton.IsListening)
                {
                    NetworkManager.Singleton.Shutdown();
                }

                joinedLobby = null;

                OnKickedFromLobby?.Invoke(
                    this,
                    new LobbyEventArgs { lobby = oldLobby }
                );
            }
        }
        catch (LobbyServiceException e)
        {
            if (e.Reason == LobbyExceptionReason.LobbyNotFound)
            {
                Debug.LogWarning("Lobby no longer exists.");

                Lobby oldLobby = joinedLobby;

                if (NetworkManager.Singleton != null &&
                    NetworkManager.Singleton.IsClient &&
                    NetworkManager.Singleton.IsListening)
                {
                    NetworkManager.Singleton.Shutdown();
                }

                joinedLobby = null;

                // Return the client to the lobby scene.
                SceneManager.LoadScene(
                    "LobbyTutorial_Done",
                    LoadSceneMode.Single
                );

                OnKickedFromLobby?.Invoke(
                    this,
                    new LobbyEventArgs { lobby = oldLobby }
                );
            }
            else
            {
                Debug.LogWarning("Lobby polling failed: " + e.Message);
            }
        }
        finally
        {
            isLobbyPolling = false;
        }
    }



    public Lobby GetJoinedLobby() 
    {
        return joinedLobby;
    }

    public string GetLobbyMatchType()
    {
        if (joinedLobby != null &&
            joinedLobby.Data != null &&
            joinedLobby.Data.ContainsKey(KEY_MATCH_TYPE))
        {
            return joinedLobby.Data[KEY_MATCH_TYPE].Value;
        }

        return "BestOf3";
    }

    public bool IsLobbyHost() 
    {
        return joinedLobby != null && joinedLobby.HostId == AuthenticationService.Instance.PlayerId;
    }

    private bool IsPlayerInLobby() 
    {
        if (joinedLobby != null && joinedLobby.Players != null) {
            foreach (Player player in joinedLobby.Players) {
                if (player.Id == AuthenticationService.Instance.PlayerId) {
                    // This player is in this lobby
                    return true;
                }
            }
        }
        return false;
    }

    private Player GetPlayer() 
    {
        return new Player(AuthenticationService.Instance.PlayerId, null, new Dictionary<string, PlayerDataObject> {
            { KEY_PLAYER_NAME, new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, playerName) },
            { KEY_PLAYER_CHARACTER, new PlayerDataObject(PlayerDataObject.VisibilityOptions.Public, PlayerCharacter.Marine.ToString()) }
        });
    }

    public void ChangeGameMode() 
    {
        if (IsLobbyHost()) {
            GameMode gameMode =
                Enum.Parse<GameMode>(joinedLobby.Data[KEY_GAME_MODE].Value);

            switch (gameMode) {
                default:
                case GameMode.CaptureTheFlag:
                    gameMode = GameMode.Conquest;
                    break;
                case GameMode.Conquest:
                    gameMode = GameMode.CaptureTheFlag;
                    break;
            }

            UpdateLobbyGameMode(gameMode);
        }
    }

    
    public async void CreateLobby(string lobbyName, int maxPlayers, bool isPrivate, GameMode gameMode) 
    {
        try {
            // Create a Relay allocation for one joining player.
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(1);

            // Generate the code that the second player will use.
            string relayCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            // Configure Unity Transport to use Relay.
            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();

            transport.SetRelayServerData(
                AllocationUtils.ToRelayServerData(allocation, "dtls")
            );

            Player player = GetPlayer();

            // Create the lobby and store the Relay code in its data.
            CreateLobbyOptions options = new CreateLobbyOptions {
                Player = player,
                IsPrivate = isPrivate,
                Data = new Dictionary<string, DataObject> {
                { KEY_GAME_MODE, new DataObject(DataObject.VisibilityOptions.Public, gameMode.ToString()) },
                { KEY_RELAY_CODE, new DataObject(DataObject.VisibilityOptions.Member, relayCode) },
                { KEY_MATCH_TYPE, new DataObject(DataObject.VisibilityOptions.Public, "BestOf3") }
            } 
                
            };

            Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(
                lobbyName,
                2,
                options
            );

            joinedLobby = lobby;

            // Start the host's network.
            RegisterNetworkCallbacks();

            if (NetworkManager.Singleton.StartHost())   
            { 
                
                OnJoinedLobby?.Invoke(this, new LobbyEventArgs { lobby = lobby });

                Debug.Log("Created Lobby: " + lobby.Name);
                Debug.Log("Relay Join Code: " + relayCode);
                }
                else 
                {
                Debug.LogError("Failed to start the host.");

                await LobbyService.Instance.DeleteLobbyAsync(lobby.Id);
                joinedLobby = null;
                }
        }
            
            catch (Exception e) 
            {
            Debug.LogError("Failed to create lobby or start Relay: " + e);
            }
    }
    


    private async void ConnectClientToRelay() 
    {
        try {
            if (joinedLobby == null || !joinedLobby.Data.ContainsKey(KEY_RELAY_CODE)) {
                Debug.LogError("Relay join code is missing from the lobby.");
                return;
            }

            string relayCode = joinedLobby.Data[KEY_RELAY_CODE].Value;

            // Join the host's Relay allocation.
            JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(relayCode);

            // Configure Unity Transport.
            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();

            transport.SetRelayServerData(
                AllocationUtils.ToRelayServerData(allocation, "dtls")
            );

            // Start the client connection.
            RegisterNetworkCallbacks();

            if (NetworkManager.Singleton.IsListening)
{
            Debug.LogError("Cannot start client: NetworkManager is still listening.");  
            return;
}

            if (NetworkManager.Singleton.StartClient()) 
            {
                Debug.Log("Client connecting through Relay...");
                OnJoinedLobby?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
            } 
            else 
            {
                Debug.LogError("Failed to start the client.");
            }
            } 
            catch (Exception e) 
            {
                Debug.LogError("Failed to join Relay: " + e);
            }
    }



    public async void RefreshLobbyList() 
    {
        try {
            QueryLobbiesOptions options = new QueryLobbiesOptions();
            options.Count = 25;

            // Filter for open lobbies only
            options.Filters = new List<QueryFilter> {
                new QueryFilter(
                    field: QueryFilter.FieldOptions.AvailableSlots,
                    op: QueryFilter.OpOptions.GT,
                    value: "0")
            };

            // Order by newest lobbies first
            options.Order = new List<QueryOrder> {
                new QueryOrder(
                    asc: false,
                    field: QueryOrder.FieldOptions.Created)
            };

            QueryResponse lobbyListQueryResponse = await LobbyService.Instance.QueryLobbiesAsync();

            OnLobbyListChanged?.Invoke(this, new OnLobbyListChangedEventArgs { lobbyList = lobbyListQueryResponse.Results });
        } catch (LobbyServiceException e) 
        {
            Debug.Log(e);
        }
    }

    
    public async void JoinLobbyByCode(string lobbyCode) 
    {
        try {
            Player player = GetPlayer();

            joinedLobby = await LobbyService.Instance.JoinLobbyByCodeAsync(lobbyCode, new JoinLobbyByCodeOptions {
                Player = player
            });

            ConnectClientToRelay();
        } catch (Exception e) {
            Debug.LogError("Failed to join lobby: " + e);
        }
    }


    
    public async void JoinLobby(Lobby lobby) 
    {
        try {
            Player player = GetPlayer();

            joinedLobby = await LobbyService.Instance.JoinLobbyByIdAsync(lobby.Id, new JoinLobbyByIdOptions {
                Player = player
            });

            ConnectClientToRelay();
        } catch (Exception e) {
            Debug.LogError("Failed to join lobby: " + e);
        }
    }


    public async void UpdatePlayerName(string playerName) 
    {
        this.playerName = playerName;

        if (joinedLobby != null) {
            try {
                UpdatePlayerOptions options = new UpdatePlayerOptions();

                options.Data = new Dictionary<string, PlayerDataObject>() {
                    {
                        KEY_PLAYER_NAME, new PlayerDataObject(
                            visibility: PlayerDataObject.VisibilityOptions.Public,
                            value: playerName)
                    }
                };

                string playerId = AuthenticationService.Instance.PlayerId;

                Lobby lobby = await LobbyService.Instance.UpdatePlayerAsync(joinedLobby.Id, playerId, options);
                joinedLobby = lobby;

                OnJoinedLobbyUpdate?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
            } catch (LobbyServiceException e) {
                Debug.Log(e);
            }
        }
    }

    public async void UpdatePlayerCharacter(PlayerCharacter playerCharacter) 
    {
        if (joinedLobby != null) {
            try {
                UpdatePlayerOptions options = new UpdatePlayerOptions();

                options.Data = new Dictionary<string, PlayerDataObject>() {
                    {
                        KEY_PLAYER_CHARACTER, new PlayerDataObject(
                            visibility: PlayerDataObject.VisibilityOptions.Public,
                            value: playerCharacter.ToString())
                    }
                };

                string playerId = AuthenticationService.Instance.PlayerId;

                Lobby lobby = await LobbyService.Instance.UpdatePlayerAsync(joinedLobby.Id, playerId, options);
                joinedLobby = lobby;

                OnJoinedLobbyUpdate?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
            } catch (LobbyServiceException e) {
                Debug.Log(e);
            }
        }
    }

    
    public async void QuickJoinLobby() 
    {
        try {
            QuickJoinLobbyOptions options = new QuickJoinLobbyOptions();

            joinedLobby = await LobbyService.Instance.QuickJoinLobbyAsync(options);

            ConnectClientToRelay();
        } catch (Exception e) {
            Debug.LogError("Failed to quick join lobby: " + e);
        }
    }


    public async void LeaveLobby() 
        {
            if (joinedLobby != null) {
                try {
                    await LobbyService.Instance.RemovePlayerAsync(joinedLobby.Id, AuthenticationService.Instance.PlayerId);

                    joinedLobby = null;

                    OnLeftLobby?.Invoke(this, EventArgs.Empty);
                } 
                catch (LobbyServiceException e)
                {
                    Debug.Log(e);
                }
            }
        }

    public async void KickPlayer(string playerId) 
    {
        if (IsLobbyHost()) {
            try 
            {
                await LobbyService.Instance.RemovePlayerAsync(joinedLobby.Id, playerId);
            } 
            catch (LobbyServiceException e) 
            {
                Debug.Log(e);
            }
        }
    }

    public async void UpdateLobbyGameMode(GameMode gameMode) 
    {
        try {
            Debug.Log("UpdateLobbyGameMode " + gameMode);
            
            Lobby lobby = await LobbyService.Instance.UpdateLobbyAsync(joinedLobby.Id, new UpdateLobbyOptions 
            {
                Data = new Dictionary<string, DataObject> 
                {
                    { KEY_GAME_MODE, new DataObject(DataObject.VisibilityOptions.Public, gameMode.ToString()) }
                }
            });

            joinedLobby = lobby;

            OnLobbyGameModeChanged?.Invoke(this, new LobbyEventArgs { lobby = joinedLobby });
        } catch (LobbyServiceException e) 
        {
            Debug.Log(e);
        }
    }

    public async void UpdateLobbyMatchType(string matchType)
    {
        if (!IsLobbyHost())
        {
            Debug.LogWarning("Only the host can change the match type.");
            return;
        }

        try
        {
            Lobby lobby = await LobbyService.Instance.UpdateLobbyAsync(
                joinedLobby.Id,
                new UpdateLobbyOptions
                {
                    Data = new Dictionary<string, DataObject>
                    {
                        {
                            KEY_MATCH_TYPE,
                            new DataObject(
                                DataObject.VisibilityOptions.Public,
                                matchType
                            )
                        }
                    }
                });

            joinedLobby = lobby;

            OnJoinedLobbyUpdate?.Invoke(
                this,
                new LobbyEventArgs { lobby = joinedLobby }
            );
        }
        catch (LobbyServiceException e)
        {
            Debug.LogError("Failed to update match type: " + e.Message);
        }
    }

    public void StartGame() 
    {
        if (!IsLobbyHost()) {
            Debug.LogError("Only the host can start the game.");
            return;
        }

        if (!AreBothPlayersConnected()) {
            Debug.LogWarning("Waiting for both players to connect.");
            return;
        }

        NetworkManager.Singleton.SceneManager.LoadScene(
            GAME_SCENE_NAME,
            LoadSceneMode.Single
        );
    }


    public async void LeaveLobbyToMainMenu()
    {
        Debug.Log("QUIT BUTTON PRESSED - LeaveLobbyToMainMenu called.");
        Lobby lobbyToLeave = joinedLobby;

        if (lobbyToLeave != null)
        {
            bool isHost = IsLobbyHost();

            joinedLobby = null;

            try
            {
                if (isHost)
                {
                    await LobbyService.Instance.DeleteLobbyAsync(lobbyToLeave.Id);
                    Debug.Log("Lobby deleted.");
                }
                else
                {
                    await LobbyService.Instance.RemovePlayerAsync(
                        lobbyToLeave.Id,
                        AuthenticationService.Instance.PlayerId
                    );

                    Debug.Log("Player left lobby.");
                }
            }
            catch (LobbyServiceException e)
            {
                Debug.LogWarning("Lobby cleanup failed: " + e.Message);
            }
        }
    
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        OnLeftLobby?.Invoke(this, EventArgs.Empty);

        Debug.Log("Loading GameModeScene.");
        SceneManager.LoadScene("GameModeScene");
    }

}