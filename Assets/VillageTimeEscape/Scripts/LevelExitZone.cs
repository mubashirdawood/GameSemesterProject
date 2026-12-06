using HeyHeyThere.EscapePuzzleKitFree;
using UnityEngine;

/// <summary>
/// A trigger that finishes a level when the player walks into it: it says a line, then either
/// shows the kit's end screen (endsGame) or fires the next level's StoryBeat. With `needsFlag`
/// set it does nothing until that flag is set (e.g. the keypad's flag).
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class LevelExitZone : MonoBehaviour
{
    public string needsFlag = "";
    [TextArea(1, 3)] public string message = "You made it inside. Level complete!";
    [Tooltip("Seconds between the message and what happens next")]
    public float delay = 1.5f;
    [Tooltip("On: the whole game ends here (end screen). Off: `next` is fired instead")]
    public bool endsGame = true;
    [Tooltip("The next level's start beat")]
    public StoryBeat next;

    bool done;

    void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (done || other.GetComponentInParent<CharacterController>() == null)
            return;
        if (!string.IsNullOrEmpty(needsFlag) && !Run.HasFlag(needsFlag))
            return;
        done = true;
        if (!string.IsNullOrEmpty(message))
            Run.Say(message);
        Invoke(nameof(Finish), delay);
    }

    void Finish()
    {
        if (endsGame)
            Run.Escape();
        else if (next != null)
            next.Fire();
    }
}
