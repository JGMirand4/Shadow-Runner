using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] [Range(0f, 1f)] private float parallaxFactor = 0.5f;

    private Transform cam;
    private SpriteRenderer spriteRenderer;
    private float spriteWidth;
    private Transform copyTransform;
    private float previousCamX;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null || spriteRenderer.sprite == null)
            return;

        if (Camera.main == null)
            return;

        cam = Camera.main.transform;
        previousCamX = cam.position.x;
        spriteWidth = spriteRenderer.bounds.size.x;

        GameObject copyGO = new GameObject(name + "_tile");
        copyGO.transform.SetParent(transform.parent != null ? transform.parent : transform);
        copyGO.transform.localScale = transform.localScale;

        SpriteRenderer copySR = copyGO.AddComponent<SpriteRenderer>();
        copySR.sprite = spriteRenderer.sprite;
        copySR.sortingLayerID = spriteRenderer.sortingLayerID;
        copySR.sortingOrder = spriteRenderer.sortingOrder;
        copySR.color = spriteRenderer.color;
        copySR.flipX = spriteRenderer.flipX;
        copySR.flipY = spriteRenderer.flipY;

        if (spriteRenderer.sharedMaterial != null)
            copySR.sharedMaterial = spriteRenderer.sharedMaterial;

        copyTransform = copyGO.transform;
        copyTransform.position = new Vector3(
            transform.position.x + spriteWidth,
            transform.position.y,
            transform.position.z);
    }

    void LateUpdate()
    {
        if (cam == null || copyTransform == null || spriteWidth <= 0f)
            return;

        float camDelta = cam.position.x - previousCamX;
        previousCamX = cam.position.x;

        float move = camDelta * parallaxFactor;
        transform.position += Vector3.right * move;
        copyTransform.position += Vector3.right * move;

        float camX = cam.position.x;

        if (transform.position.x < camX - spriteWidth)
            transform.position = new Vector3(copyTransform.position.x + spriteWidth, transform.position.y, transform.position.z);
        else if (transform.position.x > camX + spriteWidth)
            transform.position = new Vector3(copyTransform.position.x - spriteWidth, transform.position.y, transform.position.z);

        if (copyTransform.position.x < camX - spriteWidth)
            copyTransform.position = new Vector3(transform.position.x + spriteWidth, copyTransform.position.y, copyTransform.position.z);
        else if (copyTransform.position.x > camX + spriteWidth)
            copyTransform.position = new Vector3(transform.position.x - spriteWidth, copyTransform.position.y, copyTransform.position.z);

        float camY = cam.position.y;
        transform.position = new Vector3(transform.position.x, camY, transform.position.z);
        copyTransform.position = new Vector3(copyTransform.position.x, camY, copyTransform.position.z);
    }

    void OnDestroy()
    {
        if (copyTransform != null)
            Destroy(copyTransform.gameObject);
    }
}
