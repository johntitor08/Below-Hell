using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Arena kamerası: iki dövüşçünün ortasını takip eder ve ikisini de çerçevede
/// tutacak şekilde yakınlaşıp uzaklaşır (orthographic size). Dövüş oyunu için şart.
/// </summary>
[RequireComponent(typeof(Camera))]
public class ArenaCamera : MonoBehaviour
{
    public float minSize = 4.5f;
    public float maxSize = 9f;
    public float marginX = 5f;
    public float marginY = 4f;
    public Vector2 offset = new Vector2(0f, 1f);
    public float smooth = 0.15f;

    Camera cam;
    readonly List<Transform> targets = new List<Transform>();
    Vector3 vel;
    float sizeVel;

    void Awake() { cam = GetComponent<Camera>(); }

    void FindTargets()
    {
        targets.Clear();
        foreach (var ap in FindObjectsByType<ArenaPlayer>(FindObjectsSortMode.None))
            targets.Add(ap.transform);
        if (targets.Count < 2)
            foreach (var np in FindObjectsByType<NetArenaPlayer>(FindObjectsSortMode.None))
                if (!targets.Contains(np.transform)) targets.Add(np.transform);
    }

    void LateUpdate()
    {
        if (targets.Count < 2) { FindTargets(); if (targets.Count < 2) return; }

        Vector3 a = targets[0].position, b = targets[1].position;
        Vector3 center = (a + b) * 0.5f + (Vector3)offset;
        center.z = transform.position.z;

        float dx = Mathf.Abs(a.x - b.x);
        float dy = Mathf.Abs(a.y - b.y);
        float sizeForWidth = (dx * 0.5f + marginX) / Mathf.Max(0.1f, cam.aspect);
        float sizeForHeight = dy * 0.5f + marginY;
        float targetSize = Mathf.Clamp(Mathf.Max(sizeForWidth, sizeForHeight), minSize, maxSize);

        transform.position = Vector3.SmoothDamp(transform.position, center, ref vel, smooth);
        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetSize, ref sizeVel, smooth);
    }
}
