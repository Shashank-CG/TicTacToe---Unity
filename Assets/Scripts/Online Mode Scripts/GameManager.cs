using UnityEngine;
using System;
using Unity.Netcode;
using System.Collections.Generic;

public class GameManager : NetworkBehaviour 
{
    public static GameManager Instance { get; private set; }

    public event EventHandler<OnCLickedOnGridPositionEventArgs> OnClickedOnGridPosition;
    public class OnCLickedOnGridPositionEventArgs : EventArgs
    {
        public int x;
        public int y;
        public PlayerType playerType;
    }


    public event EventHandler OnGameStarted;  
    public event EventHandler<OnGameWinEventArgs> OnGameWin;  
    public class OnGameWinEventArgs : EventArgs
    {
        public Line line; 
        public PlayerType winnerPlayerType;
    }

    public event EventHandler<OnMatchWonEventArgs> OnMatchWon;

    public class OnMatchWonEventArgs : EventArgs
    {
        public PlayerType winnerPlayerType;
    }
    public event EventHandler OnCurrentPlayablePlayerTypeChanged;
    public event EventHandler OnRematch;
    public event EventHandler OnGameTied;
    public event EventHandler OnScoreChanged;
    public event EventHandler OnObjectPlaced;
    public event EventHandler OnNextRoundChooserChanged;

    public enum PlayerType
    {
        None,
        Cross,
        Circle
    }
    public enum MatchType
    {
        BestOf3,
        BestOf5
    }

    public enum Orientation
    {
        Horizontal,
        Vertical,
        DiagonalA,
        DiagonalB
    }

    public struct Line
    {
        public List<Vector2Int> gridVector2IntList;
        public Vector2Int centreGridPosition;
        public Orientation orientation;
    }


    private PlayerType localPlayerType;
    private NetworkVariable<PlayerType> currentPlayablePlayerType = new NetworkVariable<PlayerType>();
    private PlayerType[,] playerTypeArray;
    private List<Line> lineList;
    private NetworkVariable<int> playerCrossScore = new NetworkVariable<int>();
    private NetworkVariable<int> playerCircleScore = new NetworkVariable<int>();
    private NetworkVariable<MatchType> matchType = new NetworkVariable<MatchType>();

    private NetworkVariable<PlayerType> roundStartingPlayer = new NetworkVariable<PlayerType>();
    private NetworkVariable<int> currentRoundNumber = new NetworkVariable<int>(1);
    private NetworkVariable<PlayerType> playerWhoChoosesNextRound = new NetworkVariable<PlayerType>();

