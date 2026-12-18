using UnityEngine;
using UnityEngine.UI;

public class OfflineGameOverUI : MonoBehaviour
{
    [Header("Result Banner")]
    [SerializeField] private Image resultBannerImage;
    [SerializeField] private Sprite roundWinSprite;
    [SerializeField] private Sprite roundLoseSprite;
    [SerializeField] private Sprite tieSprite;
    [SerializeField] private GameObject darkOverlay;
    [SerializeField] private Sprite matchWonSprite;
    [SerializeField] private Sprite matchLostSprite;

    [Header("Buttons")]
    [SerializeField] private Button nextRoundButton;
    [SerializeField] private Button rematchButton;

    private GameManager.PlayerType humanPlayerType;

    private void Awake()
    {
        humanPlayerType = (GameManager.PlayerType)
            PlayerPrefs.GetInt("OfflinePlayerType", 1);

        nextRoundButton.onClick.AddListener(() =>
        {
            OfflineGameManager.Instance.ResetRound();
        });

        rematchButton.onClick.AddListener(() =>
        {
            OfflineGameManager.Instance.ResetRound();
        });

        nextRoundButton.gameObject.SetActive(false);
        rematchButton.gameObject.SetActive(false);
    }

    private void Start()
    {
        OfflineGameManager.Instance.OnGameWin += OnGameWin;
        OfflineGameManager.Instance.OnGameTied += OnGameTied;
        OfflineGameManager.Instance.OnRematch += OnRematch;

        Hide();
    }

    private void OnGameWin(
        object sender,
        GameManager.OnGameWinEventArgs e)
    {
        bool humanWon = e.winnerPlayerType == humanPlayerType;
        bool matchOver = OfflineGameManager.Instance.IsMatchOver;

        if (matchOver)
        {
            resultBannerImage.sprite = humanWon
                ? matchWonSprite
                : matchLostSprite;

            nextRoundButton.gameObject.SetActive(false);
            rematchButton.gameObject.SetActive(true);
        }
        else
        {
            resultBannerImage.sprite = humanWon
                ? roundWinSprite
                : roundLoseSprite;

            nextRoundButton.gameObject.SetActive(true);
            rematchButton.gameObject.SetActive(false);
        }

        Show();
    }

    private void OnGameTied(object sender, System.EventArgs e)
    {
        resultBannerImage.sprite = tieSprite;

        nextRoundButton.gameObject.SetActive(true);
        rematchButton.gameObject.SetActive(false);

        Show();
    }

    private void OnRematch(object sender, System.EventArgs e)
    {
        nextRoundButton.gameObject.SetActive(false);
        rematchButton.gameObject.SetActive(false);

        Hide();
    }

    private void Show()
    {
        darkOverlay.SetActive(true);
        gameObject.SetActive(true);
    }

    private void Hide()
    {
        darkOverlay.SetActive(false);
        gameObject.SetActive(false);
    }
}

