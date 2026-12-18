using UnityEngine;

[RequireComponent(typeof(Camera))]
public class AdaptiveCamera : MonoBehaviour
{
    [SerializeField] private SpriteRenderer[] boardLines;
    [SerializeField] private float padding = 0.8f;

    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        AdjustCamera();
    }

    private void AdjustCamera()
    {
        if (boardLines == null || boardLines.Length == 0)
            return;

        Bounds boardBounds = boardLines[0].bounds;

        foreach (SpriteRenderer line in boardLines)
        {
            if (line != null)
                boardBounds.Encapsulate(line.bounds);
        }

        float boardWidth = boardBounds.size.x;
        float boardHeight = boardBounds.size.y;

        float verticalSize = (boardHeight + padding) / 2f;
        float horizontalSize =
            (boardWidth + padding) / (2f * cam.aspect);

        cam.orthographicSize =
            Mathf.Max(verticalSize, horizontalSize);

        Vector3 cameraPosition = transform.position;
        cameraPosition.x = boardBounds.center.x;
        cameraPosition.y = boardBounds.center.y;
        transform.position = cameraPosition;
    }
}


