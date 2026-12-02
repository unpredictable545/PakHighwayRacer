using UnityEngine;

/// <summary>
/// TrafficCar.cs — one pooled AI traffic car.
/// Moves forward at its own speed; the TrafficManager handles pass/crash checks.
/// </summary>
public class TrafficCar : MonoBehaviour
{
    public float SpeedKmh;
    public bool Active;
    public bool Passed;

    /// <summary>Smallest lateral distance to the player while they were close — used for near-miss detection.</summary>
    public float MinLateral { get; private set; }

    public void Activate(float speed, Vector3 position)
    {
        SpeedKmh = speed;
        Active = true;
        Passed = false;
        MinLateral = float.MaxValue;
        transform.position = position;
        gameObject.SetActive(true);
    }

    public void Deactivate()
    {
        Active = false;
        gameObject.SetActive(false);
    }

    public void Tick(float dt)
    {
        if (!Active) return;
        transform.position += Vector3.forward * (SpeedKmh / 3.6f * dt);
    }

    public void ObserveLateral(float playerX)
    {
        if (Passed) return;
        float lateral = Mathf.Abs(playerX - transform.position.x);
        if (lateral < MinLateral) MinLateral = lateral;
    }
}
