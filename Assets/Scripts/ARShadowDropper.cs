using UnityEngine;

/// <summary>
/// Attach this script to your AR-spawned 3D GameObject (root is fine —
/// renderers can be on child objects).
/// It creates and manages an invisible shadow-receiver plane
/// that sits on the ground beneath the object.
/// </summary>
public class ARShadowDropper : MonoBehaviour
{
    [Header("Shadow Receiver Settings")]
    [Tooltip("The material using the ARShadowReceiver shader.")]
    public Material shadowReceiverMaterial;

    [Tooltip("How large the shadow plane is (in metres). Should be bigger than your object's footprint.")]
    public float planeSize = 2f;

    [Tooltip("Small vertical offset downward to avoid Z-fighting with the AR plane mesh.")]
    public float groundOffset = 0.002f;

    [Header("Optional – AR Plane Y Override")]
    [Tooltip("If set, the shadow plane will be placed at this world-space Y position instead of guessing from a raycast.")]
    public bool useManualGroundY = false;
    public float manualGroundY = 0f;

    // -------------------------------------------------------
    private GameObject _shadowPlane;

    void Start()
    {
        CreateShadowPlane();
    }

    void Update()
    {
        if (_shadowPlane == null) return;

        // Keep the shadow plane centred under the object horizontally
        Vector3 objectPos = transform.position;

        float groundY = useManualGroundY
            ? manualGroundY
            : GetGroundY(objectPos);

        _shadowPlane.transform.position = new Vector3(
            objectPos.x,
            groundY - groundOffset,
            objectPos.z
        );

        // Match the object's Y rotation so the plane always faces up
        _shadowPlane.transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
    }

    /// <summary>
    /// Creates the shadow-receiver quad beneath the object.
    /// </summary>
    void CreateShadowPlane()
    {
        if (shadowReceiverMaterial == null)
        {
            Debug.LogError("[ARShadowDropper] No shadow receiver material assigned! " +
                           "Create a material using the 'Custom/ARShadowReceiver' shader and assign it.", this);
            return;
        }

        _shadowPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
        _shadowPlane.name = "ShadowReceiverPlane";

        // Parent under this object so it gets destroyed together
        _shadowPlane.transform.SetParent(null);

        // Rotate so it lies flat on the floor
        _shadowPlane.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        _shadowPlane.transform.localScale = new Vector3(planeSize, planeSize, 1f);

        // Assign shadow receiver material
        var mr = _shadowPlane.GetComponent<MeshRenderer>();
        mr.sharedMaterial = shadowReceiverMaterial;

        // Shadow receiver plane should NOT cast shadows itself
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = true;

        // Remove collider – we don't need physics on this
        Destroy(_shadowPlane.GetComponent<Collider>());

        Debug.Log("[ARShadowDropper] Shadow receiver plane created.");
    }

    /// <summary>
    /// Tries to guess the ground Y position under the object.
    /// Falls back to a simple estimate if no AR plane is hit.
    /// </summary>
    float GetGroundY(Vector3 fromPosition)
    {
        // Cast a ray downward from the object to find the AR plane mesh
        if (Physics.Raycast(fromPosition + Vector3.up * 0.05f, Vector3.down, out RaycastHit hit, 5f))
        {
            return hit.point.y;
        }

        // Fallback: assume the object is sitting on y=0
        return 0f;
    }

    void OnDestroy()
    {
        if (_shadowPlane != null)
            Destroy(_shadowPlane);
    }

    // Visualise shadow plane area in editor
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0f, 0f, 0f, 0.3f);
        Vector3 center = new Vector3(transform.position.x, transform.position.y - 0.01f, transform.position.z);
        Gizmos.DrawCube(center, new Vector3(planeSize, 0.001f, planeSize));
    }
}
