using HeyHeyThere.EscapePuzzleKitFree;
using UnityEngine;

/// <summary>One lamp of a LanternPuzzle (its parent). E lights it; the puzzle decides if that was right.</summary>
public class PuzzleLantern : Interactable
{
    public string id = "DAWN";
    public Light flameLight;
    public GameObject flame;

    public bool IsLit { get; private set; }
    LanternPuzzle puzzle;

    public override string Verb => "LIGHT";
    public override bool CanFocus => base.CanFocus && !IsLit && Puzzle != null && !Puzzle.Solved;

    LanternPuzzle Puzzle => puzzle != null ? puzzle : puzzle = GetComponentInParent<LanternPuzzle>();

    void Awake() => SetLit(false);

    protected override void OnInteract(Interactor who, Collider part) => Puzzle?.Light(this);

    public void SetLit(bool on)
    {
        IsLit = on;
        if (flameLight != null) flameLight.enabled = on;
        if (flame != null) flame.SetActive(on);
    }
}
