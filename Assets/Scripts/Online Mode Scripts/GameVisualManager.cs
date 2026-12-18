using UnityEngine;
using Unity.Netcode;
using System.Collections.Generic;   

public class GameVisualManager : NetworkBehaviour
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
        Debug.Log("GameVisualManager Start - Subscribing to events");

        GameManager.Instance.OnClickedOnGridPosition += GameManager_OnClickedOnGridPosition;
        GameManager.Instance.OnGameWin += GameManager_OnGameWin;
        GameManager.Instance.OnRematch += GameManager_OnRematch;
    }

   
    private void GameManager_OnRematch(object sender, System.EventArgs e)
    {
        if (!NetworkManager.Singleton.IsServer)
        {
            return;
        }
        foreach(GameObject visualGameObject in visualGameObjectList)
        {
            Destroy(visualGameObject);
        }
        visualGameObjectList.Clear();   
    }

    private void GameManager_OnGameWin(object sender, GameManager.OnGameWinEventArgs e)
    {
        if(!NetworkManager.Singleton.IsServer)
        {
            return;
        }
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
        Transform lineCompleteTransform = Instantiate(lineCompletePrefab , GetGridWorldPosition(e.line.centreGridPosition.x, e.line.centreGridPosition.y), Quaternion.Euler(0, 0, rotationAngle)    );
        lineCompleteTransform.GetComponent<NetworkObject>().Spawn(true);
        visualGameObjectList.Add(lineCompleteTransform.gameObject);
    }

   
private void GameManager_OnClickedOnGridPosition(
    object sender,
    GameManager.OnCLickedOnGridPositionEventArgs e)
{
    Debug.Log("GameVisualManager received grid click.");

    if (!IsServer)
    {
        Debug.Log("Not the server. Skipping spawn.");
        return;
    }

    Transform prefab;

    switch (e.playerType)
    {
        case GameManager.PlayerType.Cross:
            prefab = crossPrefab;
            break;

        case GameManager.PlayerType.Circle:
            prefab = circlePrefab;
            break;

        default:
            Debug.LogError("Invalid player type!");
            return;
    }

    if (prefab == null)
    {
        Debug.LogError("Cross or Circle prefab is not assigned!");
        return;
    }

    Transform spawnedTransform = Instantiate(
        prefab,
        GetGridWorldPosition(e.x, e.y),
        Quaternion.identity
    );

    NetworkObject networkObject = spawnedTransform.GetComponent<NetworkObject>();

    if (networkObject == null)
    {
        Debug.LogError("Spawned prefab does not have a NetworkObject!");
        Destroy(spawnedTransform.gameObject);
        return;
    }

    networkObject.Spawn(true);

    visualGameObjectList.Add(spawnedTransform.gameObject);

    Debug.Log("Successfully spawned: " + e.playerType);
}

    private Vector2 GetGridWorldPosition(int x, int y)
    {
        return new Vector2(-GRID_CELL_SIZE + x * GRID_CELL_SIZE, -GRID_CELL_SIZE + y * GRID_CELL_SIZE   + GRID_CELL_SIZE * 0.5f);
    }
  

}
    