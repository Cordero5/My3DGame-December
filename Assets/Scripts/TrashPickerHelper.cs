using UnityEngine;

/// <summary>
/// Helper to design custom trash models. Attach to a trash prefab or
/// assign `customModel` to replace the primitive cylinder mesh.
/// </summary>
public class TrashPickerHelper : MonoBehaviour
{
    [Header("Custom Model")]
    public GameObject customModel;          // Assign your 3D trash model here
    public Vector3 modelScale = Vector3.one;
    public Vector3 modelRotation = Vector3.zero;

    [Header("Primitive Fallback (when no model assigned)")]
    public Color fallbackColor = new Color(0.1f, 0.6f, 0.9f);
    public Vector3 fallbackScale = new Vector3(0.2f, 0.6f, 0.2f);

    void Start()
    {
        if (customModel != null)
        {
            var model = Instantiate(customModel, transform.position, Quaternion.identity, transform);
            model.transform.localScale = modelScale;
            model.transform.localEulerAngles = modelRotation;
        }
        else
        {
            ApplyPrimitiveLook();
        }
    }

    void ApplyPrimitiveLook()
    {
        var rend = GetComponent<Renderer>();
        if (rend != null)
        {
            var m = new Material(rend.sharedMaterial);
            m.color = fallbackColor;
            rend.sharedMaterial = m;
        }
        transform.localScale = fallbackScale;
    }
}
