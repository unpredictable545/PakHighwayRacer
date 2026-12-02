using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loads every CarProperties asset from Assets/Resources/Cars.
/// If no assets exist yet (fresh clone), it builds the five default cars
/// from code so the game always runs. Use the editor menu
/// "Pak Highway Racer > Create Car Assets" to get Inspector-editable assets.
/// </summary>
public static class CarDatabase
{
    static List<CarProperties> _cars = new List<CarProperties>();

    public static IReadOnlyList<CarProperties> All => _cars;

    public static void Load()
    {
        _cars.Clear();

        // Prefer real assets so designers can edit them.
        CarProperties[] fromResources = Resources.LoadAll<CarProperties>("Cars");
        if (fromResources != null && fromResources.Length > 0)
        {
            _cars.AddRange(fromResources);
            _cars.Sort((a, b) => a.carID.CompareTo(b.carID));
            return;
        }

        // Fallback: identical defaults built in memory (see README "Add a new car").
        Debug.Log("[CarDatabase] No CarProperties assets found — creating default cars in memory.");
        foreach (CarProperties def in DefaultCars()) _cars.Add(def);
    }

    public static CarProperties Get(int carID)
    {
        for (int i = 0; i < _cars.Count; i++)
            if (_cars[i].carID == carID) return _cars[i];
        return _cars.Count > 0 ? _cars[0] : null;
    }

    /// <summary>The 5 original cars from the game design spec.</summary>
    public static CarProperties[] DefaultCars()
    {
        Color[] palette = DefaultPalette();

        CarProperties falcon = ScriptableObject.CreateInstance<CarProperties>();
        falcon.carID = 0; falcon.carName = "Lahore Falcon";
        falcon.bodyShape = CarBodyShape.Sedan;
        falcon.topSpeed = 120f; falcon.acceleration = 28f; falcon.braking = 45f; falcon.handling = 9f;
        falcon.price = 0; falcon.defaultColorIndex = 0;
        falcon.colorOptions = (Color[])palette.Clone();

        CarProperties storm = ScriptableObject.CreateInstance<CarProperties>();
        storm.carID = 1; storm.carName = "Ravi Storm";
        storm.bodyShape = CarBodyShape.Sport;
        storm.topSpeed = 150f; storm.acceleration = 30f; storm.braking = 48f; storm.handling = 10f;
        storm.price = 5000; storm.defaultColorIndex = 1;
        storm.colorOptions = (Color[])palette.Clone();

        CarProperties desert = ScriptableObject.CreateInstance<CarProperties>();
        desert.carID = 2; desert.carName = "GT Desert King";
        desert.bodyShape = CarBodyShape.SUV;
        desert.topSpeed = 180f; desert.acceleration = 32f; desert.braking = 50f; desert.handling = 10f;
        desert.price = 15000; desert.defaultColorIndex = 2;
        desert.colorOptions = (Color[])palette.Clone();

        CarProperties phantom = ScriptableObject.CreateInstance<CarProperties>();
        phantom.carID = 3; phantom.carName = "Chenab Phantom";
        phantom.bodyShape = CarBodyShape.Coupe;
        phantom.topSpeed = 210f; phantom.acceleration = 34f; phantom.braking = 52f; phantom.handling = 11f;
        phantom.price = 30000; phantom.defaultColorIndex = 3;
        phantom.colorOptions = (Color[])palette.Clone();

        CarProperties indus = ScriptableObject.CreateInstance<CarProperties>();
        indus.carID = 4; indus.carName = "Indus Hyper";
        indus.bodyShape = CarBodyShape.Hyper;
        indus.topSpeed = 240f; indus.acceleration = 36f; indus.braking = 55f; indus.handling = 12f;
        indus.price = 60000; indus.defaultColorIndex = 4;
        indus.colorOptions = (Color[])palette.Clone();

        return new[] { falcon, storm, desert, phantom, indus };
    }

    /// <summary>The 5 selectable colours (also each car's signature colour by index).</summary>
    public static Color[] DefaultPalette()
    {
        return new[]
        {
            new Color(0.85f, 0.10f, 0.12f), // Red
            new Color(0.10f, 0.30f, 0.85f), // Blue
            new Color(0.05f, 0.05f, 0.06f), // Black
            new Color(0.75f, 0.77f, 0.80f), // Silver
            new Color(0.90f, 0.70f, 0.20f)  // Gold
        };
    }
}