    private void Awake()
    {
        if (Instance != null)
        {
            Debug.LogError("There is more than one GameManager instance in the scene!");
        }
        Instance = this;

        playerTypeArray = new PlayerType[3, 3];

        lineList = new List<Line>
        {
            //Horizontal lines
            new Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) }, centreGridPosition = new Vector2Int(1, 0), orientation = Orientation.Horizontal },
            new Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) }, centreGridPosition = new Vector2Int(1, 1), orientation = Orientation.Horizontal },
            new Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2) }, centreGridPosition = new Vector2Int(1, 2), orientation = Orientation.Horizontal },

            //Vertical lines
            new Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) }, centreGridPosition = new Vector2Int(0, 1), orientation = Orientation.Vertical },
            new Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(1, 2) }, centreGridPosition = new Vector2Int(1, 1), orientation = Orientation.Vertical },
            new Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(2, 0), new Vector2Int(2, 1), new Vector2Int(2, 2) }, centreGridPosition = new Vector2Int(2, 1), orientation = Orientation.Vertical },

            //Diagonal lines
            new Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 1), new Vector2Int(2, 2) }, centreGridPosition = new Vector2Int(1, 1), orientation = Orientation.DiagonalA },
            new Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 2), new Vector2Int(1, 1), new Vector2Int(2, 0) }, centreGridPosition = new Vector2Int(1, 1), orientation = Orientation.DiagonalB },
        };
    }

    public override void OnNetworkSpawn()
    {
       Debug.Log("Local Client ID: " + NetworkManager.Singleton.LocalClientId);

       if(NetworkManager.Singleton.LocalClientId == 0)
       {
            localPlayerType = PlayerType.Cross;
       }
       else
       {
            localPlayerType = PlayerType.Circle;
       }

       if (IsServer)
       {
            if (IsServer)
            {
                string selectedMatchType = LobbyManager.Instance != null
                ? LobbyManager.Instance.GetLobbyMatchType()
                : "BestOf3";

            matchType.Value = selectedMatchType == "BestOf5"
                ? MatchType.BestOf5
                : MatchType.BestOf3;
                roundStartingPlayer.Value = PlayerType.Cross;
                playerWhoChoosesNextRound.Value = PlayerType.None;

                NetworkManager.Singleton.OnClientConnectedCallback += NetworkManager_OnClientConnectedCallback;
                TryStartGame();
            }
       }

       currentPlayablePlayerType.OnValueChanged += (PlayerType oldPlayerType, PlayerType newPlayerType) =>
       {
            OnCurrentPlayablePlayerTypeChanged?.Invoke(this, EventArgs.Empty);
       };

       playerWhoChoosesNextRound.OnValueChanged +=
        (PlayerType oldPlayerType, PlayerType newPlayerType) =>
        {
            OnNextRoundChooserChanged?.Invoke(this, EventArgs.Empty);
        };

       playerCrossScore.OnValueChanged += (int oldScore, int newScore) =>
       {
            OnScoreChanged?.Invoke(this, EventArgs.Empty);
       };

       playerCircleScore.OnValueChanged += (int oldScore, int newScore) =>
       {
            OnScoreChanged?.Invoke(this, EventArgs.Empty);
       };
    }

    public override void OnNetworkDespawn()
    {
        Debug.Log("GameManager despawned. Unregistering callbacks.");

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -=
                NetworkManager_OnClientConnectedCallback;
        }

        if (Instance == this)
        {
            Instance = null;
        }

        base.OnNetworkDespawn();
    }

    private void TryStartGame()
    {
        if (!IsServer || !IsSpawned)
            return;

        if (NetworkManager.Singleton.ConnectedClientsList.Count >= 2 &&
            currentPlayablePlayerType.Value == PlayerType.None)
        {
            Debug.Log("Both players are connected. Starting game!");

            currentPlayablePlayerType.Value = PlayerType.Cross;

            OnGameStartedRpc();
        }
    }

    private void NetworkManager_OnClientConnectedCallback(ulong clientId)
    {
        Debug.Log("Client connected: " + clientId);

        TryStartGame();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void OnGameStartedRpc()
    {
        OnGameStarted?.Invoke(this, EventArgs.Empty);
    }

    private int GetRequiredWins()
    {
        return matchType.Value == MatchType.BestOf3 ? 2 : 3;
    }

    private bool HasMatchWinner()
    {
        return playerCrossScore.Value >= GetRequiredWins() ||
            playerCircleScore.Value >= GetRequiredWins();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void ClickedOnGridPositionRpc( int x, int y , PlayerType playerType)
    {
        Debug.Log("RPC RECEIVED ON SERVER");
        Debug.Log("Player type: " + playerType);
        Debug.Log("Current playable player: " + currentPlayablePlayerType.Value);

        Debug.Log("clicked on grid position: " + x + ", " + y);
        if(playerType != currentPlayablePlayerType.Value)
        {
            Debug.Log("Not your turn!");
            return;
        }

        if (playerTypeArray[x, y] != PlayerType.None)
        {
            Debug.Log("Grid position already occupied!");
            return;
        }

        playerTypeArray[x, y] = playerType; 
        TriggerOnObjectPlacedRpc();

        Debug.Log("ABOUT TO INVOKE GRID CLICK EVENT");
        OnClickedOnGridPosition?.Invoke(this, new OnCLickedOnGridPositionEventArgs 
        {   
            x = x,
            y = y,
            playerType = playerType,
        });

        switch (currentPlayablePlayerType.Value)
        {
            case PlayerType.Cross:
                currentPlayablePlayerType.Value  = PlayerType.Circle;
                break;
            case PlayerType.Circle:
                currentPlayablePlayerType.Value = PlayerType.Cross;
                break;
        }

        TestWinner();       
    }

  [Rpc(SendTo.ClientsAndHost)]  
    private void TriggerOnObjectPlacedRpc()
  {
    OnObjectPlaced?.Invoke(this, EventArgs.Empty);
  }

    private bool TestWinnerLine(Line line)
    {
        return TestWinnerLine(playerTypeArray[line.gridVector2IntList[0].x, line.gridVector2IntList[0].y],
                              playerTypeArray[line.gridVector2IntList[1].x, line.gridVector2IntList[1].y],
                              playerTypeArray[line.gridVector2IntList[2].x, line.gridVector2IntList[2].y]);
    }

     private bool TestWinnerLine(PlayerType aPlayerType, PlayerType bPlayerType, PlayerType cPlayerType)
  {
    return aPlayerType != PlayerType.None && aPlayerType == bPlayerType && bPlayerType == cPlayerType;
  }

    private void TestWinner()
    {
        for(int i = 0; i < lineList.Count; i++)
        {
            Line line = lineList[i];
            if(TestWinnerLine(lineList[i]))
            {
                Debug.Log("Winner");
                currentPlayablePlayerType.Value = PlayerType.None;
                PlayerType winnerPlayerType = playerTypeArray[line.centreGridPosition.x, line.centreGridPosition.y];
                playerWhoChoosesNextRound.Value = winnerPlayerType;
                switch(winnerPlayerType)
                {
                    case PlayerType.Cross:
                        playerCrossScore.Value++;
                        break;
                    case PlayerType.Circle:
                        playerCircleScore.Value++;
                        break;
                }
                TriggerGameWinRpc(i, winnerPlayerType);  
                if (HasMatchWinner())
                {
                    TriggerMatchWonRpc(winnerPlayerType);
                } 
                return; 
            }
        }

        bool hasTie = true;
        for(int x = 0; x < playerTypeArray.GetLength(0); x++)
        {
            for(int y = 0; y < playerTypeArray.GetLength(1) ; y++)
            {
                if(playerTypeArray[x, y] == PlayerType.None)
                {
                    hasTie = false;
                    break;
                }
            }
        }

        if(hasTie)  
        {
            currentPlayablePlayerType.Value = PlayerType.None;
            playerWhoChoosesNextRound.Value = roundStartingPlayer.Value;
            TriggerGameTieRpc();
        }
    }

    public PlayerType GetPlayerWhoChoosesNextRound()
    {
        return playerWhoChoosesNextRound.Value;
    }

    public bool IsLocalPlayerNextRoundChooser()
    {
        return localPlayerType == playerWhoChoosesNextRound.Value;
    }

    public MatchType GetMatchType()
    {
        return matchType.Value;
    }   
    
    public int GetCurrentRoundNumber()
    {
        return currentRoundNumber.Value;
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void TriggerGameTieRpc()
    {
        OnGameTied?.Invoke(this, EventArgs.Empty);
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void TriggerGameWinRpc(int lineIndex, PlayerType winnerPlayerType)
    {
        Line line = lineList[lineIndex];
        OnGameWin?.Invoke(this, new OnGameWinEventArgs { line = line , winnerPlayerType = winnerPlayerType });  
        
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void TriggerMatchWonRpc(PlayerType winnerPlayerType)
    {
        OnMatchWon?.Invoke(this, new OnMatchWonEventArgs
        {
            winnerPlayerType = winnerPlayerType
        });
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void ChooseNextRoundStartingPlayerRpc(
        PlayerType chosenStartingPlayer,
        RpcParams rpcParams = default)
    {
        ulong senderClientId = rpcParams.Receive.SenderClientId;

        PlayerType senderPlayerType =
            senderClientId == 0 ? PlayerType.Cross : PlayerType.Circle;

        if (senderPlayerType != playerWhoChoosesNextRound.Value)
            return;

        if (chosenStartingPlayer != PlayerType.Cross &&
            chosenStartingPlayer != PlayerType.Circle)
            return;

        if (HasMatchWinner())
            return;

        StartNextRound(chosenStartingPlayer);
    }

    private void StartNextRound(PlayerType startingPlayer)
    {
        for (int x = 0; x < playerTypeArray.GetLength(0); x++)
        {
            for (int y = 0; y < playerTypeArray.GetLength(1); y++)
            {
                playerTypeArray[x, y] = PlayerType.None;
            }
        }

        playerWhoChoosesNextRound.Value = PlayerType.None;
        currentRoundNumber.Value++;
        roundStartingPlayer.Value = startingPlayer;
        currentPlayablePlayerType.Value = startingPlayer;

        TriggerRematchRpc();
    }

    [Rpc(SendTo.Server)]
    public void RematchRpc()
    {
        for(int x = 0; x < playerTypeArray.GetLength(0); x++)
        {
            for(int y = 0; y < playerTypeArray.GetLength(1) ; y++)
            {
                playerTypeArray[x, y] = PlayerType.None;
            }
        }
        roundStartingPlayer.Value = PlayerType.Cross;
        currentPlayablePlayerType.Value = roundStartingPlayer.Value;
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void StartNewMatchRpc()
    {
        if (!HasMatchWinner())
            return;

        // Reset the board
        for (int x = 0; x < playerTypeArray.GetLength(0); x++)
        {
            for (int y = 0; y < playerTypeArray.GetLength(1); y++)
            {
                playerTypeArray[x, y] = PlayerType.None;
            }
        }

        // Reset scores     
        playerCrossScore.Value = 0;
        playerCircleScore.Value = 0;

        // Reset round selection
        playerWhoChoosesNextRound.Value = PlayerType.None;
        roundStartingPlayer.Value = PlayerType.Cross;

        currentRoundNumber.Value = 1;

        // Start the new match
        currentPlayablePlayerType.Value = PlayerType.Cross;

        TriggerRematchRpc();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void TriggerRematchRpc()
    {
        OnRematch?.Invoke(this, EventArgs.Empty);
    }

  public PlayerType GetLocalPlayerType()
  {
    return localPlayerType;
  }

  public PlayerType GetCurrentPlayablePlayerType()
  {
    return currentPlayablePlayerType.Value;
  }

  public int GetScores( out int crossScore, out int circleScore)
  {
    crossScore = playerCrossScore.Value;
    circleScore = playerCircleScore.Value;
    return 0;
  }
  
}
