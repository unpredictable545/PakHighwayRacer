using UnityEngine;

/// <summary>Body shapes the procedural builder knows how to construct.</summary>
public enum CarBodyShape { Sedan, Sport, SUV, Coupe, Hyper }

/// <summary>
/// Data for one purchasable/selectable car.
/// Create instances via Assets > Create > Pak Highway Racer > Car,
/// or use the auto-generated assets in Assets/Resources/Cars (menu:
/// Pak Highway Racer > Create Car Assets). Every value is editable in the Inspector.
/// </summary>
[CreateAssetMenu(fileName = "Car", menuName = "Pak Highway Racer/Car")]
public class CarProperties : ScriptableObject
{
    [Header("Identity")]
    public int carID;                 // unique, must match save-game entry
    public string carName;
    public CarBodyShape bodyShape = CarBodyShape.Sedan;

    [Header("Performance")]
    [Tooltip("Top speed in km/h.")]
    public float topSpeed = 120f;
    [Tooltip("Acceleration in km/h per second.")]
    public float acceleration = 28f;
    [Tooltip("Braking power in km/h per second.")]
    public float braking = 45f;
    [Tooltip("Lane-change responsiveness (higher = snappier).")]
    public float handling = 9f;

    [Header("Economy")]
    [Tooltip("Coin price. 0 = free starter car.")]
    public int price = 0;

    [Header("Customisation")]
    [Tooltip("Exactly 5 colours the player can pick in the garage.")]
    public Color[] colorOptions = new Color[5];
    [Tooltip("Which of the 5 colours this car ships with.")]
    public int defaultColorIndex = 0;

    /// <summary>Safe accessor — clamps any out-of-range index.</summary>
    public Color GetColor(int index)
    {
        if (colorOptions == null || colorOptions.Length == 0) return Color.red;
        return colorOptions[Mathf.Clamp(index, 0, colorOptions.Length - 1)];
    }
}
