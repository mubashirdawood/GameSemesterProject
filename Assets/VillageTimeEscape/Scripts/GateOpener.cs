using UnityEngine;

/// <summary>Opens the village gate's animation (DoorOpen/DoorClose bools) and removes the lock.</summary>
public class GateOpener : MonoBehaviour
{
    public Animator gateAnimator;
    [Tooltip("Hidden once the gate opens: the invisible lock that blocked the way")]
    public GameObject lockObject;

    public void Open()
    {
        if (gateAnimator != null)
        {
            gateAnimator.SetBool("DoorOpen", true);
            gateAnimator.SetBool("DoorClose", false);
        }
        if (lockObject != null)
            lockObject.SetActive(false);
    }
}
