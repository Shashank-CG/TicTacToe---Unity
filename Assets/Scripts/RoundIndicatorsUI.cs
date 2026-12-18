using UnityEngine;
using UnityEngine.UI;
using System;

public class RoundIndicatorsUI : MonoBehaviour
{
    [Header("Cross Indicators")]
    [SerializeField] private Image[] crossIndicators;

    [Header("Circle Indicators")]
    [SerializeField] private Image[] circleIndicators;

    [Header("Indicator Colors")]
    [SerializeField] private Color emptyColor = Color.white;
    [SerializeField] private Color filledColor = Color.yellow;

    private OfflineGameManager offlineManager;
    private bool isOffline;

    private void Start()
    {
        isOffline = UnityEngine.SceneManagement.SceneManager
            .GetActiveScene().name == "OfflineGameScene";

        if (isOffline)
        {
            offlineManager = OfflineGameManager.Instance;

            offlineManager.OnScoreChanged += GameManager_OnScoreChanged;
            offlineManager.OnRematch += GameManager_OnRematch;
        }
        else
        {
            GameManager.Instance.OnScoreChanged += GameManager_OnScoreChanged;
            GameManager.Instance.OnRematch += GameManager_OnRematch;
        }

        UpdateIndicators();
    }
    private void GameManager_OnScoreChanged(object sender, EventArgs e)
    {
        UpdateIndicators();
    }

    private void GameManager_OnRematch(object sender, EventArgs e)
    {
        UpdateIndicators();
    }

    private void UpdateIndicators()
    {
        int crossScore;
        int circleScore;
        int requiredWins;

        if (isOffline)
        {
            GameManager.PlayerType humanType =
                (GameManager.PlayerType)PlayerPrefs.GetInt("OfflinePlayerType", 1);

            if (humanType == GameManager.PlayerType.Cross)
            {
                crossScore = offlineManager.HumanScore;
                circleScore = offlineManager.AIScore;
            }
            else
            {
                crossScore = offlineManager.AIScore;
                circleScore = offlineManager.HumanScore;
            }

            int matchFormat = PlayerPrefs.GetInt("OfflineMatchFormat", 0);
            requiredWins = matchFormat == 0 ? 2 : 3;
        }
        else
        {
            GameManager.Instance.GetScores(
                out crossScore,
                out circleScore
            );

            requiredWins =
                GameManager.Instance.GetMatchType() == GameManager.MatchType.BestOf3
                ? 2 : 3;
        }

        UpdateIndicatorGroup(crossIndicators, crossScore, requiredWins);
        UpdateIndicatorGroup(circleIndicators, circleScore, requiredWins);
    }

    private void UpdateIndicatorGroup(
        Image[] indicators,
        int score,
        int requiredWins)
    {
        for (int i = 0; i < indicators.Length; i++)
        {
            indicators[i].gameObject.SetActive(i < requiredWins);

            if (i < requiredWins)
            {
                indicators[i].color =
                    i < score ? filledColor : emptyColor;
            }
        }
    }

    private void OnDestroy()
    {
        if (isOffline)
        {
            if (offlineManager != null)
            {
                offlineManager.OnScoreChanged -= GameManager_OnScoreChanged;
                offlineManager.OnRematch -= GameManager_OnRematch;
            }

            return;
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnScoreChanged -= GameManager_OnScoreChanged;
            GameManager.Instance.OnRematch -= GameManager_OnRematch;
        }
    }
}
