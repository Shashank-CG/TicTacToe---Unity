using UnityEngine;
using System.Collections.Generic;

public class OfflineGameVisualManager : MonoBehaviour
{
    private const float GRID_CELL_SIZE = 2.03f;

    [SerializeField] private Transform crossPrefab;
    [SerializeField] private Transform circlePrefab;
    [SerializeField] private Transform lineCompletePrefab;

    private List<GameObject> visualGameObjectList;

    private void Awake()
    {
        visualGameObjectList = new List<GameObject>();
    }

    private void Start()
    {
        OfflineGameManager.Instance.OnClickedOnGridPosition +=
            OfflineGameManager_OnClickedOnGridPosition;

        OfflineGameManager.Instance.OnGameWin +=
            OfflineGameManager_OnGameWin;

        OfflineGameManager.Instance.OnRematch +=
            OfflineGameManager_OnRematch;
    }

    private void OfflineGameManager_OnRematch(
    object sender,
    System.EventArgs e)
    {
        ClearVisuals();
    }
        
    private void OfflineGameManager_OnClickedOnGridPosition(
    object sender,
    GameManager.OnCLickedOnGridPositionEventArgs e)
    {
        Transform prefab = e.playerType switch
        {
            GameManager.PlayerType.Cross => crossPrefab,
            GameManager.PlayerType.Circle => circlePrefab,
            _ => null
        };

        if (prefab == null)
        {
            Debug.LogError("Symbol prefab is missing!");
            return;
        }

        Transform spawnedTransform = Instantiate(
            prefab,
            GetGridWorldPosition(e.x, e.y),
            Quaternion.identity
        );

        visualGameObjectList.Add(spawnedTransform.gameObject);
    }

    private void OfflineGameManager_OnGameWin(
    object sender,
    GameManager.OnGameWinEventArgs e)
    {
        float rotationAngle = 0f;

        switch (e.line.orientation)
        {
            case GameManager.Orientation.Horizontal:
                rotationAngle = 0f;
                break;

            case GameManager.Orientation.Vertical:
                rotationAngle = 90f;
                break;

            case GameManager.Orientation.DiagonalA:
                rotationAngle = 45f;
                break;

            case GameManager.Orientation.DiagonalB:
                rotationAngle = -45f;
                break;
        }

        Transform lineTransform = Instantiate(
            lineCompletePrefab,
            GetGridWorldPosition(
                e.line.centreGridPosition.x,
                e.line.centreGridPosition.y),
            Quaternion.Euler(0, 0, rotationAngle)
        );

        visualGameObjectList.Add(lineTransform.gameObject);
    }

    private void ClearVisuals()
    {
        foreach (GameObject visualGameObject in visualGameObjectList)
        {
            Destroy(visualGameObject);
        }

        visualGameObjectList.Clear();
    }
    private Vector2 GetGridWorldPosition(int x, int y)
    {
        return new Vector2(
            -GRID_CELL_SIZE + x * GRID_CELL_SIZE,
            -GRID_CELL_SIZE + y * GRID_CELL_SIZE
                + GRID_CELL_SIZE * 0.5f
        );
    }
}
