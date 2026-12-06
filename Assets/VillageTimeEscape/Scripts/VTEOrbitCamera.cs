using HeyHeyThere.EscapePuzzleKitFree;
using UnityEngine;

/// <summary>
/// Smooth third-person orbit camera: the mouse looks around the player, the scroll wheel zooms,
/// and the camera slides in front of walls instead of clipping through them. The player
/// controller moves relative to this camera, so W is always "away from the camera".
/// While a puzzle panel (code pad, inventory, pause) is open it stops reading the mouse.
/// </summary>
[DefaultExecutionOrder(100)]   // after the player moved this frame
public class VTEOrbitCamera : MonoBehaviour
{
    public Transform target;
    [Tooltip("Point looked at, above the player's feet")] public float targetHeight = 1.55f;
    [Tooltip("Over-the-shoulder offset to the right")] public float shoulderOffset = 0.35f;

    [Header("Mouse")]
    public float sensitivity = 2.2f;
    public bool invertY;
    public float minPitch = -35f, maxPitch = 70f;
    [Tooltip("Higher = snappier look; lower = smoother")] public float lookSharpness = 18f;

    [Header("Distance")]
    public float distance = 4.2f;
    public float minDistance = 1.6f, maxDistance = 7f;
    public float zoomSpeed = 2.5f;

    [Header("Follow & collision")]
    [Tooltip("Higher = follows tighter")] public float followSharpness = 14f;
    public float collisionRadius = 0.25f;
    public LayerMask collisionLayers = Physics.DefaultRaycastLayers;

    float yaw, pitch = 12f, smoothYaw, smoothPitch, currentDistance;
    Vector3 focus;
    readonly RaycastHit[] hits = new RaycastHit[16];

    void Start()
    {
        if (target == null)
        {
            var cc = FindAnyObjectByType<CharacterController>();
            if (cc != null) target = cc.transform;
        }
        yaw = smoothYaw = target != null ? target.eulerAngles.y : transform.eulerAngles.y;
        smoothPitch = pitch;
        currentDistance = distance;
        if (target != null) focus = target.position + Vector3.up * targetHeight;
    }

    /// <summary>Puts the camera straight behind the player at once (after a teleport or a cutscene).</summary>
    public void SnapBehind(float lookPitch = 12f)
    {
        if (target == null) return;
        yaw = smoothYaw = target.eulerAngles.y;
        pitch = smoothPitch = lookPitch;
        focus = target.position + Vector3.up * targetHeight;
    }

    void LateUpdate()
    {
        if (target == null)
            return;

        if (!Interactor.Paused && Time.timeScale > 0f)
        {
            yaw += Input.GetAxis("Mouse X") * sensitivity;
            pitch += Input.GetAxis("Mouse Y") * sensitivity * (invertY ? 1f : -1f);
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            distance = Mathf.Clamp(distance - Input.mouseScrollDelta.y * zoomSpeed * 0.25f, minDistance, maxDistance);
        }

        var dt = Time.unscaledDeltaTime;
        var look = 1f - Mathf.Exp(-lookSharpness * dt);
        smoothYaw = Mathf.LerpAngle(smoothYaw, yaw, look);
        smoothPitch = Mathf.Lerp(smoothPitch, pitch, look);
        var rot = Quaternion.Euler(smoothPitch, smoothYaw, 0f);

        var wanted = target.position + Vector3.up * targetHeight;
        focus = Vector3.Lerp(focus, wanted, 1f - Mathf.Exp(-followSharpness * dt));
        var pivot = focus + rot * Vector3.right * shoulderOffset;

        // Pull in front of walls (ignoring the player's own colliders).
        var back = rot * Vector3.back;
        var allowed = distance;
        var n = Physics.SphereCastNonAlloc(pivot, collisionRadius, back, hits, distance, collisionLayers, QueryTriggerInteraction.Ignore);
        for (var i = 0; i < n; i++)
            if (!hits[i].collider.transform.IsChildOf(target) && hits[i].distance > 0f)
                allowed = Mathf.Min(allowed, hits[i].distance);
        // Snap in fast, ease out slowly.
        currentDistance = allowed < currentDistance
            ? allowed
            : Mathf.Lerp(currentDistance, allowed, 1f - Mathf.Exp(-4f * dt));

        transform.SetPositionAndRotation(pivot + back * currentDistance, rot);
    }
}
