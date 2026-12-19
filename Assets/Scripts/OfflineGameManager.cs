using UnityEngine;
using System;
using System.Collections.Generic;

public class OfflineGameManager : MonoBehaviour
{
    private GameManager.PlayerType humanPlayerType;
    private GameManager.PlayerType aiPlayerType;
    private GameManager.PlayerType currentPlayablePlayerType;
    private int aiDifficulty;
    public static OfflineGameManager Instance { get; private set; }

    public event EventHandler<GameManager.OnCLickedOnGridPositionEventArgs> OnClickedOnGridPosition;
    public event EventHandler<GameManager.OnGameWinEventArgs> OnGameWin;
    public event EventHandler OnRematch;
    public event EventHandler OnGameTied;
    public event EventHandler OnScoreChanged;

    private GameManager.PlayerType[,] playerTypeArray;
    private List<GameManager.Line> lineList;

    private bool isGameOver;
    private int humanScore;
    private int aiScore;

    private int currentRound = 1;
    private int winsRequired;

    private bool isMatchOver;

    public int HumanScore => humanScore;
    public int AIScore => aiScore;
    public int CurrentRound => currentRound;
    public bool IsMatchOver => isMatchOver;

    private void Awake()
    {
        Instance = this;

        playerTypeArray = new GameManager.PlayerType[3, 3];

        lineList = new List<GameManager.Line>
        {
            // Horizontal
            new GameManager.Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) }, centreGridPosition = new Vector2Int(1, 0), orientation = GameManager.Orientation.Horizontal },
            new GameManager.Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) }, centreGridPosition = new Vector2Int(1, 1), orientation = GameManager.Orientation.Horizontal },
            new GameManager.Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(2, 2) }, centreGridPosition = new Vector2Int(1, 2), orientation = GameManager.Orientation.Horizontal },

            // Vertical
            new GameManager.Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) }, centreGridPosition = new Vector2Int(0, 1), orientation = GameManager.Orientation.Vertical },
            new GameManager.Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(1, 2) }, centreGridPosition = new Vector2Int(1, 1), orientation = GameManager.Orientation.Vertical },
            new GameManager.Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(2, 0), new Vector2Int(2, 1), new Vector2Int(2, 2) }, centreGridPosition = new Vector2Int(2, 1), orientation = GameManager.Orientation.Vertical },

            // Diagonal
            new GameManager.Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 0), new Vector2Int(1, 1), new Vector2Int(2, 2) }, centreGridPosition = new Vector2Int(1, 1), orientation = GameManager.Orientation.DiagonalA },
            new GameManager.Line { gridVector2IntList = new List<Vector2Int> { new Vector2Int(0, 2), new Vector2Int(1, 1), new Vector2Int(2, 0) }, centreGridPosition = new Vector2Int(1, 1), orientation = GameManager.Orientation.DiagonalB }
        };
    }

    private void Start()
    {
        humanPlayerType = (GameManager.PlayerType)
            PlayerPrefs.GetInt("OfflinePlayerType", 1);

        aiPlayerType = humanPlayerType == GameManager.PlayerType.Cross
            ? GameManager.PlayerType.Circle
            : GameManager.PlayerType.Cross;

        aiDifficulty = PlayerPrefs.GetInt("AIDifficulty", 0);

        int matchFormat = PlayerPrefs.GetInt("OfflineMatchFormat", 0);
        Debug.Log("AI Difficulty Loaded: " + aiDifficulty);

        winsRequired = matchFormat == 0 ? 2 : 3;

        humanScore = 0;
        aiScore = 0;
        currentRound = 1;   
        isMatchOver = false;

        Debug.Log("Match Format: " + matchFormat);
        Debug.Log("Wins Required: " + winsRequired);

        int firstTurn = PlayerPrefs.GetInt("OfflineFirstTurn", 0);

        if (firstTurn == 0)
        {
            currentPlayablePlayerType = humanPlayerType;
        }
        else
        {
            currentPlayablePlayerType = aiPlayerType;
        }

        Debug.Log("Human: " + humanPlayerType);
        Debug.Log("AI: " + aiPlayerType);
        Debug.Log("AI Difficulty: " + aiDifficulty);

        if (currentPlayablePlayerType == aiPlayerType)
        {
           Invoke(nameof(PerformAIMove), 0.6f);
        }
    }

    public void TryMakeHumanMove(int x, int y)
    {
        if (isGameOver)
            return;

        if (currentPlayablePlayerType != humanPlayerType)
            return;

        if (playerTypeArray[x, y] != GameManager.PlayerType.None)
            return;

        MakeMove(x, y, humanPlayerType);

       if (!isGameOver)
        {
            currentPlayablePlayerType = aiPlayerType;
            Invoke(nameof(PerformAIMove), 0.6f);
        }
    }

    private bool TryFindWinningMove(
    GameManager.PlayerType playerType,
    out Vector2Int winningPosition)
    {
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                if (playerTypeArray[x, y] != GameManager.PlayerType.None)
                    continue;

                playerTypeArray[x, y] = playerType;

                bool isWinningMove = false;

                foreach (GameManager.Line line in lineList)
                {
                    GameManager.PlayerType a = playerTypeArray[
                        line.gridVector2IntList[0].x,
                        line.gridVector2IntList[0].y];

                    GameManager.PlayerType b = playerTypeArray[
                        line.gridVector2IntList[1].x,
                        line.gridVector2IntList[1].y];

                    GameManager.PlayerType c = playerTypeArray[
                        line.gridVector2IntList[2].x,
                        line.gridVector2IntList[2].y];

                    if (a == playerType && b == playerType && c == playerType)
                    {
                        isWinningMove = true;
                        break;
                    }
                }

                playerTypeArray[x, y] = GameManager.PlayerType.None;

                if (isWinningMove)
                {
                    winningPosition = new Vector2Int(x, y);
                    return true;
                }
            }
        }

        winningPosition = Vector2Int.zero;
        return false;
    }

    private GameManager.PlayerType GetBoardWinner()
    {
        foreach (GameManager.Line line in lineList)
        {
            GameManager.PlayerType a = playerTypeArray[
                line.gridVector2IntList[0].x,
                line.gridVector2IntList[0].y];

            GameManager.PlayerType b = playerTypeArray[
                line.gridVector2IntList[1].x,
                line.gridVector2IntList[1].y];

            GameManager.PlayerType c = playerTypeArray[
                line.gridVector2IntList[2].x,
                line.gridVector2IntList[2].y];

            if (a != GameManager.PlayerType.None &&
                a == b && b == c)
            {
                return a;
            }
        }

        return GameManager.PlayerType.None;
    }

    private bool IsBoardFull()
    {
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                if (playerTypeArray[x, y] == GameManager.PlayerType.None)
                {
                    return false;
                }
            }
        }

        return true;
    }

    private int Minimax(bool isMaximizing)
    {
        GameManager.PlayerType winner = GetBoardWinner();

        if (winner == aiPlayerType)
            return 10;

        if (winner == humanPlayerType)
            return -10;

        if (IsBoardFull())
            return 0;

        if (isMaximizing)
        {
            int bestScore = int.MinValue;

            for (int x = 0; x < 3; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    if (playerTypeArray[x, y] == GameManager.PlayerType.None)
                    {
                        playerTypeArray[x, y] = aiPlayerType;

                        int score = Minimax(false);

                        playerTypeArray[x, y] = GameManager.PlayerType.None;

                        bestScore = Mathf.Max(score, bestScore);
                    }
                }
            }

            return bestScore;
        }
        else
        {
            int bestScore = int.MaxValue;

            for (int x = 0; x < 3; x++)
            {
                for (int y = 0; y < 3; y++)
                {
                    if (playerTypeArray[x, y] == GameManager.PlayerType.None)
                    {
                        playerTypeArray[x, y] = humanPlayerType;

                        int score = Minimax(true);

                        playerTypeArray[x, y] = GameManager.PlayerType.None;

                        bestScore = Mathf.Min(score, bestScore);
                    }
                }
            }

            return bestScore;
        }
    }

    private void PerformAIMove()
    {
        if (isGameOver)
            return;

        List<Vector2Int> availablePositions = new List<Vector2Int>();

        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                if (playerTypeArray[x, y] == GameManager.PlayerType.None)
                {
                    availablePositions.Add(new Vector2Int(x, y));
                }
            }
        }

        if (availablePositions.Count == 0)
            return;

        Vector2Int chosenPosition = Vector2Int.zero;
        bool foundMove = false;

        // Hard difficulty
        if (aiDifficulty == 2)
        {
            int bestScore = int.MinValue;

            foreach (Vector2Int position in availablePositions)
            {
                playerTypeArray[position.x, position.y] = aiPlayerType;

                int score = Minimax(false);

                playerTypeArray[position.x, position.y] =
                    GameManager.PlayerType.None;

                if (score > bestScore)
                {
                    bestScore = score;
                    chosenPosition = position;
                    foundMove = true;
                }
            }
        }

        // Medium difficulty
        if (aiDifficulty == 1)
        {
            // First, check if AI can win.
            if (TryFindWinningMove(aiPlayerType, out chosenPosition))
            {
                foundMove = true;
            }
            // Otherwise, block the human from winning.
            else if (TryFindWinningMove(humanPlayerType, out chosenPosition))
            {
                foundMove = true;
            }
        }

        // If no strategic move is found, choose randomly.
        if (!foundMove)
        {
            int randomIndex = UnityEngine.Random.Range(
                0, availablePositions.Count);

            chosenPosition = availablePositions[randomIndex];
        }

        MakeMove(chosenPosition.x, chosenPosition.y, aiPlayerType);

        if (!isGameOver)
        {
            currentPlayablePlayerType = humanPlayerType;
        }
    }

    public void MakeMove(int x, int y, GameManager.PlayerType playerType)
    {
        if (isGameOver)
        return;
        
        if (playerTypeArray[x, y] != GameManager.PlayerType.None)
            return;

        playerTypeArray[x, y] = playerType;

        OnClickedOnGridPosition?.Invoke(
            this,
            new GameManager.OnCLickedOnGridPositionEventArgs
            {
                x = x,
                y = y,
                playerType = playerType
            }
        );
        if (!CheckWinner())
        {
            CheckDraw();
        }
    }

  private bool CheckWinner()
    {
        for (int i = 0; i < lineList.Count; i++)
        {
            GameManager.Line line = lineList[i];

            GameManager.PlayerType a = playerTypeArray[
                line.gridVector2IntList[0].x,
                line.gridVector2IntList[0].y];

            GameManager.PlayerType b = playerTypeArray[
                line.gridVector2IntList[1].x,
                line.gridVector2IntList[1].y];

            GameManager.PlayerType c = playerTypeArray[
                line.gridVector2IntList[2].x,
                line.gridVector2IntList[2].y];

            if (a != GameManager.PlayerType.None &&
                a == b && b == c)
            {
                isGameOver = true;

                // Update scores
                if (a == humanPlayerType)
                {
                    humanScore++;
                }
                else if (a == aiPlayerType)
                {
                    aiScore++;
                }
                OnScoreChanged?.Invoke(this, EventArgs.Empty);

                Debug.Log("Human Score: " + humanScore);
                Debug.Log("AI Score: " + aiScore);

                // Check whether the match is over
                if (humanScore >= winsRequired ||
                    aiScore >= winsRequired)
                {
                    isMatchOver = true;

                    Debug.Log("MATCH OVER!");
                    Debug.Log("Final Human Score: " + humanScore);
                    Debug.Log("Final AI Score: " + aiScore);
                    Debug.Log("IsMatchOver: " + isMatchOver);
                }
                OnGameWin?.Invoke(
                    this,
                    new GameManager.OnGameWinEventArgs
                    {
                        line = line,
                        winnerPlayerType = a
                    });

                return true;
            }
        }

        return false;
    }

    private void CheckDraw()
    {
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                if (playerTypeArray[x, y] == GameManager.PlayerType.None)
                    return;
            }
        }
        isGameOver = true;
        OnGameTied?.Invoke(this, EventArgs.Empty);
    }

    public void ResetRound()
    {
        if (isMatchOver)
        {
            // Start a completely new match
            humanScore = 0;
            aiScore = 0;
            currentRound = 1;
            isMatchOver = false;
            OnScoreChanged?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            // Continue to the next round
            currentRound++;
        }

        playerTypeArray = new GameManager.PlayerType[3, 3];

        isGameOver = false;

        OnRematch?.Invoke(this, EventArgs.Empty);

       int firstTurn = PlayerPrefs.GetInt("OfflineFirstTurn", 0);

        currentPlayablePlayerType = firstTurn == 0
            ? humanPlayerType
            : aiPlayerType;

        // Let the AI start if selected
        if (currentPlayablePlayerType == aiPlayerType)
        {
            Invoke(nameof(PerformAIMove), 0.6f);
        }
    }
    // Learning Git - first practical change
    // Testing changes on a separate Git branch
}
