using UnityEngine;

/// <summary>Gently pulses a light and bobs the object, so a clue catches the player's eye.</summary>
public class GlowPulse : MonoBehaviour
{
    public Light glow;
    public float minIntensity = 1.2f;
    public float maxIntensity = 3f;
    public float speed = 2f;
    public float bobHeight = 0.03f;

    Vector3 start;

    void Start() => start = transform.localPosition;

    void Update()
    {
        var t = (Mathf.Sin(Time.time * speed) + 1f) * 0.5f;
        if (glow != null)
            glow.intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
        transform.localPosition = start + Vector3.up * (t - 0.5f) * bobHeight;
    }
}
