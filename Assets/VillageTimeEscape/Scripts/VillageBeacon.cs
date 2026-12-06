using UnityEngine;

/// <summary>
/// The signal over the great gate: hidden until Activate() (all trials done), then a tall
/// pulsing beam of light shows the player where to go.
/// </summary>
public class VillageBeacon : MonoBehaviour
{
    [Tooltip("Shown on Activate: the beam, its lights")] public GameObject visuals;
    public Transform beam;
    public Light[] lights = new Light[0];
    public float pulseSpeed = 2.2f;

    bool on;
    float baseIntensity = 4f;

    void Awake()
    {
        if (visuals != null) visuals.SetActive(false);
        if (lights.Length > 0 && lights[0] != null) baseIntensity = lights[0].intensity;
    }

    public void Activate()
    {
        on = true;
        if (visuals != null) visuals.SetActive(true);
    }

    void Update()
    {
        if (!on) return;
        var t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        foreach (var l in lights)
            if (l != null) l.intensity = baseIntensity * Mathf.Lerp(0.6f, 1.4f, t);
        if (beam != null)
        {
            var s = beam.localScale;
            var w = Mathf.Lerp(0.5f, 0.75f, t);
            beam.localScale = new Vector3(w, s.y, w);
        }
    }
}
