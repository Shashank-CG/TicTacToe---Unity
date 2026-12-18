using UnityEngine;

public class QuitGameButton : MonoBehaviour
{
    [SerializeField] private GameObject quitConfirmationPanel;
    [SerializeField] private Animator popupAnimator;

    public void ShowQuitConfirmation()
    {
        quitConfirmationPanel.SetActive(true);
        popupAnimator.Play("QuitPopup_Open", 0, 0f);
    }

    public void CancelQuit()
    {
        quitConfirmationPanel.SetActive(false);
    }

    public void ConfirmQuit()
    {
        Application.Quit();
    }
}



