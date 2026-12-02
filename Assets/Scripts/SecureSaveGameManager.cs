using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// SecureSaveGameManager.cs — wrapper over SaveGameManager (per spec).
/// Coins and car-ownership are mirrored into PlayerPrefs as XOR + Base64
/// "encrypted" strings. On load the encrypted mirror (when present) is
/// authoritative and overwrites the plain JSON values, so editing the plain
/// save alone has no effect.
///
/// NOTE: XOR + Base64 is obfuscation for an offline demo — it is NOT real
/// cryptography. That is intentional per the game spec.
/// </summary>
public static class SecureSaveGameManager
{
    const string CoinsKey = "PHR_Sec_Coins_v1";
    const string UnlocksKey = "PHR_Sec_Unlocks_v1";
    static readonly byte[] XorKey = Encoding.UTF8.GetBytes("PakHighwayRacer::OfflineDemo::2026");

    /// <summary>Call once at boot, AFTER SaveGameManager.CreateAndLoad().</summary>
    public static void Initialize()
    {
        SaveGameManager save = SaveGameManager.Instance;

        // 1) Encrypted coin mirror wins over the plain JSON value.
        string encCoins = PlayerPrefs.GetString(CoinsKey, "");
        if (!string.IsNullOrEmpty(encCoins))
        {
            string plain = Decode(encCoins);
            int coins;
            if (plain != null && int.TryParse(plain, out coins))
                save.Data.totalCoins = Mathf.Max(0, coins);
        }

        // 2) Encrypted unlock mirror wins over the plain JSON flags.
        string encUnlocks = PlayerPrefs.GetString(UnlocksKey, "");
        if (!string.IsNullOrEmpty(encUnlocks))
        {
            string plain = Decode(encUnlocks);
            if (plain != null)
            {
                HashSet<int> ids = ParseIds(plain);
                List<CarSaveData> cars = save.Data.cars;
                for (int i = 0; i < cars.Count; i++)
                    cars[i].unlocked = ids.Contains(cars[i].carID);
            }
        }

        RefreshMirrors();
    }

    /// <summary>Write the current coins + ownership state into the encrypted mirrors.</summary>
    public static void RefreshMirrors()
    {
        SaveData d = SaveGameManager.Instance.Data;

        PlayerPrefs.SetString(CoinsKey, Encode(d.totalCoins.ToString()));

        var sb = new StringBuilder();
        for (int i = 0; i < d.cars.Count; i++)
        {
            if (!d.cars[i].unlocked) continue;
            if (sb.Length > 0) sb.Append(',');
            sb.Append(d.cars[i].carID);
        }
        PlayerPrefs.SetString(UnlocksKey, Encode(sb.ToString()));
        PlayerPrefs.Save();
    }

    // ── Convenience API used by the UI ─────────────────────────────

    public static int Coins => SaveGameManager.Instance.Data.totalCoins;

    public static void AddCoins(int amount)
    {
        SaveGameManager.Instance.AddCoins(amount);
        RefreshMirrors();
    }

    public static bool TrySpendCoins(int amount)
    {
        if (!SaveGameManager.Instance.TrySpendCoins(amount)) return false;
        RefreshMirrors();
        return true;
    }

    public static void SetUnlocked(int carID, bool unlocked)
    {
        SaveGameManager.Instance.GetOrCreateCar(carID).unlocked = unlocked;
        RefreshMirrors();
    }

    public static bool IsUnlocked(int carID)
    {
        CarSaveData c = SaveGameManager.Instance.GetCar(carID);
        return c != null && c.unlocked;
    }

    // ── XOR + Base64 plumbing ──────────────────────────────────────

    static string Encode(string plain)
    {
        byte[] raw = Encoding.UTF8.GetBytes(plain);
        byte[] xored = Xor(raw);
        return System.Convert.ToBase64String(xored);
    }

    static string Decode(string b64)
    {
        try
        {
            byte[] xored = System.Convert.FromBase64String(b64);
            byte[] raw = Xor(xored);
            return Encoding.UTF8.GetString(raw);
        }
        catch
        {
            return null; // corrupt / tampered mirror → caller keeps JSON value
        }
    }

    static byte[] Xor(byte[] input)
    {
        byte[] output = new byte[input.Length];
        for (int i = 0; i < input.Length; i++)
            output[i] = (byte)(input[i] ^ XorKey[i % XorKey.Length]);
        return output;
    }

    static HashSet<int> ParseIds(string csv)
    {
        var ids = new HashSet<int>();
        if (string.IsNullOrEmpty(csv)) return ids;
        string[] parts = csv.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            int id;
            if (int.TryParse(parts[i], out id)) ids.Add(id);
        }
        return ids;
    }
}
