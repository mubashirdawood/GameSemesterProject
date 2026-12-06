using UnityEngine;

/// <summary>Keeps a world label (TextMesh) turned toward the camera so it's always readable.</summary>
public class FaceCamera : MonoBehaviour
{
    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        var d = transform.position - cam.transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(d);
    }
}
