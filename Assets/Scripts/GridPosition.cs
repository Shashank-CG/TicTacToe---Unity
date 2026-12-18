using UnityEngine;
using Unity.Netcode;
using UnityEngine.EventSystems;

public class GridPosition : MonoBehaviour
{
    [SerializeField] private int x;
    [SerializeField] private int y;

    private Camera mainCamera;

    private void Awake()
    {
        mainCamera = Camera.main;
    }

    private void Update()
    {
        // Detect touch on mobile
        if (Input.touchCount > 0 &&
            Input.GetTouch(0).phase == TouchPhase.Began)
        {
            HandleInput(Input.GetTouch(0).position);
        }

        // Detect mouse click in Unity Editor
        if (Input.GetMouseButtonDown(0))
        {
            HandleInput(Input.mousePosition);
        }
    }

    private void HandleInput(Vector2 screenPosition)
    {
        if (EventSystem.current != null)
        {
            if (Input.touchCount > 0)
            {
                if (EventSystem.current.IsPointerOverGameObject(
                    Input.GetTouch(0).fingerId))
                {
                    return;
                }
            }
            else if (EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }
        }
        
        Vector3 worldPosition =
            mainCamera.ScreenToWorldPoint(screenPosition);

        Collider2D hit = Physics2D.OverlapPoint(worldPosition);

        if (hit == null || hit.gameObject != gameObject)
            return;

        Debug.Log("GridPosition clicked: " + x + ", " + y);

        // Offline mode
        if (OfflineGameManager.Instance != null)
        {
            OfflineGameManager.Instance.TryMakeHumanMove(x, y);
            return;
        }

        // Online mode
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsListening ||
            GameManager.Instance == null ||
            !GameManager.Instance.IsSpawned)
        {
            return;
        }

        GameManager.Instance.ClickedOnGridPositionRpc(
            x, y, GameManager.Instance.GetLocalPlayerType()
        );
    }
}

