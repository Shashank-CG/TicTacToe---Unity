using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class GameOverUI : MonoBehaviour
{
    [Header("Result Banner")]
    [SerializeField] private Image resultBannerImage;
    [SerializeField] private Sprite RoundWonSprite;
    [SerializeField] private Sprite RoundLostSprite;
    [SerializeField] private Sprite tieSprite;
    [SerializeField] private GameObject darkOverlay;   
    [SerializeField] private Sprite matchWonSprite;
    [SerializeField] private Sprite matchLostSprite;     

    [Header("Buttons")]
    [SerializeField] private Button rematchButton;
    
    [Header("Next Round Choice")]
    [SerializeField] private GameObject nextRoundChoicePanel;
    [SerializeField] private Button playFirstButton;
    [SerializeField] private Button giveFirstMoveButton;
    [SerializeField] private TextMeshProUGUI waitingText;

    private bool isRoundOver;
        private bool isMatchOver;

    private void Awake()
    {
        if (SceneManager.GetActiveScene().name == "OfflineGameScene")
        return;
        playFirstButton.onClick.AddListener(() =>
        {
            GameManager.Instance.ChooseNextRoundStartingPlayerRpc(
                GameManager.Instance.GetLocalPlayerType()
            );
        });

        giveFirstMoveButton.onClick.AddListener(() =>
        {
            GameManager.Instance.ChooseNextRoundStartingPlayerRpc(
                GameManager.Instance.GetLocalPlayerType() ==
                GameManager.PlayerType.Cross
                    ? GameManager.PlayerType.Circle
                    : GameManager.PlayerType.Cross
            );
        });

        rematchButton.onClick.AddListener(() =>
        {
            GameManager.Instance.StartNewMatchRpc();
        });

        nextRoundChoicePanel.SetActive(false);
        rematchButton.gameObject.SetActive(false);
    }

    private void Start()
    {
        GameManager.Instance.OnGameWin += GameManager_OnGameWin;
        GameManager.Instance.OnRematch += GameManager_OnRematch;
        GameManager.Instance.OnGameTied += GameManager_OnGameTie;
        GameManager.Instance.OnMatchWon += GameManager_OnMatchWon;
        GameManager.Instance.OnNextRoundChooserChanged +=
        GameManager_OnNextRoundChooserChanged;

        Hide();
    }

    private void GameManager_OnNextRoundChooserChanged(
    object sender,
    System.EventArgs e)
    {
        UpdateNextRoundChoiceUI();
    }

    private void UpdateNextRoundChoiceUI()      
    {
        if (isMatchOver)
            return;

            if (GameManager.Instance.GetPlayerWhoChoosesNextRound()
            == GameManager.PlayerType.None)
        {
            nextRoundChoicePanel.SetActive(false);
            return;
        }

        isRoundOver = true;

        bool isLocalPlayerChooser =
            GameManager.Instance.IsLocalPlayerNextRoundChooser();

        nextRoundChoicePanel.SetActive(true);

        playFirstButton.gameObject.SetActive(isLocalPlayerChooser);
        giveFirstMoveButton.gameObject.SetActive(isLocalPlayerChooser);

        waitingText.gameObject.SetActive(!isLocalPlayerChooser);
    }

    private void GameManager_OnMatchWon(
    object sender,
    GameManager.OnMatchWonEventArgs e)
    {
        isMatchOver = true;

        nextRoundChoicePanel.SetActive(false);
        rematchButton.gameObject.SetActive(true);

        if (e.winnerPlayerType == GameManager.Instance.GetLocalPlayerType())
        {
            resultBannerImage.sprite = matchWonSprite;
        }
        else
        {
            resultBannerImage.sprite = matchLostSprite;
        }

        Show();
    }

    private void GameManager_OnGameTie(object sender, System.EventArgs e)
    {
        resultBannerImage.sprite = tieSprite;
        Show();
        UpdateNextRoundChoiceUI();
    }
    
    private void GameManager_OnRematch(object sender, System.EventArgs e)
    {
        rematchButton.gameObject.SetActive(false);
        isMatchOver = false;
        isRoundOver = false;
        Hide();
    }

    private void GameManager_OnGameWin(object sender, GameManager.OnGameWinEventArgs e)
    {
        if (e.winnerPlayerType == GameManager.Instance.GetLocalPlayerType())
        {
            resultBannerImage.sprite = RoundWonSprite;
        }
        else
        {
            resultBannerImage.sprite = RoundLostSprite;
        }

        Show();
        UpdateNextRoundChoiceUI();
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

