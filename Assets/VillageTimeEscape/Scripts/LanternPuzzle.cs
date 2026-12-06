using System.Collections.Generic;
using HeyHeyThere.EscapePuzzleKitFree;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// An order puzzle: the PuzzleLanterns under it must be lit in `order` (their ids). A wrong lamp
/// puts every lamp out again. Nothing lights until `powerFlag` is set (the fuse box).
/// </summary>
public class LanternPuzzle : MonoBehaviour
{
    public string[] order = { "DAWN", "NOON", "DUSK", "MIDNIGHT" };
    [Tooltip("Lamps need this flag (power) before they light")] public string powerFlag = "";
    [TextArea(1, 2)] public string noPowerText = "The lamp won't light. There's no power.";
    [TextArea(1, 2)] public string wrongText = "The lamps flicker... and all go dark. Wrong order.";
    [TextArea(1, 2)] public string solvedText = "All four lamps blaze together!";
    [Tooltip("Set when solved")] public string solvedFlag = "";
    public AudioClip lightSound, wrongSound, solvedSound;
    public UnityEvent onSolved = new UnityEvent();

    public bool Solved { get; private set; }
    readonly List<string> lit = new List<string>();

    public bool Powered => string.IsNullOrEmpty(powerFlag) || Run.HasFlag(powerFlag);

    public void Light(PuzzleLantern lamp)
    {
        if (Solved || lamp.IsLit)
            return;
        if (!Powered)
        {
            Run.Say(noPowerText);
            return;
        }
        var expected = order[lit.Count];
        if (lamp.id != expected)
        {
            lamp.SetLit(true);
            Play(wrongSound, lamp.transform.position);
            Run.Say(wrongText);
            Invoke(nameof(ResetAll), 0.6f);
            return;
        }
        lit.Add(lamp.id);
        lamp.SetLit(true);
        Play(lightSound, lamp.transform.position);
        if (lit.Count == order.Length)
        {
            Solved = true;
            Run.SetFlag(solvedFlag);
            Run.Say(solvedText);
            Play(solvedSound, transform.position);
            onSolved.Invoke();
        }
    }

    void ResetAll()
    {
        lit.Clear();
        foreach (var l in GetComponentsInChildren<PuzzleLantern>())
            l.SetLit(false);
    }

    static void Play(AudioClip clip, Vector3 at)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, at);
    }
}
