using System;
using HeyHeyThere.EscapePuzzleKitFree;
using UnityEngine;

/// <summary>
/// Tells the player where to go: the first step whose `doneFlag` is not yet set is the current
/// one. Its target gets a floating marker with its name and distance (or an arrow at the screen
/// edge when it's off-screen), and the top-right corner shows the level and the objective.
/// Press G to hide/show the marker.
/// </summary>
public class QuestGuide : MonoBehaviour
{
    [Serializable]
    public class Step
    {
        public string label = "";
        public Transform target;
        [Tooltip("The step is done once this flag is set")] public string doneFlag = "";
        [Tooltip("Height of the marker above the target")] public float height = 1.2f;
    }

    public Step[] steps = new Step[0];
    public Color color = new Color(1f, 0.78f, 0.3f);
    public KeyCode toggleKey = KeyCode.G;

    bool hidden;
    Camera cam;
    GUIStyle style, small, arrow;

    public Step Current
    {
        get
        {
            // The step after the furthest one done, so skipping ahead never points back.
            var last = -1;
            for (var i = 0; i < steps.Length; i++)
                if (steps[i] != null && Run.HasFlag(steps[i].doneFlag))
                    last = i;
            for (var i = last + 1; i < steps.Length; i++)
                if (steps[i] != null && !Run.HasFlag(steps[i].doneFlag))
                    return steps[i];
            return null;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(toggleKey))
            hidden = !hidden;
    }

    void OnGUI()
    {
        if (Run.HasEscaped || Interactor.Paused)
            return;
        if (cam == null) cam = Camera.main;
        var h = Screen.height;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            small = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, wordWrap = true };
            arrow = new GUIStyle(style);
        }
        style.fontSize = Mathf.RoundToInt(h * 0.024f);
        small.fontSize = Mathf.RoundToInt(h * 0.022f);
        arrow.fontSize = Mathf.RoundToInt(h * 0.05f);

        // Corner: level name + objective, always visible.
        var w = Screen.width * 0.34f;
        var box = new Rect(Screen.width - w - 16f, 12f, w, h * 0.12f);
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        small.normal.textColor = Color.white;
        var text = "";
        if (LevelBanner.CurrentLevel != "") text += "<b><color=#FFC85A>" + LevelBanner.CurrentLevel + "</color></b>\n";
        if (Run.Objective != "") text += Run.Objective;
        small.richText = true;
        GUI.color = Color.black;
        GUI.Label(new Rect(box.x + 1.5f, box.y + 1.5f, box.width, box.height), StripTags(text), small);
        GUI.color = Color.white;
        GUI.Label(box, text, small);

        var step = Current;
        if (hidden || step == null || step.target == null || cam == null)
            return;

        var world = step.target.position + Vector3.up * step.height;
        var sp = cam.WorldToScreenPoint(world);
        var dist = Vector3.Distance(cam.transform.position, step.target.position);
        var label = $"{step.label}  {dist:0} m";
        GUI.color = color;

        var margin = 50f;
        var onScreen = sp.z > 0f && sp.x > margin && sp.x < Screen.width - margin && sp.y > margin && sp.y < Screen.height - margin;
        if (onScreen)
        {
            var p = new Vector2(sp.x, Screen.height - sp.y);
            var bob = Mathf.Sin(Time.unscaledTime * 3f) * 4f;
            GUI.Label(new Rect(p.x - 30, p.y - 30 + bob, 60, 40), "▼", arrow);
            Shadowed(new Rect(p.x - 200, p.y - 62 + bob, 400, 30), label, style);
        }
        else
        {
            // Arrow on the screen edge pointing toward the target.
            var dir = new Vector2(sp.x - Screen.width / 2f, sp.y - Screen.height / 2f);
            if (sp.z < 0f) dir = -dir;
            if (dir.sqrMagnitude < 1f) dir = Vector2.down;
            dir.Normalize();
            var center = new Vector2(Screen.width / 2f, Screen.height / 2f);
            var ext = new Vector2(Screen.width / 2f - margin, Screen.height / 2f - margin);
            var scale = Mathf.Min(ext.x / Mathf.Max(Mathf.Abs(dir.x), 0.001f), ext.y / Mathf.Max(Mathf.Abs(dir.y), 0.001f));
            var pos = center + dir * scale;
            var gui = new Vector2(pos.x, Screen.height - pos.y);
            var angle = Mathf.Atan2(-dir.y, dir.x) * Mathf.Rad2Deg + 90f;
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, gui);
            GUI.Label(new Rect(gui.x - 30, gui.y - 30, 60, 60), "▲", arrow);
            GUI.matrix = m;
            Shadowed(new Rect(gui.x - 200, gui.y + (dir.y > 0 ? 28 : -58), 400, 30), label, style);
        }
        GUI.color = Color.white;
    }

    void Shadowed(Rect r, string s, GUIStyle st)
    {
        var c = GUI.color;
        GUI.color = new Color(0, 0, 0, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
        GUI.color = c;
        GUI.Label(r, s, st);
    }

    static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");
}
