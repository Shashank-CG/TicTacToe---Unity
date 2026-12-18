using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class AdaptiveBackground : MonoBehaviour
{
    private Camera mainCamera;
    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        mainCamera = Camera.main;
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        FitBackground();
    }

    private void FitBackground()
    {
        if (mainCamera == null || spriteRenderer.sprite == null)
            return;

        float height = mainCamera.orthographicSize * 2f;
        float width = height * mainCamera.aspect;

        Vector2 spriteSize = spriteRenderer.sprite.bounds.size;

        float scale = Mathf.Max(
            width / spriteSize.x,
            height / spriteSize.y
        );

        transform.localScale = new Vector3(
            scale, scale, transform.localScale.z
        );

        transform.position = new Vector3(
            mainCamera.transform.position.x,
            mainCamera.transform.position.y,
            transform.position.z
        );
    }
}


