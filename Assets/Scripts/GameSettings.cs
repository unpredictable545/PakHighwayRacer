using UnityEngine;

/// <summary>
/// GameSettings.cs — applies the Settings menu options (quality tiers,
/// sound master switch) to the engine.
/// </summary>
public static class GameSettings
{
    /// <summary>0 = Low, 1 = Medium, 2 = High.</summary>
    public static void ApplyQuality(int tier)
    {
        switch (Mathf.Clamp(tier, 0, 2))
        {
            case 0: // Low — shadows off, no AA, cheapest lighting
                QualitySettings.pixelLightCount = 0;
                QualitySettings.shadows = ShadowQuality.Disable;
                QualitySettings.shadowDistance = 0f;
                QualitySettings.antiAliasing = 0;
                break;
            case 1: // Medium
                QualitySettings.pixelLightCount = 1;
                QualitySettings.shadows = ShadowQuality.HardOnly;
                QualitySettings.shadowDistance = 60f;
                QualitySettings.antiAliasing = 2;
                break;
            default: // High
                QualitySettings.pixelLightCount = 2;
                QualitySettings.shadows = ShadowQuality.All;
                QualitySettings.shadowDistance = 120f;
                QualitySettings.antiAliasing = 4;
                break;
        }
        QualitySettings.vSyncCount = 0;
    }

    public static void SetSound(bool on)
    {
        AudioListener.volume = on ? 1f : 0f;
    }
}
