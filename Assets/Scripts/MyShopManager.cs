using UnityEngine;

/// <summary>
/// MyShopManager.cs — fake in-app shop for the offline demo (per spec).
/// NO real money, NO IAP SDK: "coin packs" are purchased WITH coins so the
/// purchase flow can be tested end-to-end. Edit the pack table below to
/// change the offers.
/// </summary>
public class MyShopManager : MonoBehaviour
{
    public static MyShopManager Instance { get; private set; }

    [System.Serializable]
    public class CoinPack
    {
        public string displayName;
        public int costCoins;   // paid from the player's coin balance
        public int grantCoins;  // coins granted on purchase

        public CoinPack(string name, int cost, int grant)
        {
            displayName = name;
            costCoins = cost;
            grantCoins = grant;
        }
    }

    /// <summary>The test packs — costs are in COINS, never real money.</summary>
    public CoinPack[] Packs { get; private set; } =
    {
        new CoinPack("Pocket Pack", 100, 1000),
        new CoinPack("Driver Pack", 500, 5500),
        new CoinPack("Highway Pack", 2000, 24000),
        new CoinPack("Tycoon Pack", 5000, 65000)
    };

    void Awake()
    {
        Instance = this;
    }

    /// <summary>Attempt to buy a pack with coins. True on success.</summary>
    public bool TryBuyPack(int packIndex)
    {
        if (packIndex < 0 || packIndex >= Packs.Length) return false;
        CoinPack pack = Packs[packIndex];

        if (!SecureSaveGameManager.TrySpendCoins(pack.costCoins)) return false;
        SecureSaveGameManager.AddCoins(pack.grantCoins);
        SaveGameManager.Instance.Save();
        return true;
    }
}
