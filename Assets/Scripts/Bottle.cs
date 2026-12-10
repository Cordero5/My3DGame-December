using UnityEngine;

public enum WasteType
{
    Plastic,
    Paper,
    Metal
}

public class Bottle : MonoBehaviour
{
    public WasteType wasteType = WasteType.Plastic;
    public float rotationSpeed = 100f;
    public bool isCarried = false;
    public float floatHeight = 0.3f;
    public float bobSpeed = 2f;
    public float bobAmount = 0.05f;

    private Vector3 startPos;
    private float bobOffset;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        if (isCarried) return;

        // Gentle bobbing animation when sitting on the beach
        bobOffset += Time.deltaTime * bobSpeed;
        float y = startPos.y + Mathf.Sin(bobOffset) * bobAmount;
        transform.position = new Vector3(transform.position.x, y, transform.position.z);

        transform.Rotate(Vector3.up * rotationSpeed * Time.deltaTime);
    }
}
