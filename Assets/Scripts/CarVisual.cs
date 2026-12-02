using UnityEngine;

/// <summary>
/// CarVisual.cs — runtime wrapper for a procedurally built car.
/// Holds the wheel transforms so they can spin, and the paint renderers so
/// the garage colour picker can recolour the body.
/// </summary>
public class CarVisual : MonoBehaviour
{
    Transform[] _wheels = new Transform[0];
    Renderer[] _paintRenderers = new Renderer[0];

    public void Bind(Transform[] wheels, Renderer[] paintRenderers)
    {
        _wheels = wheels;
        _paintRenderers = paintRenderers;
    }

    public void SpinWheels(float degrees)
    {
        // Pivots have identity rotation and the car drives along +Z,
        // so rolling = rotation around the X axis (the axle direction).
        for (int i = 0; i < _wheels.Length; i++)
            if (_wheels[i] != null)
                _wheels[i].Rotate(Vector3.right, degrees, Space.Self);
    }

    /// <summary>Recolour the car body (garage colour picker).</summary>
    public void SetPaint(Color color)
    {
        Material mat = MaterialLib.Get(color, 0.55f, 0.7f);
        for (int i = 0; i < _paintRenderers.Length; i++)
            if (_paintRenderers[i] != null)
                _paintRenderers[i].sharedMaterial = mat;
    }
}
