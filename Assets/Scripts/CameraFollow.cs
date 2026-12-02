using UnityEngine;

/// <summary>
/// CameraFollow.cs — smooth behind-car chase camera with a little look-ahead.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public Transform Target;
    public Vector3 Offset = new Vector3(0f, 3.4f, -7.5f);
    public float PositionSmooth = 6f;
    public float LookAhead = 10f;

    void LateUpdate()
    {
        if (Target == null) return;

        Vector3 wanted = Target.position + Offset;
        wanted.x = Target.position.x * 0.6f; // only partly follow lane changes
        transform.position = Vector3.Lerp(transform.position, wanted,
            1f - Mathf.Exp(-PositionSmooth * Time.deltaTime));

        Vector3 look = Target.position + Vector3.forward * LookAhead + Vector3.up * 1.2f;
        transform.LookAt(look);
    }
}
