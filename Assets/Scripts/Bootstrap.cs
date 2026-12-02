using UnityEngine;

/// <summary>
/// Bootstrap.cs — builds the entire game at runtime from an empty scene.
/// No prefabs, no scene wiring: every system, the camera, the sun, the UI
/// and the player car are created here in a deterministic order. This is
/// what makes the project "open and press Play" ready.
/// </summary>
public static class Bootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeOnLoadType.AfterSceneLoad)]
    static void Init()
    {
        // Idempotent: never double-build.
        if (GameObject.Find("[GameRoot]") != null) return;

        var root = new GameObject("[GameRoot]");

        // ── 1. Data layer ────────────────────────────────────────
        CarDatabase.Load();
        SaveGameManager.CreateAndLoad();
        SecureSaveGameManager.Initialize();

        SaveData save = SaveGameManager.Instance.Data;
        GameSettings.ApplyQuality(save.qualityLevel);
        GameSettings.SetSound(save.soundOn);
        Application.targetFrameRate = GameConstants.TargetFrameRate;

        // ── 2. Camera + audio + engine sound ─────────────────────
        var camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        var cam = camGO.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.45f, 0.68f, 0.92f);
        camGO.AddComponent<AudioListener>();

        var soundGO = new GameObject("EngineSound");
        soundGO.transform.SetParent(root.transform);
        soundGO.AddComponent<AudioSource>();
        soundGO.AddComponent<EngineSound>();

        // ── 3. Player car (road needs it as its follow target) ───
        var playerGO = new GameObject("Player");
        playerGO.transform.SetParent(root.transform);
        var car = playerGO.AddComponent<CarController>();
        car.ApplyFromSave();

        // ── 4. World ─────────────────────────────────────────────
        var roadGO = new GameObject("Road");
        roadGO.transform.SetParent(root.transform);
        var road = roadGO.AddComponent<RoadManager>();
        road.Build(playerGO.transform); // built exactly once, with the player bound

        var envGO = new GameObject("Environment");
        envGO.transform.SetParent(root.transform);
        var env = envGO.AddComponent<EnvironmentManager>();
        env.Initialize(road, cam); // lights, fog, sky, roadside props

        camGO.AddComponent<CameraFollow>().Target = playerGO.transform;

        // ── 5. Traffic ───────────────────────────────────────────
        var trafficGO = new GameObject("Traffic");
        trafficGO.transform.SetParent(root.transform);
        trafficGO.AddComponent<TrafficManager>();

        // ── 6. Game + UI managers ────────────────────────────────
        var gm = root.AddComponent<GameManager>();
        gm.Player = car;

        var uiGO = new GameObject("Managers");
        uiGO.transform.SetParent(root.transform);
        var mManager = uiGO.AddComponent<MManager>();
        uiGO.AddComponent<MyShopManager>();
        var hud = uiGO.AddComponent<HUDManager>();

        mManager.BuildUI(); // creates the shared canvas first
        hud.BuildUI();      // reuses it so HUD draws above panels

        // ── 7. Ready: enter menu state ───────────────────────────
        GameManager.Instance.ReturnToMenu();
        hud.countDailyCash();
    }
}
