using UnityEngine;

/// <summary>
/// A big centred title card ("LEVEL 3 - The Clockmaker's Secret") that fades in and out.
/// Call Show() from a StoryBeat's onFired. Also remembers the current level's name for the guide.
/// </summary>
public class LevelBanner : MonoBehaviour
{
    public string title = "LEVEL 1";
    public string subtitle = "";
    public float seconds = 4f;

    public static string CurrentLevel = "";
    static LevelBanner showing;
    float shownAt = -100f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Fresh() { CurrentLevel = ""; showing = null; }

    public void Show()
    {
        showing = this;
        shownAt = Time.unscaledTime;
        CurrentLevel = string.IsNullOrEmpty(subtitle) ? title : title + " - " + subtitle;
    }

    void OnGUI()
    {
        if (showing != this)
            return;
        var t = Time.unscaledTime - shownAt;
        if (t > seconds)
            return;
        var a = Mathf.Clamp01(Mathf.Min(t / 0.6f, (seconds - t) / 0.8f));
        var h = Screen.height;

        var bg = new Color(0f, 0f, 0f, 0.55f * a);
        GUI.color = bg;
        GUI.DrawTexture(new Rect(0, h * 0.30f, Screen.width, h * 0.20f), Texture2D.whiteTexture);

        var big = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(h * 0.065f), fontStyle = FontStyle.Bold };
        var small = new GUIStyle(big) { fontSize = Mathf.RoundToInt(h * 0.032f), fontStyle = FontStyle.Italic };
        GUI.color = new Color(1f, 0.78f, 0.36f, a);
        GUI.Label(new Rect(0, h * 0.31f, Screen.width, h * 0.10f), title, big);
        GUI.color = new Color(1f, 1f, 1f, a);
        GUI.Label(new Rect(0, h * 0.41f, Screen.width, h * 0.07f), subtitle, small);
        GUI.color = Color.white;
    }
}
