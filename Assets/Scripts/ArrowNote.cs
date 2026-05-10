using UnityEngine;

/// <summary>
/// Spada w dół. Wszystko inne robi RhythmLane.
/// </summary>
public class ArrowNote : MonoBehaviour
{
    public bool WasHit { get; set; } = false;
    public float speed = 5f;

    void Update()
    {
        transform.Translate(Vector3.down * speed * Time.deltaTime, Space.World);
    }
}
