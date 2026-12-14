using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float rotationSpeed = 10f;
    public float gravity = -9.81f;

    [Header("Pickup")]
    public Transform hand;                          // Assign your hand model's transform here
    public GameObject customPlayerModel;            // Assign your 3D player model here
    public Vector3 holdOffset = new Vector3(0, 0, 0.15f);
    public float pickupRange = 2f;
    public float pickupAnimDuration = 0.4f;         // How long the "reach down" animation takes

    private CharacterController controller;
    private Vector3 velocity;
    private Camera mainCam;
    private GameObject carriedBottle;
    private bool isPickingUp;
    private float invincibleUntil = 0f;
    public bool IsGameplayBlocked =>
        GameManager.instance != null && (!GameManager.instance.gameStarted || GameManager.instance.gameOver);

    public void TryTakeDamage(string obstacleName)
    {
        if (Time.time < invincibleUntil) return;
        if (IsGameplayBlocked) return;
        invincibleUntil = Time.time + 1.5f;
        GameManager.instance.LoseLife($"Ouch! Hit the {obstacleName}!");
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        mainCam = Camera.main;
        if (mainCam == null) mainCam = FindAnyObjectByType<Camera>();

        // Build the robot from primitives when no custom model is assigned.
        // This runs at runtime so the player has a visible design in Play mode.
        if (customPlayerModel == null)
        {
            BuildRobot();
        }
        else
        {
            // Swap in the custom player model if one is assigned.
            // The capsule primitive stays as a fallback if no model is set.
            var model = Instantiate(customPlayerModel, transform.position, transform.rotation, transform);

            // Remove any collider so the player capsule stays as the only physics proxy.
            var modelCollider = model.GetComponent<Collider>();
            if (modelCollider != null)
                Destroy(modelCollider);

            // Hide the capsule primitive so only the custom model shows.
            var renderer = GetComponent<Renderer>();
            if (renderer != null) renderer.enabled = false;

            // Auto-find the hand bone/attach point inside the custom model.
            if (hand == null)
            {
                var handMarker = model.transform.Find("RightHand");
                if (handMarker != null) hand = handMarker;
            }
        }

        // Auto-create hand if none assigned
        if (hand == null)
        {
            var handGO = new GameObject("Hand");
            handGO.transform.SetParent(transform);
            handGO.transform.localPosition = new Vector3(0.5f, 1f, 0.8f);
            hand = handGO.transform;

            // Small visible hand marker
            var handMesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            handMesh.name = "HandMarker";
            handMesh.transform.SetParent(handGO.transform);
            handMesh.transform.localPosition = Vector3.zero;
            handMesh.transform.localScale = new Vector3(1f, 1f, 1.5f);
            var hm = new Material(handMesh.GetComponent<Renderer>().sharedMaterial);
            hm.color = new Color(0.95f, 0.8f, 0.65f);
            handMesh.GetComponent<Renderer>().sharedMaterial = hm;
            Destroy(handMesh.GetComponent<Collider>());
        }
    }

    // Builds the robot visuals (via the shared OceanBuilder helper) and assigns the pickup hand.
    // Any previously baked "Robot" object (from the editor tool) is rebuilt so Play mode is clean.
    [ContextMenu("Build Robot Visuals")]
    public void BuildRobot()
    {
        var existing = transform.Find("Robot");
        if (existing != null) Destroy(existing.gameObject);
        hand = OceanBuilder.BuildRobot(transform);
    }

    void Update()
    {
        if (isPickingUp) return;
        if (IsGameplayBlocked) return;

        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        Vector3 direction = new Vector3(h, 0f, v).normalized;

        if (direction.magnitude >= 0.1f)
        {
            float targetAngle = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg +
                                (mainCam != null ? mainCam.transform.eulerAngles.y : 0);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0, targetAngle, 0), rotationSpeed * Time.deltaTime);
            Vector3 moveDir = Quaternion.Euler(0, targetAngle, 0) * Vector3.forward;
            controller.Move(moveDir.normalized * moveSpeed * Time.deltaTime);
        }

        if (carriedBottle != null && hand != null)
        {
            carriedBottle.transform.position = hand.position + hand.rotation * holdOffset;
            carriedBottle.transform.rotation = hand.rotation;
        }

        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!isPickingUp && carriedBottle == null && other.CompareTag("Bottle"))
        {
            StartCoroutine(PickupRoutine(other.gameObject));
        }
    }

    Transform upperBody;      // the robot's bend-at-the-waist pivot
    float bendT = 0f;        // 0 = upright, 1 = fully bent forward
    const float MaxBendDeg = 42f;

    void GrabUpperBody()
    {
        if (upperBody != null) return;
        var robot = transform.Find("Robot");
        upperBody = robot != null ? robot.Find("UpperBody") : null;
        if (upperBody == null) upperBody = transform;   // fallback: tilt the whole robot
    }

    System.Collections.IEnumerator PickupRoutine(GameObject bottle)
    {
        isPickingUp = true;
        GrabUpperBody();

        // "Reach down" by bending the upper body at the waist: legs stay planted,
        // the torso + head + arms swing forward toward the trash.
        float from = bendT;
        float to = 1f;
        float elapsed = 0f;
        while (elapsed < pickupAnimDuration)
        {
            elapsed += Time.deltaTime;
            bendT = Mathf.Lerp(from, to, elapsed / pickupAnimDuration);
            ApplyBend();
            yield return null;
        }

        // Attach bottle to hand
        carriedBottle = bottle;
        var collider = bottle.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
        var bottleScript = bottle.GetComponent<Bottle>();
        if (bottleScript != null) bottleScript.isCarried = true;

        // Stand back up
        from = bendT;
        to = 0f;
        elapsed = 0f;
        while (elapsed < pickupAnimDuration)
        {
            elapsed += Time.deltaTime;
            bendT = Mathf.Lerp(from, to, elapsed / pickupAnimDuration);
            ApplyBend();
            yield return null;
        }

        isPickingUp = false;
    }

    void ApplyBend()
    {
        if (upperBody == null) return;
        upperBody.localEulerAngles = new Vector3(MaxBendDeg * bendT, 0f, 0f);
    }

    public GameObject GetCarriedBottle() => carriedBottle;
    public void ClearCarried() => carriedBottle = null;
}