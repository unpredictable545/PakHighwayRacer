using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Per-car progress persisted in the save file.</summary>
[Serializable]
public class CarSaveData
{
    public int carID;
    public bool unlocked;
    public int speedLevel;
    public int brakingLevel;
    public int handlingLevel;
    public int colorIndex;
    public int wheelIndex;
}

/// <summary>Root save-game object — serialized to JSON and stored in PlayerPrefs.</summary>
[Serializable]
public class SaveData
{
    public int totalCoins;
    public int totalDistance;      // cumulative metres driven (all races)
    public int bestScore;          // best single-race distance (metres)
    public int selectedCarID;
    public bool soundOn = true;
    public bool vibrationOn = true;
    public int qualityLevel = 1;   // 0 = Low, 1 = Medium, 2 = High
    public int environmentIndex;   // 0 = City, 1 = Desert, 2 = Night City
    public bool nightMode;         // day/night toggle for City & Desert
    public string lastDailyCashDate = "";
    public List<CarSaveData> cars = new List<CarSaveData>();
}

/// <summary>
/// SaveGameManager.cs — all persistence via PlayerPrefs + JSON (per spec).
/// Holds: totalCoins, totalDistance, bestScore, and per-car unlocked status,
/// speed/braking/handling levels, colours and wheels.
/// Coin/ownership values are additionally mirrored (encrypted) by SecureSaveGameManager.
/// </summary>
public class SaveGameManager
{
    const string PrefKey = "PHR_SaveData_v1";

    public static SaveGameManager Instance { get; private set; }
    public SaveData Data { get; private set; }

    /// <summary>Call once at boot, AFTER CarDatabase.Load().</summary>
    public static SaveGameManager CreateAndLoad()
    {
        Instance = new SaveGameManager();
        Instance.LoadInternal();
        return Instance;
    }

    void LoadInternal()
    {
        string json = PlayerPrefs.GetString(PrefKey, "");
        bool firstLaunch = string.IsNullOrEmpty(json);

        Data = firstLaunch ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
        if (Data == null) Data = new SaveData();
        if (Data.cars == null) Data.cars = new List<CarSaveData>();

        // First launch: grant the starter coin pouch (edit in GameConstants).
        if (firstLaunch) Data.totalCoins = GameConstants.StartingCoins;

        EnsureCarEntries();
    }

    /// <summary>Make sure every car in the database has a save entry.</summary>
    void EnsureCarEntries()
    {
        IReadOnlyList<CarProperties> defs = CarDatabase.All;
        for (int i = 0; i < defs.Count; i++)
        {
            int id = defs[i].carID;
            if (GetCar(id) == null)
            {
                Data.cars.Add(new CarSaveData
                {
                    carID = id,
                    unlocked = defs[i].price <= 0,      // free starter cars are unlocked
                    colorIndex = Mathf.Clamp(defs[i].defaultColorIndex, 0, 4),
                    wheelIndex = 0
                });
            }
        }
    }

    public CarSaveData GetCar(int carID)
    {
        for (int i = 0; i < Data.cars.Count; i++)
            if (Data.cars[i].carID == carID) return Data.cars[i];
        return null;
    }

    public CarSaveData GetOrCreateCar(int carID)
    {
        CarSaveData c = GetCar(carID);
        if (c == null)
        {
            c = new CarSaveData { carID = carID };
            Data.cars.Add(c);
        }
        return c;
    }

    public void Save()
    {
        PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public void AddCoins(int amount)
    {
        Data.totalCoins = Mathf.Max(0, Data.totalCoins + amount);
    }

    public bool TrySpendCoins(int amount)
    {
        if (amount < 0 || Data.totalCoins < amount) return false;
        Data.totalCoins -= amount;
        return true;
    }

    /// <summary>Full wipe of progress (settings are kept).</summary>
    public void ResetProgress()
    {
        var settings = Data; // keep reference to settings fields
        bool sound = settings.soundOn, vib = settings.vibrationOn;
        int q = settings.qualityLevel, env = settings.environmentIndex;
        bool night = settings.nightMode;
        string daily = settings.lastDailyCashDate;

        Data = new SaveData
        {
            totalCoins = GameConstants.StartingCoins,
            soundOn = sound,
            vibrationOn = vib,
            qualityLevel = q,
            environmentIndex = env,
            nightMode = night,
            lastDailyCashDate = daily
        };
        EnsureCarEntries();
        Save();
    }
}
