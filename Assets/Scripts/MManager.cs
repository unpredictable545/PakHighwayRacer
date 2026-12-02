using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// MManager.cs — main menu, garage and shop UI (per spec).
/// Public API used by buttons:
///   buyCarPressed(int carID)  — purchase a car in the garage
///   buyCash(int packIndex)    — "buy" a coin pack from MyShopManager (fake, coins only)
///   updateTotalCoinsLabel()   — refresh every visible coin label
///   notEnoughCoins()          — show the "not enough coins" popup
/// Settings (sound / vibration / quality / day-night / environment) live here too.
/// </summary>
public class MManager : MonoBehaviour
{
    public static MManager Instance { get; private set; }

    Canvas _canvas;
    GameObject _mainMenu, _garage, _settings, _notEnoughPopup, _shopPanel;

    Component _menuCoinsLabel;

    // Garage state.
    int _viewCarID;
    Component _garageCoinsLabel, _garageStats, _garageActionLabel, _garageNameLabel, _wheelLabel;
    Button _garageActionButton;
    readonly List<Component> _carRowLabels = new List<Component>();
    readonly List<Button> _carRowButtons = new List<Button>();
    readonly List<Component> _carRowButtonTexts = new List<Component>();
    readonly List<Image> _colorSwatches = new List<Image>();
    Component _upgradeSpeedLabel, _upgradeBrakeLabel, _upgradeHandleLabel;
    Button _upgradeSpeedBtn, _upgradeBrakeBtn, _upgradeHandleBtn;

    // Settings value labels + buttons.
    Component _setSoundLabel, _setVibLabel, _setQualityLabel, _setDayNightLabel, _setEnvLabel;

    // Coin labels across all panels.
    readonly List<Component> _coinLabels = new List<Component>();

    void Awake()
    {
        Instance = this;
    }

    /// <summary>Called by the Bootstrap. Builds every menu panel.</summary>
    public void BuildUI()
    {
        _canvas = UIFactory.CreateCanvas("MenuCanvas");
        var root = _canvas.transform;

        Color panelBg = new Color(0.05f, 0.07f, 0.12f, 0.94f);
        Color accent = new Color(0.98f, 0.75f, 0.10f);
        Color btnBlue = new Color(0.15f, 0.35f, 0.70f);
        Color btnGreen = new Color(0.15f, 0.60f, 0.30f);
        Color btnDark = new Color(0.18f, 0.20f, 0.26f);

        BuildMainMenu(root, accent, btnBlue, btnGreen, btnDark);
        BuildGaragePanel(root, panelBg, accent, btnBlue, btnGreen, btnDark);
        BuildShopPanel(root, panelBg, accent, btnBlue, btnDark);
        BuildSettingsPanel(root, panelBg, accent, btnBlue, btnDark);
        BuildNotEnoughPopup(root, accent);

        ShowMainMenu();
        updateTotalCoinsLabel();
    }

    // ───────────────────────── MAIN MENU ─────────────────────────

    void BuildMainMenu(Transform root, Color accent, Color btnBlue, Color btnGreen, Color btnDark)
    {
        _mainMenu = UIFactory.Panel(root, "MainMenu", new Color(0.03f, 0.05f, 0.10f, 0.90f));
        var m = _mainMenu.transform;

        UIFactory.Label(m, "PAK HIGHWAY\nRACER", 96f, accent,
            TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f),
            new Vector2(900f, 260f), bold: true);

        _menuCoinsLabel = UIFactory.Label(m, "", 40f, Color.white,
            TextAnchor.UpperCenter, new Vector2(0.5f, 0.5f), new Vector2(0f, 90f),
            new Vector2(700f, 60f), bold: true);
        _coinLabels.Add(_menuCoinsLabel);

