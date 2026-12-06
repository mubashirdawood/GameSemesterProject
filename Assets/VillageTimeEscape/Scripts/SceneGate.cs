using HeyHeyThere.EscapePuzzleKitFree;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Walk in (once `needsFlag` is set) → the screen fades to black and `sceneName` loads.
/// Items and flags carried in Run stay with the player into the next scene.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class SceneGate : MonoBehaviour
{
    public string sceneName = "";
    public string needsFlag = "";
    [TextArea(1, 2)] public string message = "";
    public float fadeSeconds = 1.5f;

    bool going;
    float startedAt;

    void Reset() => GetComponent<BoxCollider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (going || other.GetComponentInParent<CharacterController>() == null)
            return;
        if (!string.IsNullOrEmpty(needsFlag) && !Run.HasFlag(needsFlag))
            return;
        going = true;
        startedAt = Time.unscaledTime;
        if (!string.IsNullOrEmpty(message)) Run.Say(message);
        Interactor.Hold(this, true);              // stop the player while fading
        Invoke(nameof(Load), fadeSeconds);
    }

    void Load()
    {
        Interactor.Hold(this, false);
        SceneManager.LoadScene(sceneName);
    }

    void OnGUI()
    {
        if (!going) return;
        var a = Mathf.Clamp01((Time.unscaledTime - startedAt) / fadeSeconds);
        GUI.color = new Color(0, 0, 0, a);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
}
