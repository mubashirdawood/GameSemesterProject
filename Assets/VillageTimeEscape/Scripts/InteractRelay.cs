using HeyHeyThere.EscapePuzzleKitFree;
using UnityEngine;

/// <summary>
/// Passes a use on to another Interactable while that one can be used: a padlocked chest you can
/// aim at anywhere, which tries its padlock. Once the target is done (padlock open), this goes
/// quiet and the object's own component (the chest's Stash) takes over.
/// </summary>
[AddComponentMenu("Village Time Escape/Interact Relay")]
public class InteractRelay : Interactable
{
    public Interactable target;

    public override string Verb => target != null ? target.Verb : "USE";
    public override Icon FocusIcon => target != null ? target.FocusIcon : focusIcon;
    public override bool CanFocus => base.CanFocus && target != null && target.CanFocus;

    protected override void OnInteract(Interactor who, Collider part)
    {
        if (target != null)
            target.Interact(who);
    }
}
