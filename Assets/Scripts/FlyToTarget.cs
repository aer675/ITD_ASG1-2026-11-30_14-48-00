using System;
using UnityEngine;

/// <summary>
/// Added at runtime to a cloned ingredient. Arcs it to a target transform, shrinks it,
/// fires a callback on arrival, then destroys itself. Self-contained, so it still cleans
/// up even if the AR station is hidden mid-flight.
/// </summary>

public class FlyToTarget : MonoBehaviour
{
    private Vector3 startPos;
    private Vector3 startScale;
    private Transform target;
    private float duration = 0.45f;
    private float arcFactor = 0.5f;
    private float maxArc = 0.12f;
    private float elapsed;
    private Action onArrive;

    public static void Launch(GameObject obj, Transform target, float duration, float arcFactor, float maxArc, Action onArrive)
    {
        FlyToTarget f = obj.AddComponent<FlyToTarget>();
        f.startPos = obj.transform.position;
        f.startScale = obj.transform.localScale;
        f.target = target;
        f.duration = Mathf.Max(0.05f, duration);
        f.arcFactor = arcFactor;
        f.maxArc = Mathf.Max(0f, maxArc);
        f.onArrive = onArrive;
    }

    void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        elapsed += Time.deltaTime;
        float k = Mathf.Clamp01(elapsed / duration);
        float e = k * k * (3f - 2f * k); // smoothstep

        Vector3 end = target.position;
        float dist = Vector3.Distance(startPos, end);
        float arc = Mathf.Min(dist * arcFactor, maxArc); // capped in metres so it can never fly across the screen
        Vector3 pos = Vector3.Lerp(startPos, end, e) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * arc);

        transform.position = pos;
        transform.localScale = Vector3.Lerp(startScale, startScale * 0.4f, k);

        if (k >= 1f)
        {
            if (onArrive != null) onArrive();
            Destroy(gameObject);
        }
    }
}