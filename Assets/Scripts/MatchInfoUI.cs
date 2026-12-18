using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MatchInfoUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI matchInfoText;

    private OfflineGameManager offlineManager;
    private bool isOffline;

    private void Start()
    {
        isOffline = SceneManager.GetActiveScene().name == "OfflineGameScene";

        if (isOffline)
        {
            offlineManager = OfflineGameManager.Instance;
            offlineManager.OnRematch += OnRematch;
        }
        else
        {
            GameManager.Instance.OnRematch += OnRematch;
        }

        UpdateMatchInfo();
    }

    private void OnRematch(object sender, System.EventArgs e)
    {
        UpdateMatchInfo();
    }

    private void UpdateMatchInfo()
    {
        if (isOffline)
        {
            int matchFormat = PlayerPrefs.GetInt("OfflineMatchFormat", 0);

            string matchTypeText = matchFormat == 0
                ? "BEST OF 3"
                : "BEST OF 5";

            int roundNumber = offlineManager.CurrentRound;

            matchInfoText.text = matchTypeText + "  •  ROUND " + roundNumber;
        }
        else
        {
            GameManager.MatchType matchType = GameManager.Instance.GetMatchType();
            int roundNumber = GameManager.Instance.GetCurrentRoundNumber();

            string matchTypeText = matchType == GameManager.MatchType.BestOf3
                ? "BEST OF 3"
                : "BEST OF 5";

            matchInfoText.text = matchTypeText + "  •  ROUND " + roundNumber;
        }
    }

    private void OnDestroy()
    {
        if (isOffline && offlineManager != null)
        {
            offlineManager.OnRematch -= OnRematch;
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.OnRematch -= OnRematch;
        }
    }
}

