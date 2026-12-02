using UnityEngine;

public enum GameState { Menu, Racing, Paused, GameOver }

/// <summary>
/// GameManager.cs — owns the game state machine and race scoring:
/// near-miss +50, overtake +20, distance bonus every 500 m, crash → game over.
/// Also commits race results to the save game.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameState State { get; private set; } = GameState.Menu;
    public CarController Player { get; set; }

    /// <summary>Coins earned in the CURRENT race (committed on game over).</summary>
    public int RunCoins { get; private set; }

    int _nextDistanceBonus;

    void Awake()
    {
        Instance = this;
    }

    // ───────────────────────── Race flow ─────────────────────────

    public void StartRace()
    {
        State = GameState.Racing;
        Time.timeScale = 1f;
        RunCoins = 0;
        _nextDistanceBonus = GameConstants.DistanceBonusInterval;

        RoadManager.Instance.ResetRoad();
        Player.ResetForRace();
        TrafficManager.Instance.Clear();

        MManager.Instance.HideAllPanels();
        HUDManager.Instance.ShowRaceUI();
        EngineSound.Instance.SetRacing(true);
    }

    void Update()
    {
        if (State != GameState.Racing || Player == null) return;

        float distance = Player.DistanceTravelled;

        // Distance bonus every N metres.
        while (distance >= _nextDistanceBonus)
        {
            _nextDistanceBonus += GameConstants.DistanceBonusInterval;
            AwardCoins(GameConstants.DistanceBonusCoins, "DISTANCE BONUS");
        }

        HUDManager.Instance.RefreshRace(Player.SpeedKmh, distance, RunCoins);
    }

    public void AwardCoins(int amount, string reason)
    {
        RunCoins += amount;
        HUDManager.Instance.ShowReward("+" + amount + "  " + reason);
    }

    /// <summary>Called by TrafficManager when the player passes a traffic car.</summary>
    public void OnCarPassed(bool nearMiss)
    {
        if (State != GameState.Racing) return;
        AwardCoins(
            nearMiss ? GameConstants.NearMissReward : GameConstants.OvertakeReward,
            nearMiss ? "NEAR MISS!" : "OVERTAKE!");
    }

    /// <summary>Called by TrafficManager on collision.</summary>
    public void OnCrash()
    {
        if (State != GameState.Racing) return;
        State = GameState.GameOver;
        EngineSound.Instance.SetRacing(false);

        int distance = Mathf.FloorToInt(Player.DistanceTravelled);

        // Commit rewards and records.
        SecureSaveGameManager.AddCoins(RunCoins);
        SaveGameManager save = SaveGameManager.Instance;
        save.Data.totalDistance += distance;
        if (distance > save.Data.bestScore) save.Data.bestScore = distance;
        save.Save();

#if UNITY_ANDROID && !UNITY_EDITOR
        if (save.Data.vibrationOn) Handheld.Vibrate();
#endif
        HUDManager.Instance.ShowGameOver(distance, save.Data.bestScore, RunCoins);
    }

    // ───────────────────────── Pause / resume ─────────────────────────

    public void PauseGame()
    {
        if (State != GameState.Racing) return;
        State = GameState.Paused;
        Time.timeScale = 0f;
        EngineSound.Instance.SetRacing(false);
        HUDManager.Instance.ShowPausePanel();
    }

    public void ResumeGame()
    {
        if (State != GameState.Paused) return;
        State = GameState.Racing;
        Time.timeScale = 1f;
        EngineSound.Instance.SetRacing(true);
        HUDManager.Instance.HidePausePanel();
    }

    public void RestartRace()
    {
        Time.timeScale = 1f;
        StartRace(); // ShowRaceUI() also hides pause + game-over panels
    }

    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        State = GameState.Menu;
        EngineSound.Instance.SetRacing(false);

        TrafficManager.Instance.Clear();
        RoadManager.Instance.ResetRoad();
        Player.ResetForRace();

        HUDManager.Instance.HideAllRaceUI();
        MManager.Instance.ShowMainMenu();
    }
}
