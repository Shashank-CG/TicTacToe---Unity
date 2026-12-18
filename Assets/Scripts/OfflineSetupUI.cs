using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class OfflineSetupUI : MonoBehaviour
{
    [Header("Player Selection")]
    [SerializeField] private Button crossButton;
    [SerializeField] private Button circleButton;
    [SerializeField] private Sprite crossNormalSprite;
    [SerializeField] private Sprite crossSelectedSprite;
    [SerializeField] private Sprite circleNormalSprite;
    [SerializeField] private Sprite circleSelectedSprite;

    [Header("First Turn Selection")]
    [SerializeField] private Button youFirstButton;
    [SerializeField] private Button aiFirstButton;
    [SerializeField] private Sprite youFirstNormalSprite;
    [SerializeField] private Sprite youFirstSelectedSprite;
    [SerializeField] private Sprite aiFirstNormalSprite;
    [SerializeField] private Sprite aiFirstSelectedSprite;

    [Header("Other Settings")]
    [SerializeField] private Button startButton;
    [SerializeField] private Button bestOf3Button;
    [SerializeField] private Button bestOf5Button;

    [Header("Match Format Sprites")]
    [SerializeField] private Sprite bestOf3NormalSprite;
    [SerializeField] private Sprite bestOf3SelectedSprite;
    [SerializeField] private Sprite bestOf5NormalSprite;
    [SerializeField] private Sprite bestOf5SelectedSprite;

    private int selectedMatchFormat;
    private GameManager.PlayerType selectedPlayer;
    private int selectedFirstTurn;

    private void Start()
    {
        selectedMatchFormat = PlayerPrefs.GetInt("OfflineMatchFormat", 0);

        bestOf3Button.onClick.AddListener(SelectBestOf3);
        bestOf5Button.onClick.AddListener(SelectBestOf5);

        UpdateMatchFormatVisuals();
        selectedPlayer = GameManager.PlayerType.None;

        selectedFirstTurn = PlayerPrefs.GetInt("OfflineFirstTurn", 0);

        startButton.interactable = false;

        crossButton.onClick.AddListener(SelectCross);
        circleButton.onClick.AddListener(SelectCircle);

        youFirstButton.onClick.AddListener(SelectYouFirst);
        aiFirstButton.onClick.AddListener(SelectAIFirst);

        startButton.onClick.AddListener(StartGame);

        UpdateFirstTurnVisuals();
    }

    private void SelectBestOf3()
    {
        selectedMatchFormat = 0;
        UpdateMatchFormatVisuals();
    }

    private void SelectBestOf5()
    {
        selectedMatchFormat = 1;
        UpdateMatchFormatVisuals();
    }

    private void UpdateMatchFormatVisuals()
    {
        bestOf3Button.GetComponent<Image>().sprite =
            selectedMatchFormat == 0 ? bestOf3SelectedSprite : bestOf3NormalSprite;

        bestOf5Button.GetComponent<Image>().sprite =
            selectedMatchFormat == 1 ? bestOf5SelectedSprite : bestOf5NormalSprite;
    }

    private void SelectCross()
    {
        selectedPlayer = GameManager.PlayerType.Cross;
        UpdatePlayerSelectionVisuals();
        UpdateStartButton();
    }

    private void SelectCircle()
    {
        selectedPlayer = GameManager.PlayerType.Circle;
        UpdatePlayerSelectionVisuals();
        UpdateStartButton();
    }

    private void SelectYouFirst()
    {
        selectedFirstTurn = 0;
        UpdateFirstTurnVisuals();
    }

    private void SelectAIFirst()
    {
        selectedFirstTurn = 1;
        UpdateFirstTurnVisuals();
    }

    private void UpdatePlayerSelectionVisuals()
    {
        crossButton.GetComponent<Image>().sprite =
            selectedPlayer == GameManager.PlayerType.Cross
            ? crossSelectedSprite
            : crossNormalSprite;

        circleButton.GetComponent<Image>().sprite =
            selectedPlayer == GameManager.PlayerType.Circle
            ? circleSelectedSprite
            : circleNormalSprite;
    }

    private void UpdateFirstTurnVisuals()
    {
        youFirstButton.GetComponent<Image>().sprite =
            selectedFirstTurn == 0
            ? youFirstSelectedSprite
            : youFirstNormalSprite;

        aiFirstButton.GetComponent<Image>().sprite =
            selectedFirstTurn == 1
            ? aiFirstSelectedSprite
            : aiFirstNormalSprite;
    }

    private void UpdateStartButton()
    {
        startButton.interactable =
            selectedPlayer != GameManager.PlayerType.None;
    }

    public void GoBack()
    {
        SceneManager.LoadScene("GameModeScene");
    }

    private void StartGame()
    {
        if (selectedPlayer == GameManager.PlayerType.None)
            return;

        PlayerPrefs.SetInt("OfflinePlayerType", (int)selectedPlayer);
        PlayerPrefs.SetInt("OfflineFirstTurn", selectedFirstTurn);
        PlayerPrefs.SetInt("OfflineMatchFormat", selectedMatchFormat);

        PlayerPrefs.Save();

        SceneManager.LoadScene("OfflineGameScene");
    }
}

