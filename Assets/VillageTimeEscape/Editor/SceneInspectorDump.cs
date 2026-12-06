using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Writes the open scene's layout (objects, positions, bounds, components) to Logs/scene_dump.txt.
public static class SceneInspectorDump
{
    [MenuItem("Tools/Village Time Escape/Debug/Dump Scene Layout")]
    [MenuItem("VTE Test/Dump Scene Layout")]
    public static void Dump()
    {
        var sb = new StringBuilder();
        foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
            Walk(root.transform, 0, sb);
        var path = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "scene_dump.txt");
        File.WriteAllText(path, sb.ToString());
        Debug.Log("[VTE] Scene layout written to " + path);
    }

    static void Walk(Transform t, int depth, StringBuilder sb)
    {
        if (depth > 3) return;
        var go = t.gameObject;
        var b = new Bounds(t.position, Vector3.zero);
        bool has = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            if (!has) { b = r.bounds; has = true; } else b.Encapsulate(r.bounds);
        }
        sb.Append(new string(' ', depth * 2)).Append(go.name)
          .Append(go.activeSelf ? "" : " [inactive]")
          .Append(" pos=").Append(t.position.ToString("F2"))
          .Append(" rotY=").Append(t.eulerAngles.y.ToString("F0"))
          .Append(" scale=").Append(t.lossyScale.ToString("F2"));
        if (has) sb.Append(" bounds c=").Append(b.center.ToString("F2")).Append(" size=").Append(b.size.ToString("F2"));
        sb.Append(" comps=");
        foreach (var c in go.GetComponents<Component>())
            if (c != null && !(c is Transform)) sb.Append(c.GetType().Name).Append(',');
        sb.AppendLine();
        // Only descend into interesting objects to keep it short.
        if (depth < 1 || go.name.ToLower().Contains("door") || go.name.ToLower().Contains("keypad") || go.name.ToLower().Contains("player") || go.name.Contains("Camera"))
            foreach (Transform c in t) Walk(c, depth + 1, sb);
    }
}
