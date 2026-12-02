using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUDManager.cs — in-race HUD (per spec): speedometer, coins counter,
/// distance, pause button, pause panel, game-over panel, plus
/// countDailyCash() for the once-per-day coin bonus. Also shows floating
/// reward toasts (+50 NEAR MISS etc.).
/// </summary>
public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance { get; private set; }

    Canvas _canvas;
    GameObject _raceHud, _pausePanel, _gameOverPanel;

    Component _speedLabel, _coinsLabel, _distanceLabel, _rewardLabel, _goStats;
    Image _speedBarFill, _rewardBg;
    float _rewardTimer;
    bool _dailyChecked;

    void Awake()
    {
        Instance = this;
    }

    /// <summary>Called by the Bootstrap after MManager.BuildUI (reuses its canvas).</summary>
    public void BuildUI()
    {
        Canvas existing = FindObjectOfType<Canvas>();
        _canvas = existing != null ? existing : UIFactory.CreateCanvas("HUDCanvas");
        if (existing != null) existing.sortingOrder = 10;
        var root = _canvas.transform;

        Color hudBg = new Color(0f, 0f, 0f, 0.35f);
        Color accent = new Color(0.98f, 0.75f, 0.10f);
        Color btnDark = new Color(0.18f, 0.20f, 0.26f);

        // ── RACE HUD ─────────────────────────────────────────────
        _raceHud = new GameObject("RaceHUD", typeof(RectTransform));
        _raceHud.transform.SetParent(root, false);
        StretchFull(_raceHud.GetComponent<RectTransform>());
        var h = _raceHud.transform;

        // Top-left: distance.
        UIFactory.Rect(h, "DistBg", new Vector2(0f, 1f), new Vector2(20f, -20f),
            new Vector2(340f, 70f), hudBg);
        _distanceLabel = UIFactory.Label(h, "0 m", 40f, Color.white, TextAnchor.MiddleLeft,
            new Vector2(0f, 1f), new Vector2(40f, -20f), new Vector2(300f, 70f), bold: true);

        // Top-right: coins.
        UIFactory.Rect(h, "CoinsBg", new Vector2(1f, 1f), new Vector2(-20f, -20f),
            new Vector2(360f, 70f), hudBg);
        _coinsLabel = UIFactory.Label(h, "COINS: 0", 40f, accent, TextAnchor.MiddleRight,
            new Vector2(1f, 1f), new Vector2(-40f, -20f), new Vector2(320f, 70f), bold: true);

        // Top-centre: pause button.
        UIFactory.Button(h, "BtnPause", "II",
            new Vector2(0.5f, 1f), new Vector2(0f, -25f), new Vector2(90f, 70f),
            btnDark, () => GameManager.Instance.PauseGame(), 36f);

        // Bottom-right: speedometer (number + bar).
        UIFactory.Rect(h, "SpeedBg", new Vector2(1f, 0f), new Vector2(-20f, 20f),
            new Vector2(420f, 130f), hudBg);
        _speedLabel = UIFactory.Label(h, "0 km/h", 56f, Color.white, TextAnchor.LowerRight,
            new Vector2(1f, 0f), new Vector2(-40f, 26f), new Vector2(380f, 70f), bold: true);

        UIFactory.Rect(h, "SpeedBarBg", new Vector2(1f, 0f), new Vector2(-40f, 118f),
            new Vector2(380f, 16f), new Color(1f, 1f, 1f, 0.20f));
        _speedBarFill = UIFactory.Rect(h, "SpeedBarFill", new Vector2(1f, 0f),
            new Vector2(-40f, 118f), new Vector2(380f, 16f), accent);
        _speedBarFill.rectTransform.pivot = new Vector2(1f, 0.5f); // shrinks from the left

        // Bottom-left: BRAKE (hold). Right of it: GAS (hold).
        BuildHoldButton(h, "BtnBrake", "BRAKE", new Vector2(0f, 0f),
            new Vector2(30f, 30f), new Vector2(240f, 170f),
            new Color(0.75f, 0.25f, 0.20f), GameManager.Instance.Player.SetBrakeHeld);

        BuildHoldButton(h, "BtnAccel", "GAS", new Vector2(1f, 0f),
            new Vector2(-300f, 30f), new Vector2(240f, 170f),
            new Color(0.15f, 0.55f, 0.30f), GameManager.Instance.Player.SetAccelHeld);

        // Reward toast (centre-top).
        _rewardBg = UIFactory.Rect(h, "RewardBg", new Vector2(0.5f, 1f),
            new Vector2(0f, -140f), new Vector2(620f, 80f), new Color(0f, 0f, 0f, 0.55f));
        _rewardBg.raycastTarget = false;
        _rewardLabel = UIFactory.Label(h, "", 44f, accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(700f, 80f), bold: true);
        _rewardBg.gameObject.SetActive(false);

        // ── PAUSE PANEL ──────────────────────────────────────────
        _pausePanel = UIFactory.Panel(root, "Pause", new Color(0f, 0f, 0f, 0.72f));
        var pz = _pausePanel.transform;
        UIFactory.Rect(pz, "Box", new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(720f, 560f), new Color(0.10f, 0.12f, 0.18f, 1f));
        UIFactory.Label(pz, "PAUSED", 60f, accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(600f, 80f), bold: true);
        UIFactory.Button(pz, "BtnResume", "RESUME",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(440f, 90f),
            new Color(0.15f, 0.60f, 0.30f), () => GameManager.Instance.ResumeGame(), 38f);
        UIFactory.Button(pz, "BtnRestart", "RESTART",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(440f, 90f),
            new Color(0.15f, 0.35f, 0.70f), () => GameManager.Instance.RestartRace(), 38f);
        UIFactory.Button(pz, "BtnMenu", "MAIN MENU",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -180f), new Vector2(440f, 90f),
            btnDark, () => GameManager.Instance.ReturnToMenu(), 36f);
        _pausePanel.SetActive(false);

        // ── GAME OVER PANEL ──────────────────────────────────────
        _gameOverPanel = UIFactory.Panel(root, "GameOver", new Color(0f, 0f, 0f, 0.78f));
        var go = _gameOverPanel.transform;
        UIFactory.Rect(go, "Box", new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(780f, 640f), new Color(0.10f, 0.12f, 0.18f, 1f));
        UIFactory.Label(go, "CRASHED!", 64f, new Color(0.95f, 0.30f, 0.25f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), new Vector2(700f, 90f), bold: true);

        _goStats = UIFactory.Label(go, "", 36f, Color.white, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(700f, 200f));

        UIFactory.Button(go, "BtnRestart", "RACE AGAIN",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(480f, 95f),
            new Color(0.15f, 0.60f, 0.30f), () => GameManager.Instance.RestartRace(), 40f);
        UIFactory.Button(go, "BtnMenu", "MAIN MENU",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -230f), new Vector2(480f, 95f),
            btnDark, () => GameManager.Instance.ReturnToMenu(), 38f);
        _gameOverPanel.SetActive(false);
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    void BuildHoldButton(Transform parent, string name, string label,
        Vector2 anchor, Vector2 pos, Vector2 size, Color bg, System.Action<bool> onChanged)
    {
        Button btn = UIFactory.Button(parent, name, label, anchor, pos, size, bg, null, 40f);
        var hold = btn.gameObject.AddComponent<HoldButton>();
        hold.OnChanged += onChanged;
    }

    // ───────────────────────── Race HUD API ─────────────────────────

    public void ShowRaceUI()
    {
        _raceHud.SetActive(true);
        _pausePanel.SetActive(false);
        _gameOverPanel.SetActive(false);
        HideReward();
    }

    public void HideAllRaceUI()
    {
        _raceHud.SetActive(false);
        _pausePanel.SetActive(false);
        _gameOverPanel.SetActive(false);
        HideReward();
    }

    public void RefreshRace(float speedKmh, float distance, int runCoins)
    {
        if (!_raceHud.activeSelf) return;

        UIFactory.SetText(_speedLabel, Mathf.RoundToInt(speedKmh) + " km/h");
        UIFactory.SetText(_distanceLabel, Mathf.RoundToInt(distance) + " m");
        UIFactory.SetText(_coinsLabel, "COINS: " + runCoins.ToString("N0"));

        float top = GameManager.Instance.Player.TopSpeedWithUpgrades();
        float t = Mathf.Clamp01(speedKmh / Mathf.Max(1f, top));
        _speedBarFill.rectTransform.sizeDelta = new Vector2(380f * t, 16f);
    }

    // ───────────────────────── Panels ─────────────────────────

    public void ShowPausePanel() { _pausePanel.SetActive(true); }
    public void HidePausePanel() { _pausePanel.SetActive(false); }

    public void ShowGameOver(int distance, int bestScore, int runCoins)
    {
        UIFactory.SetText(_goStats,
            "Distance:  " + distance.ToString("N0") + " m\n" +
            "Best:  " + bestScore.ToString("N0") + " m\n" +
            "Coins earned:  +" + runCoins.ToString("N0"));
        _gameOverPanel.SetActive(true);
    }

    // ───────────────────────── Reward toast ─────────────────────────

    public void ShowReward(string text)
    {
        if (_rewardLabel == null) return;
        UIFactory.SetText(_rewardLabel, text);
        _rewardBg.gameObject.SetActive(true);
        _rewardTimer = 1.6f;
    }

    void HideReward()
    {
        if (_rewardBg != null) _rewardBg.gameObject.SetActive(false);
        _rewardTimer = 0f;
    }

    void Update()
    {
        if (_rewardTimer > 0f)
        {
            _rewardTimer -= Time.unscaledDeltaTime;
            if (_rewardTimer <= 0f) HideReward();
        }

        if (!_dailyChecked && SaveGameManager.Instance != null)
        {
            _dailyChecked = true;
            countDailyCash();
        }
    }

    // ───────────────────────── Daily cash (spec) ─────────────────────────

    /// <summary>SPEC: countDailyCash() — grant a daily coin bonus once per calendar day.</summary>
    public void countDailyCash()
    {
        SaveGameManager save = SaveGameManager.Instance;
        if (save == null) return;

        string today = System.DateTime.UtcNow.ToString("yyyy-MM-dd");
        if (save.Data.lastDailyCashDate == today) return;

        save.Data.lastDailyCashDate = today;
        SecureSaveGameManager.AddCoins(GameConstants.DailyCashReward);
        save.Save();
        MManager.Instance.updateTotalCoinsLabel();
        ShowReward("DAILY CASH +" + GameConstants.DailyCashReward.ToString("N0"));
    }
}
