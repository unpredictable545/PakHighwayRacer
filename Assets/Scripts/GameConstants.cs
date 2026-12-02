using UnityEngine;

/// <summary>
/// All economy and gameplay tunables in one place.
/// Edit these numbers to rebalance the whole game — see README.md.
/// </summary>
public static class GameConstants
{
    // ───────────────────────── Economy ─────────────────────────
    // Coins a brand-new player starts with (first launch only).
    public const int StartingCoins = 5000;

    // Scoring rewards during a race.
    public const int NearMissReward = 50;        // passing a car very close
    public const int OvertakeReward = 20;        // passing a car cleanly
    public const int DistanceBonusCoins = 100;   // awarded...
    public const int DistanceBonusInterval = 500; // ...every 500 metres

    // Daily login reward (HUDManager.countDailyCash).
    public const int DailyCashReward = 500;

    // ───────────────────────── Upgrades ─────────────────────────
    // Cost of upgrading a stat ONE level = baseCost * (currentLevel + 1).
    public const int SpeedUpgradeBaseCost = 500;
    public const int BrakeUpgradeBaseCost = 400;
    public const int HandlingUpgradeBaseCost = 400;
    public const int MaxUpgradeLevel = 5;        // 5 levels per stat (spec)

    // Per-level effects.
    public const float TopSpeedPerLevel = 5f;    // km/h added to top speed
    public const float BrakePerLevel = 0.15f;    // +15% braking per level
    public const float HandlingPerLevel = 0.12f; // +12% lane response per level

    // ───────────────────────── Race / road ─────────────────────────
    public const int LaneCount = 3;
    public const float LaneWidth = 3.5f;         // metres between lane centres
    public const float BaseSpeedKmh = 70f;       // starting cruise speed
    public const float SpeedRampPerSecond = 1.1f;// how fast the target speed grows
    public const float MinimumSpeedKmh = 40f;    // you always keep rolling

    // ───────────────────────── Traffic ─────────────────────────
    public const float TrafficMinKmh = 40f;
    public const float TrafficMaxKmh = 95f;
    public const float TrafficSpawnAhead = 160f; // metres in front of the player
    public const float TrafficDespawnBehind = 60f;

    // ───────────────────────── Misc ─────────────────────────
    public const int TargetFrameRate = 60;
}
