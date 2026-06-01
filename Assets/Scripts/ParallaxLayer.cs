using UnityEngine;

public class ParallaxLayer : MonoBehaviour
{
    [SerializeField] [Range(0f, 1f)] private float parallaxFactor = 0.5f;

    private Transform cam;
    private float spriteWidth;
    private Transform copyTransform;
    private float previousCamX;

    void Start()
    {
        cam = Camera.main.transform;
        previousCamX = cam.position.x;

        spriteWidth = GetComponent<SpriteRenderer>().bounds.size.x;

        var origSR = GetComponent<SpriteRenderer>();
        var copyGO = new GameObject(name + "_tile");
        var copySR = copyGO.AddComponent<SpriteRenderer>();
        copySR.sprite = origSR.sprite;
        copySR.sortingLayerID = origSR.sortingLayerID;
        copySR.sortingOrder = origSR.sortingOrder;
        copySR.material = origSR.material;
        copyGO.transform.localScale = transform.localScale;
        copyTransform = copyGO.transform;
        copyTransform.position = new Vector3(
            transform.position.x + spriteWidth,
            transform.position.y,
            transform.position.z);
    }

    void LateUpdate()
    {
        float camDelta = cam.position.x - previousCamX;
        previousCamX = cam.position.x;

        float move = camDelta * parallaxFactor;
        transform.position += Vector3.right * move;
        copyTransform.position += Vector3.right * move;

        // Repositiona a cópia que saiu de cena para o outro lado
        float camX = cam.position.x;
        if (transform.position.x < camX - spriteWidth)
            transform.position = new Vector3(copyTransform.position.x + spriteWidth, transform.position.y, transform.position.z);
        else if (transform.position.x > camX + spriteWidth)
            transform.position = new Vector3(copyTransform.position.x - spriteWidth, transform.position.y, transform.position.z);

        if (copyTransform.position.x < camX - spriteWidth)
            copyTransform.position = new Vector3(transform.position.x + spriteWidth, copyTransform.position.y, copyTransform.position.z);
        else if (copyTransform.position.x > camX + spriteWidth)
            copyTransform.position = new Vector3(transform.position.x - spriteWidth, copyTransform.position.y, copyTransform.position.z);

        // Segue câmera verticalmente
        transform.position = new Vector3(transform.position.x, cam.position.y, transform.position.z);
        copyTransform.position = new Vector3(copyTransform.position.x, cam.position.y, copyTransform.position.z);
    }
}