        UIFactory.Button(m, "BtnPlay", "PLAY",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(460f, 100f),
            btnGreen, () => GameManager.Instance.StartRace(), 44f);
        UIFactory.Button(m, "BtnGarage", "GARAGE",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -150f), new Vector2(460f, 100f),
            btnBlue, ShowGarage, 40f);
        UIFactory.Button(m, "BtnShop", "COIN SHOP",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), new Vector2(460f, 100f),
            btnBlue, ShowShop, 40f);
        UIFactory.Button(m, "BtnSettings", "SETTINGS",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -410f), new Vector2(460f, 100f),
            btnDark, ShowSettings, 40f);

        UIFactory.Label(m, "Offline demo — no ads, no internet, no real money",
            24f, new Color(1f, 1f, 1f, 0.55f), TextAnchor.LowerCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -520f), new Vector2(900f, 40f));
    }

    // ───────────────────────── GARAGE ─────────────────────────

    void BuildGaragePanel(Transform root, Color panelBg, Color accent, Color btnBlue, Color btnGreen, Color btnDark)
    {
        _garage = UIFactory.Panel(root, "Garage", panelBg);
        var g = _garage.transform;

        UIFactory.Label(g, "GARAGE", 54f, accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 460f), new Vector2(600f, 70f), bold: true);

        _garageCoinsLabel = UIFactory.Label(g, "", 34f, Color.white, TextAnchor.UpperRight,
            new Vector2(0.5f, 0.5f), new Vector2(700f, 470f), new Vector2(400f, 50f), bold: true);
        _coinLabels.Add(_garageCoinsLabel);

        // Left column: one row per car (name/status + SELECT·BUY button).
        for (int i = 0; i < 5; i++)
        {
            float y = 330f - i * 130f;
            UIFactory.Rect(g, "CarRow" + i, new Vector2(0.5f, 0.5f),
                new Vector2(-520f, y), new Vector2(760f, 115f), new Color(1f, 1f, 1f, 0.06f));

            int idx = i;
            Component rowBtnText;
            Button rowBtn;
            UIFactory.ButtonWithLabel(g, "CarSelect" + i, "SELECT",
                new Vector2(0.5f, 0.5f), new Vector2(-270f, y), new Vector2(210f, 85f),
                btnDark, () => OnCarRowPressed(idx), 30f, out rowBtn, out rowBtnText);

            Component rowLabel = UIFactory.Label(g, "", 30f, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(-800f, y), new Vector2(460f, 100f));
            _carRowLabels.Add(rowLabel);
            _carRowButtons.Add(rowBtn);
            _carRowButtonTexts.Add(rowBtnText);
        }

        // Right column: details of the car being viewed.
        _garageNameLabel = UIFactory.Label(g, "", 44f, accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(430f, 330f), new Vector2(760f, 60f), bold: true);
        _garageStats = UIFactory.Label(g, "", 30f, Color.white, TextAnchor.UpperLeft,
            new Vector2(0.5f, 0.5f), new Vector2(80f, 270f), new Vector2(700f, 170f));

        // Upgrade buttons (Speed / Braking / Handling — 5 levels each).
        _upgradeSpeedBtn = UIFactory.Button(g, "UpSpeed", "SPEED",
            new Vector2(0.5f, 0.5f), new Vector2(330f, 90f), new Vector2(560f, 72f),
            btnBlue, () => UpgradePressed("speed"), 28f);
        _upgradeSpeedLabel = ChildLabel(_upgradeSpeedBtn);

        _upgradeBrakeBtn = UIFactory.Button(g, "UpBrake", "BRAKING",
            new Vector2(0.5f, 0.5f), new Vector2(330f, 0f), new Vector2(560f, 72f),
            btnBlue, () => UpgradePressed("braking"), 28f);
        _upgradeBrakeLabel = ChildLabel(_upgradeBrakeBtn);

        _upgradeHandleBtn = UIFactory.Button(g, "UpHandle", "HANDLING",
            new Vector2(0.5f, 0.5f), new Vector2(330f, -90f), new Vector2(560f, 72f),
            btnBlue, () => UpgradePressed("handling"), 28f);
        _upgradeHandleLabel = ChildLabel(_upgradeHandleBtn);

        // Colour swatches (5 colours from CarProperties.colorOptions).
        for (int i = 0; i < 5; i++)
        {
            int idx = i;
            var swatch = UIFactory.Rect(g, "Swatch" + i, new Vector2(0.5f, 0.5f),
                new Vector2(240f + i * 75f, -185f), new Vector2(62f, 62f), Color.white);
            swatch.raycastTarget = true;
            var swatchBtn = swatch.gameObject.AddComponent<Button>();
            swatchBtn.targetGraphic = swatch;
            swatchBtn.onClick.AddListener(() => { EngineSound.PlayClick(); ColorPressed(idx); });
            _colorSwatches.Add(swatch);
        }
        UIFactory.Label(g, "COLOUR:", 26f, new Color(1f, 1f, 1f, 0.8f), TextAnchor.MiddleLeft,
            new Vector2(0.5f, 0.5f), new Vector2(60f, -185f), new Vector2(170f, 50f));

        // Wheel style button.
        var wheelBtn = UIFactory.Button(g, "BtnWheel", "WHEELS",
            new Vector2(0.5f, 0.5f), new Vector2(430f, -280f), new Vector2(560f, 66f),
            btnDark, WheelPressed, 28f);
        _wheelLabel = ChildLabel(wheelBtn);

        // Big action button (SELECT / BUY).
        _garageActionButton = UIFactory.Button(g, "BtnAction", "SELECT",
            new Vector2(0.5f, 0.5f), new Vector2(430f, -390f), new Vector2(560f, 92f),
            btnGreen, GarageActionPressed, 36f);
        _garageActionLabel = ChildLabel(_garageActionButton);

        // Back.
        UIFactory.Button(g, "BtnBack", "< BACK",
            new Vector2(0.5f, 0.5f), new Vector2(-740f, -430f), new Vector2(240f, 80f),
            btnDark, ShowMainMenu, 32f);
    }

    static Component ChildLabel(Button btn)
    {
        var texts = btn.GetComponentsInChildren<Text>(true);
        if (texts.Length > 0) return texts[0];
        var tmps = btn.GetComponentsInChildren<TMPro.TMP_Text>(true);
        return tmps.Length > 0 ? tmps[0] : null;
    }

    // ───────────────────────── SHOP ─────────────────────────

    void BuildShopPanel(Transform root, Color panelBg, Color accent, Color btnBlue, Color btnDark)
    {
        _shopPanel = UIFactory.Panel(root, "Shop", panelBg);
        var s = _shopPanel.transform;

        UIFactory.Label(s, "COIN SHOP", 54f, accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 460f), new Vector2(700f, 70f), bold: true);
        UIFactory.Label(s, "Offline test packs — paid WITH coins, no real money ever.",
            28f, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 390f), new Vector2(1100f, 45f));

        var packs = MyShopManager.Instance.Packs;
        for (int i = 0; i < packs.Length; i++)
        {
            int idx = i;
            float y = 270f - i * 140f;
            UIFactory.Rect(s, "PackRow" + i, new Vector2(0.5f, 0.5f),
                new Vector2(0f, y), new Vector2(1000f, 120f), new Color(1f, 1f, 1f, 0.06f));

            UIFactory.Label(s, packs[i].displayName, 34f, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(-440f, y + 22f), new Vector2(520f, 50f), bold: true);
            UIFactory.Label(s, "+" + packs[i].grantCoins.ToString("N0") + " coins",
                26f, new Color(0.5f, 0.9f, 0.5f), TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(-440f, y - 28f), new Vector2(520f, 40f));

            UIFactory.Button(s, "PackBuy" + i, "PAY " + packs[i].costCoins.ToString("N0"),
                new Vector2(0.5f, 0.5f), new Vector2(330f, y), new Vector2(340f, 88f),
                new Color(0.15f, 0.55f, 0.30f), () => buyCash(idx), 32f);
        }

        UIFactory.Button(s, "BtnBack", "< BACK",
            new Vector2(0.5f, 0.5f), new Vector2(-740f, -430f), new Vector2(240f, 80f),
            btnDark, ShowMainMenu, 32f);
    }

    // ───────────────────────── SETTINGS ─────────────────────────

    void BuildSettingsPanel(Transform root, Color panelBg, Color accent, Color btnBlue, Color btnDark)
    {
        _settings = UIFactory.Panel(root, "Settings", panelBg);
        var s = _settings.transform;

        UIFactory.Label(s, "SETTINGS", 54f, accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 460f), new Vector2(700f, 70f), bold: true);

        _setSoundLabel = SettingRow(s, "Sound", 320f, btnDark, ToggleSound);
        _setVibLabel = SettingRow(s, "Vibration", 210f, btnDark, ToggleVibration);
        _setQualityLabel = SettingRow(s, "Quality", 100f, btnDark, CycleQuality);
        _setDayNightLabel = SettingRow(s, "Day / Night", -10f, btnDark, ToggleDayNight);
        _setEnvLabel = SettingRow(s, "Environment", -120f, btnDark, CycleEnvironment);

        UIFactory.Button(s, "BtnBack", "< BACK",
            new Vector2(0.5f, 0.5f), new Vector2(-740f, -430f), new Vector2(240f, 80f),
            btnDark, ShowMainMenu, 32f);
    }

    /// <summary>Creates "Title ......... [value]" row; returns the value label.</summary>
    Component SettingRow(Transform parent, string title, float y, Color btnBg, UnityEngine.Events.UnityAction onClick)
    {
        UIFactory.Label(parent, title, 34f, Color.white, TextAnchor.MiddleLeft,
            new Vector2(0.5f, 0.5f), new Vector2(-420f, y), new Vector2(400f, 55f), bold: true);
        Button btn = UIFactory.Button(parent, "Row" + title, "—",
            new Vector2(0.5f, 0.5f), new Vector2(260f, y), new Vector2(520f, 74f),
            btnBg, () => onClick(), 30f);
        return ChildLabel(btn);
    }

    // ───────────────────────── NOT ENOUGH COINS ─────────────────────────

    void BuildNotEnoughPopup(Transform root, Color accent)
    {
        _notEnoughPopup = UIFactory.Panel(root, "NotEnough", new Color(0f, 0f, 0f, 0.72f));
        var p = _notEnoughPopup.transform;

        UIFactory.Rect(p, "Box", new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(760f, 340f), new Color(0.10f, 0.12f, 0.18f, 1f));
        UIFactory.Label(p, "NOT ENOUGH COINS!", 46f, accent, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 70f), new Vector2(700f, 70f), bold: true);
        UIFactory.Label(p, "Race more or buy a coin pack in the shop.", 28f,
            new Color(1f, 1f, 1f, 0.85f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(700f, 50f));
        UIFactory.Button(p, "BtnOk", "OK",
            new Vector2(0.5f, 0.5f), new Vector2(0f, -105f), new Vector2(260f, 84f),
            new Color(0.15f, 0.35f, 0.70f), HideNotEnough, 34f);

        _notEnoughPopup.SetActive(false);
    }

    // ───────────────────────── Navigation ─────────────────────────

    public void HideAllPanels()
    {
        _mainMenu.SetActive(false);
        _garage.SetActive(false);
        _shopPanel.SetActive(false);
        _settings.SetActive(false);
        _notEnoughPopup.SetActive(false);
    }

    public void ShowMainMenu()
    {
        HideAllPanels();
        _mainMenu.SetActive(true);
        updateTotalCoinsLabel();
    }

    void ShowGarage()
    {
        HideAllPanels();
        _garage.SetActive(true);
        _viewCarID = SaveGameManager.Instance.Data.selectedCarID;
        RefreshGarage();
    }

    void ShowShop()
    {
        HideAllPanels();
        _shopPanel.SetActive(true);
        updateTotalCoinsLabel();
    }

    void ShowSettings()
    {
        HideAllPanels();
        _settings.SetActive(true);
        RefreshSettings();
    }

    // ───────────────────────── Garage logic ─────────────────────────

    void OnCarRowPressed(int index)
    {
        var cars = CarDatabase.All;
        if (index < 0 || index >= cars.Count) return;
        _viewCarID = cars[index].carID;
        RefreshGarage();
    }

    void GarageActionPressed()
    {
        CarProperties car = CarDatabase.Get(_viewCarID);
        SaveGameManager save = SaveGameManager.Instance;
        CarSaveData cs = save.GetOrCreateCar(car.carID);

        if (cs.unlocked)
        {
            save.Data.selectedCarID = car.carID;
            save.Save();
            GameManager.Instance.Player.ApplyFromSave();
            RefreshGarage();
        }
        else
        {
            buyCarPressed(car.carID);
        }
    }

    /// <summary>SPEC: buy a car with coins.</summary>
    public void buyCarPressed(int carID)
    {
        CarProperties car = CarDatabase.Get(carID);
        SaveGameManager save = SaveGameManager.Instance;

        if (SecureSaveGameManager.IsUnlocked(carID))
        {
            save.Data.selectedCarID = carID;
            save.Save();
            GameManager.Instance.Player.ApplyFromSave();
            RefreshGarage();
            return;
        }

        if (!SecureSaveGameManager.TrySpendCoins(car.price))
        {
            notEnoughCoins();
            return;
        }

        SecureSaveGameManager.SetUnlocked(carID, true);
        save.Data.selectedCarID = carID;
        save.Save();
        GameManager.Instance.Player.ApplyFromSave();
        HUDManager.Instance.ShowReward("BOUGHT " + car.carName.ToUpper() + "!");
        RefreshGarage();
    }

    void UpgradePressed(string stat)
    {
        CarProperties car = CarDatabase.Get(_viewCarID);
        SaveGameManager save = SaveGameManager.Instance;
        CarSaveData cs = save.GetOrCreateCar(car.carID);

        if (!cs.unlocked)
        {
            notEnoughCoins();
            return;
        }

        int level, baseCost;
        switch (stat)
        {
            case "speed": level = cs.speedLevel; baseCost = GameConstants.SpeedUpgradeBaseCost; break;
            case "braking": level = cs.brakingLevel; baseCost = GameConstants.BrakeUpgradeBaseCost; break;
            default: level = cs.handlingLevel; baseCost = GameConstants.HandlingUpgradeBaseCost; break;
        }
        if (level >= GameConstants.MaxUpgradeLevel) return;

        int cost = UpgradeCost(baseCost, level);
        if (!SecureSaveGameManager.TrySpendCoins(cost))
        {
            notEnoughCoins();
            return;
        }

        switch (stat)
        {
            case "speed": cs.speedLevel++; break;
            case "braking": cs.brakingLevel++; break;
            default: cs.handlingLevel++; break;
        }
        save.Save();
        GameManager.Instance.Player.ApplyFromSave();
        RefreshGarage();
    }

    /// <summary>Cost of buying level (level+1): base × (level + 1).</summary>
    public static int UpgradeCost(int baseCost, int level) => baseCost * (level + 1);

    void ColorPressed(int colorIndex)
    {
        CarProperties car = CarDatabase.Get(_viewCarID);
        SaveGameManager save = SaveGameManager.Instance;
        CarSaveData cs = save.GetOrCreateCar(car.carID);
        if (!cs.unlocked) return;

        cs.colorIndex = Mathf.Clamp(colorIndex, 0, 4);
        save.Save();
        GameManager.Instance.Player.ApplyFromSave();
        RefreshGarage();
    }

    void WheelPressed()
    {
        CarProperties car = CarDatabase.Get(_viewCarID);
        SaveGameManager save = SaveGameManager.Instance;
        CarSaveData cs = save.GetOrCreateCar(car.carID);
        if (!cs.unlocked) return;

        cs.wheelIndex = (cs.wheelIndex + 1) % 3;
        save.Save();
        GameManager.Instance.Player.ApplyFromSave();
        RefreshGarage();
    }

    void RefreshGarage()
    {
        var cars = CarDatabase.All;
        SaveGameManager save = SaveGameManager.Instance;

        for (int i = 0; i < _carRowLabels.Count; i++)
        {
            if (i >= cars.Count) continue;
            CarProperties car = cars[i];
            CarSaveData cs = save.GetOrCreateCar(car.carID);
            bool owned = cs.unlocked;
            bool selected = save.Data.selectedCarID == car.carID;

            string price = car.price <= 0 ? "FREE" : car.price.ToString("N0") + " coins";
            string status = owned ? (selected ? "SELECTED" : "OWNED") : price;
            UIFactory.SetText(_carRowLabels[i], car.carName + "\n<size=24><color=#AAAAAA>" + status + "</color></size>");

            string btnText = selected ? "CURRENT" : (owned ? "SELECT" : "BUY");
            UIFactory.SetText(_carRowButtonTexts[i], btnText);
            _carRowButtons[i].interactable = !selected;
        }

        CarProperties viewed = CarDatabase.Get(_viewCarID);
        CarSaveData vcs = save.GetOrCreateCar(viewed.carID);
        UIFactory.SetText(_garageNameLabel, viewed.carName.ToUpper());

        float topSpeed = viewed.topSpeed + vcs.speedLevel * GameConstants.TopSpeedPerLevel;
        UIFactory.SetText(_garageStats,
            "Top speed:  " + Mathf.RoundToInt(topSpeed) + " km/h\n" +
            "Acceleration:  " + viewed.acceleration.ToString("F0") + "\n" +
            "Price:  " + (viewed.price <= 0 ? "FREE" : viewed.price.ToString("N0")) + "\n" +
            (vcs.unlocked ? "Owned ✓" : "<color=#FF8888>Not owned yet</color>"));

        SetupUpgradeLabel(_upgradeSpeedBtn, _upgradeSpeedLabel, "SPEED",
            GameConstants.SpeedUpgradeBaseCost, vcs.speedLevel);
        SetupUpgradeLabel(_upgradeBrakeBtn, _upgradeBrakeLabel, "BRAKING",
            GameConstants.BrakeUpgradeBaseCost, vcs.brakingLevel);
        SetupUpgradeLabel(_upgradeHandleBtn, _upgradeHandleLabel, "HANDLING",
            GameConstants.HandlingUpgradeBaseCost, vcs.handlingLevel);

        for (int i = 0; i < _colorSwatches.Count; i++)
        {
            _colorSwatches[i].color = viewed.GetColor(i);
            var outline = _colorSwatches[i].GetComponent<Outline>();
            if (vcs.colorIndex == i && outline == null)
            {
                outline = _colorSwatches[i].gameObject.AddComponent<Outline>();
                outline.effectColor = Color.white;
                outline.effectDistance = new Vector2(4f, -4f);
            }
            else if (vcs.colorIndex != i && outline != null)
            {
                Destroy(outline);
            }
        }

        string[] wheelNames = { "STANDARD", "SPORT", "OFF-ROAD" };
        UIFactory.SetText(_wheelLabel, "WHEELS: " + wheelNames[vcs.wheelIndex % 3]);

        bool ownedNow = vcs.unlocked;
        bool isSelected = save.Data.selectedCarID == viewed.carID;
        string action = isSelected ? "CURRENT CAR" : (ownedNow ? "SELECT" :
            (viewed.price <= 0 ? "SELECT" : "BUY — " + viewed.price.ToString("N0")));
        UIFactory.SetText(_garageActionLabel, action);
        _garageActionButton.interactable = !isSelected;

        updateTotalCoinsLabel();
    }

    static void SetupUpgradeLabel(Button btn, Component label, string statName, int baseCost, int level)
    {
        if (level >= GameConstants.MaxUpgradeLevel)
        {
            UIFactory.SetText(label, statName + "  —  MAX");
            btn.interactable = false;
        }
        else
        {
            int cost = UpgradeCost(baseCost, level);
            UIFactory.SetText(label, statName + "  Lv." + level + "/" + GameConstants.MaxUpgradeLevel +
                              "   (" + cost.ToString("N0") + ")");
            btn.interactable = true;
        }
    }

    // ───────────────────────── Settings logic ─────────────────────────

    void RefreshSettings()
    {
        SaveData d = SaveGameManager.Instance.Data;
        UIFactory.SetText(_setSoundLabel, d.soundOn ? "ON" : "OFF");
        UIFactory.SetText(_setVibLabel, d.vibrationOn ? "ON" : "OFF");
        string[] q = { "LOW", "MEDIUM", "HIGH" };
        UIFactory.SetText(_setQualityLabel, q[Mathf.Clamp(d.qualityLevel, 0, 2)]);
        UIFactory.SetText(_setDayNightLabel, d.nightMode ? "NIGHT" : "DAY");
        string[] envs = { "CITY", "DESERT", "NIGHT CITY" };
        UIFactory.SetText(_setEnvLabel, envs[Mathf.Clamp(d.environmentIndex, 0, 2)]);
    }

    void ToggleSound()
    {
        var d = SaveGameManager.Instance.Data;
        d.soundOn = !d.soundOn;
        SaveGameManager.Instance.Save();
        GameSettings.SetSound(d.soundOn);
        RefreshSettings();
    }

    void ToggleVibration()
    {
        var d = SaveGameManager.Instance.Data;
        d.vibrationOn = !d.vibrationOn;
        SaveGameManager.Instance.Save();
        RefreshSettings();
    }

    void CycleQuality()
    {
        var d = SaveGameManager.Instance.Data;
        d.qualityLevel = (d.qualityLevel + 1) % 3;
        SaveGameManager.Instance.Save();
        GameSettings.ApplyQuality(d.qualityLevel);
        RefreshSettings();
    }

    void ToggleDayNight()
    {
        var d = SaveGameManager.Instance.Data;
        d.nightMode = !d.nightMode;
        SaveGameManager.Instance.Save();
        EnvironmentManager.Instance.ApplyCurrent();
        RefreshSettings();
    }

    void CycleEnvironment()
    {
        var d = SaveGameManager.Instance.Data;
        d.environmentIndex = (d.environmentIndex + 1) % 3;
        SaveGameManager.Instance.Save();
        EnvironmentManager.Instance.ApplyCurrent();
        RefreshSettings();
    }

    // ───────────────────────── Spec API ─────────────────────────

    /// <summary>SPEC: buy a coin pack with coins (fake shop, no real money).</summary>
    public void buyCash(int packIndex)
    {
        if (MyShopManager.Instance.TryBuyPack(packIndex))
        {
            updateTotalCoinsLabel();
            HUDManager.Instance.ShowReward("+" + MyShopManager.Instance.Packs[packIndex].grantCoins.ToString("N0") + " COINS!");
        }
        else
        {
            notEnoughCoins();
        }
    }

    /// <summary>SPEC: refresh every coin label on screen.</summary>
    public void updateTotalCoinsLabel()
    {
        string text = "COINS: " + SecureSaveGameManager.Coins.ToString("N0");
        for (int i = 0; i < _coinLabels.Count; i++)
            if (_coinLabels[i] != null)
                UIFactory.SetText(_coinLabels[i], text);
    }

    /// <summary>SPEC: the "not enough coins" popup.</summary>
    public void notEnoughCoins()
    {
        _notEnoughPopup.SetActive(true);
    }

    void HideNotEnough()
    {
        _notEnoughPopup.SetActive(false);
    }
}
