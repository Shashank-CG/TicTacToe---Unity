using UnityEngine;
using TMPro;
using Unity.Services.Lobbies.Models;
using UnityEngine.SceneManagement;

public class PlayerUI : MonoBehaviour
{
    [SerializeField] private GameObject crossArrow;
    [SerializeField] private GameObject circleArrow;

    [SerializeField] private TextMeshProUGUI playerCrossScoreText;
    [SerializeField] private TextMeshProUGUI playerCircleScoreText;
    [SerializeField] private Animator crossScoreAnimator;
    [SerializeField] private Animator circleScoreAnimator;
    private int previousCrossScore;
    private int previousCircleScore;

    [SerializeField] private TextMeshProUGUI crossPlayerNameText;
    [SerializeField] private TextMeshProUGUI circlePlayerNameText;

    private GameManager gameManager;    
    private OfflineGameManager offlineGameManager;
    private bool isOffline;

    private void Awake()
    {
        if (SceneManager.GetActiveScene().name == "OfflineGameScene")
        return;
        crossArrow.SetActive(false);
        circleArrow.SetActive(false);

        playerCrossScoreText.text = "0";
        playerCircleScoreText.text = "0";
    }

    private void Start()
    {
        Debug.Log("PLAYER UI SCRIPT IS RUNNING");

        isOffline = SceneManager.GetActiveScene().name == "OfflineGameScene";

        if (isOffline)
        {
            offlineGameManager = OfflineGameManager.Instance;

            offlineGameManager.OnScoreChanged += GameManager_OnScoreChanged;
            crossArrow.SetActive(false);
            circleArrow.SetActive(false);

            GameManager.PlayerType humanType =
            (GameManager.PlayerType)PlayerPrefs.GetInt("OfflinePlayerType", 1);

            if (humanType == GameManager.PlayerType.Cross)
            {
                crossPlayerNameText.text = "YOU";
                circlePlayerNameText.text = "AI";
            }
            else
            {
                crossPlayerNameText.text = "AI";
                circlePlayerNameText.text = "YOU";
            }
            return;
        }

        gameManager = GameManager.Instance;

        gameManager.OnGameStarted += GameManager_OnGameStarted;
        gameManager.OnCurrentPlayablePlayerTypeChanged += GameManager_OnCurrentPlayablePlayerTypeChanged;
        gameManager.OnScoreChanged += GameManager_OnScoreChanged;

        UpdatePlayerNames();
        UpdateCurrentArrow();

        GameManager.Instance.GetScores(
            out previousCrossScore,
            out previousCircleScore
        );
    }

    private void OnDestroy()
    {
        if (isOffline)
        {
            if (offlineGameManager != null)
                offlineGameManager.OnScoreChanged -= GameManager_OnScoreChanged;

            return;
        }

        if (gameManager == null)
            return;

        gameManager.OnGameStarted -= GameManager_OnGameStarted;
        gameManager.OnCurrentPlayablePlayerTypeChanged -= GameManager_OnCurrentPlayablePlayerTypeChanged;
        gameManager.OnScoreChanged -= GameManager_OnScoreChanged;
    }

   private void GameManager_OnScoreChanged(object sender, System.EventArgs e)
    {
        int crossScore;
        int circleScore;

        if (isOffline)
        {
            GameManager.PlayerType humanType =
                (GameManager.PlayerType)PlayerPrefs.GetInt("OfflinePlayerType", 1);

            if (humanType == GameManager.PlayerType.Cross)
            {
                crossScore = offlineGameManager.HumanScore;
                circleScore = offlineGameManager.AIScore;
            }
            else
            {
                crossScore = offlineGameManager.AIScore;
                circleScore = offlineGameManager.HumanScore;
            }
        }
        else
        {
            GameManager.Instance.GetScores(out crossScore, out circleScore);
        }

        playerCrossScoreText.text = crossScore.ToString();
        playerCircleScoreText.text = circleScore.ToString();

        if (crossScore > previousCrossScore)
            crossScoreAnimator.Play("CrossScorePop", 0, 0f);

        if (circleScore > previousCircleScore)
            circleScoreAnimator.Play("CircleScorePop", 0, 0f);

        previousCrossScore = crossScore;
        previousCircleScore = circleScore;
    }
    private void GameManager_OnCurrentPlayablePlayerTypeChanged(object sender, System.EventArgs e)
    {
        UpdateCurrentArrow();
    }

    private void GameManager_OnGameStarted(object sender, System.EventArgs e)
    {
        Debug.Log("GAME STARTED EVENT RECEIVED BY PLAYER UI");

        playerCrossScoreText.text = "Score:0";
        playerCircleScoreText.text = "Score:0";

        UpdatePlayerNames();
        UpdateCurrentArrow();
    }

    private void UpdatePlayerNames()
    {
        Debug.Log("UPDATE PLAYER NAMES WAS CALLED");

        Lobby lobby = LobbyManager.Instance.GetJoinedLobby();

        if (lobby == null)
        {
            Debug.LogError("No joined lobby found!");
            return;
        }

        Debug.Log("Lobby Host ID: " + lobby.HostId);

        foreach (Player player in lobby.Players)
        {
            Debug.Log("Player ID: " + player.Id);

            if (player.Data == null)
            {
                Debug.LogError("Player data is NULL!");
                continue;
            }

            foreach (var data in player.Data)
            {
                Debug.Log("Player Data: " + data.Key + " = " + data.Value.Value);
            }

            if (player.Data.TryGetValue(
                LobbyManager.KEY_PLAYER_NAME,
                out PlayerDataObject nameData))
            {
                Debug.Log("FOUND PLAYER NAME: " + nameData.Value);

                if (player.Id == lobby.HostId)
                    crossPlayerNameText.text = nameData.Value;
                else
                    circlePlayerNameText.text = nameData.Value;
            }
            else
            {
                Debug.LogError("PlayerName key not found for: " + player.Id);
            }
        }
    }

    private void UpdateCurrentArrow()
    {
        if (GameManager.Instance.GetCurrentPlayablePlayerType() == GameManager.PlayerType.Cross)
        {
            crossArrow.SetActive(true);
            circleArrow.SetActive(false);
        }
        else
        {
            crossArrow.SetActive(false);
            circleArrow.SetActive(true);
        }
    }
}

