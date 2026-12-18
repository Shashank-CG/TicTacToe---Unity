using UnityEngine;

public class SoundManager : MonoBehaviour
{
    [SerializeField] private Transform objectPlacedSFXPrefab;
    [SerializeField] private Transform winSFXPrefab;
    [SerializeField] private Transform loseSFXPrefab;

    private void Start()
    {
        GameManager.Instance.OnObjectPlaced += GameManager_OnObjectPlaced;
        GameManager.Instance.OnGameWin += GameManager_OnGameWin;
    }

    private void GameManager_OnGameWin(object sender, GameManager.OnGameWinEventArgs e)
    {
        if (e.winnerPlayerType == GameManager.Instance.GetLocalPlayerType())
        {
            Transform SFXTransform = Instantiate(winSFXPrefab);        
            Destroy(SFXTransform.gameObject, 5f);
        }
        else
        {
            Transform SFXTransform = Instantiate(loseSFXPrefab);        
            Destroy(SFXTransform.gameObject, 5f);
        }
    }
    private void GameManager_OnObjectPlaced(object sender, System.EventArgs e)
    {
        Transform SFXTransform = Instantiate(objectPlacedSFXPrefab);        
        Destroy(SFXTransform.gameObject, 5f);
    }
}
