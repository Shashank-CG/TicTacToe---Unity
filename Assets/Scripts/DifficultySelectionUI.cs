using UnityEngine;
using UnityEngine.UI;

public class DifficultySelectionUI : MonoBehaviour
{
    [System.Serializable]
    public class DifficultyButton
    {
        public Button button;
        public Image image;
        public Sprite normalSprite;
        public Sprite selectedSprite;
    }

    [SerializeField] private DifficultyButton[] difficultyButtons;

    private int selectedDifficulty;

    private void Start()
    {
        selectedDifficulty = PlayerPrefs.GetInt("AIDifficulty", 0);

        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            int index = i;

            difficultyButtons[i].button.onClick.AddListener(() =>
            {
                SelectDifficulty(index);
            });
        }

        UpdateButtonVisuals();
    }

    private void SelectDifficulty(int difficulty)
    {
        selectedDifficulty = difficulty;

        PlayerPrefs.SetInt("AIDifficulty", selectedDifficulty);
        PlayerPrefs.Save();

        Debug.Log("Selected AI Difficulty: " + selectedDifficulty);

        UpdateButtonVisuals();
    }

    private void UpdateButtonVisuals()
    {
        for (int i = 0; i < difficultyButtons.Length; i++)
        {
            difficultyButtons[i].image.sprite =
                i == selectedDifficulty
                ? difficultyButtons[i].selectedSprite
                : difficultyButtons[i].normalSprite;
        }
    }
}

