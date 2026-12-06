using HeyHeyThere.EscapePuzzleKitFree;
using UnityEngine;

/// <summary>
/// Makes the Escape Puzzle Kit work with the third-person camera.
/// - Sits on a small "InteractRay" object under the Player, next to the kit's Interactor.
///   Every frame it moves to the player's chest and turns the way the camera looks, so the
///   kit's look-ray starts at the player (not 5 m behind them at the camera) and follows the mouse.
/// - While a kit panel is open (code pad, inventory, note, pause), it frees the mouse and stops
///   the camera from orbiting; when the panel closes it locks the mouse again.
/// </summary>
[RequireComponent(typeof(Interactor))]
public class ThirdPersonInteractBridge : MonoBehaviour
{
    [Tooltip("The player root (the object with the CharacterController)")]
    public Transform player;
    [Tooltip("The camera whose direction the ray follows; empty = Main Camera")]
    public Transform viewCamera;
    [Tooltip("Height of the ray's start above the player's feet")]
    public float chestHeight = 1.35f;
    [Tooltip("How far the player can reach, metres")]
    public float reach = 2.6f;
    [Tooltip("Steepest the ray may look down / up, degrees (so it works when the camera is high)")]
    public float maxDown = 55f, maxUp = 25f;
    [Tooltip("Lock and hide the mouse while playing")]
    public bool lockCursor = true;

    Interactor interactor;
    Behaviour[] cameraInputs = new Behaviour[0];

    void Awake()
    {
        interactor = GetComponent<Interactor>();
        if (player != null)
            interactor.body = player;
        if (viewCamera == null && Camera.main != null)
            viewCamera = Camera.main.transform;

        // Cinemachine's mouse-orbit input, found by name so this needs no Cinemachine reference.
        var found = new System.Collections.Generic.List<Behaviour>();
        foreach (var b in FindObjectsByType<Behaviour>(FindObjectsInactive.Exclude))
            if (b.GetType().Name == "CinemachineInputAxisController")
                found.Add(b);
        cameraInputs = found.ToArray();
    }

    void OnEnable() => Interactor.PausedChanged += OnPaused;
    void OnDisable() => Interactor.PausedChanged -= OnPaused;

    void Start()
    {
        OnPaused(Interactor.Paused);
        Aim();
    }

    void LateUpdate() => Aim();

    void Aim()
    {
        interactor.reach = reach;
        if (player == null || viewCamera == null)
            return;
        var e = viewCamera.eulerAngles;
        var pitch = Mathf.DeltaAngle(0f, e.x);                   // + is looking down
        pitch = Mathf.Clamp(pitch, -maxUp, maxDown);
        transform.SetPositionAndRotation(
            player.position + Vector3.up * chestHeight,
            Quaternion.Euler(pitch, e.y, 0f));
    }

    void OnPaused(bool paused)
    {
        foreach (var input in cameraInputs)
            if (input != null)
                input.enabled = !paused;

        if (!lockCursor)
            return;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
    }
}
