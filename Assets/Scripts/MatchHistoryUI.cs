using UnityEngine;
using TMPro;
using System;
using UnityEngine.UI;

public class MatchHistoryUI : MonoBehaviour
{
    private OfflineGameManager offlineManager;
    private bool isOffline;
    [Header("Round Results")]
    [SerializeField] private TextMeshProUGUI[] roundResults;

    [SerializeField] private GameObject historyPanel;
    [SerializeField] private Button historyButton;
    [SerializeField] private Button closeHistoryButton;

    private void Start()
    {
        isOffline = UnityEngine.SceneManagement.SceneManager
            .GetActiveScene().name == "OfflineGameScene";

        if (isOffline)
        {
            offlineManager = OfflineGameManager.Instance;

            offlineManager.OnGameWin += GameManager_OnGameWin;
            offlineManager.OnGameTied += GameManager_OnGameTied;
            offlineManager.OnRematch += GameManager_OnRematch;
        }
        else
        {
            GameManager.Instance.OnGameWin += GameManager_OnGameWin;
            GameManager.Instance.OnGameTied += GameManager_OnGameTied;
            GameManager.Instance.OnRematch += GameManager_OnRematch;
        }

        historyButton.onClick.AddListener(ToggleHistory);
        historyPanel.SetActive(false);
        closeHistoryButton.onClick.AddListener(CloseHistory);

        ResetHistory();
    }

    private void ToggleHistory()
    {
        historyPanel.SetActive(!historyPanel.activeSelf);
    }

    private void CloseHistory()
    {
        historyPanel.SetActive(false);
    }

    private void GameManager_OnGameWin(
    object sender,
    GameManager.OnGameWinEventArgs e)
    {
        int roundNumber = isOffline
            ? offlineManager.CurrentRound
            : GameManager.Instance.GetCurrentRoundNumber();

        UpdateRoundResult(roundNumber, e.winnerPlayerType);
    }

    private void GameManager_OnGameTied(object sender, EventArgs e)
    {
        int roundNumber = isOffline
            ? offlineManager.CurrentRound
            : GameManager.Instance.GetCurrentRoundNumber();

        UpdateRoundResult(roundNumber, GameManager.PlayerType.None);
    }

    private void UpdateRoundResult(
        int roundNumber,
        GameManager.PlayerType winner)
    {
        int index = roundNumber - 1;

        if (index < 0 || index >= roundResults.Length)
            return;

        if (winner == GameManager.PlayerType.None)
        {
            roundResults[index].text = "ROUND " + roundNumber + " - DRAW";
        }
        else
        {
            roundResults[index].text =
                "ROUND " + roundNumber + " - " + winner + " WON";
        }
    }

    private void ResetHistory()
    {
        foreach (TextMeshProUGUI result in roundResults)
        {
            result.text = "";
        }
    }

    private void GameManager_OnRematch(object sender, EventArgs e)
    {
        int roundNumber = isOffline
            ? offlineManager.CurrentRound
            : GameManager.Instance.GetCurrentRoundNumber();

        if (roundNumber == 1)
        {
            ResetHistory();
        }
    }

    private void OnDestroy()
    {
        if (isOffline)
        {
            if (offlineManager != null)
            {
                offlineManager.OnGameWin -= GameManager_OnGameWin;
                offlineManager.OnGameTied -= GameManager_OnGameTied;
                offlineManager.OnRematch -= GameManager_OnRematch;
            }

            return;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnGameWin -= GameManager_OnGameWin;
            GameManager.Instance.OnGameTied -= GameManager_OnGameTied;
            GameManager.Instance.OnRematch -= GameManager_OnRematch;
        }
    }
}