using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// TrafficManager.cs — spawns pooled traffic cars ahead of the player with
/// different speeds and colours, ticks them, detects overtakes / near-misses,
/// detects crashes, and recycles cars that fall behind (or pull too far ahead).
/// Never spawns a car into an occupied spot, so a free lane always exists.
/// </summary>
public class TrafficManager : MonoBehaviour
{
    public static TrafficManager Instance { get; private set; }

    const int PoolSize = 16;
    const float CrashLengthHalf = 3.4f;   // |dz| below this while laterally overlapping = crash
    const float CrashWidthHalf = 1.8f;    // |dx| below this = overlapping
    const float NearMissLateral = 2.6f;   // pass closer than this = near miss (not clean overtake)

    readonly List<TrafficCar> _pool = new List<TrafficCar>();
    float _spawnTimer;

    static readonly int[] LaneIndex = { -1, 0, 1 };

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            GameObject go = ProceduralCarBuilder.BuildTraffic();
            go.SetActive(false);
            _pool.Add(go.AddComponent<TrafficCar>());
        }
    }

    public void Clear()
    {
        for (int i = 0; i < _pool.Count; i++)
            if (_pool[i].Active) _pool[i].Deactivate();
        _spawnTimer = 1.2f;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Racing || gm.Player == null) return;

        float dt = Time.deltaTime;
        Vector3 playerPos = gm.Player.transform.position;

        // ── Tick + checks ────────────────────────────────────────
        for (int i = 0; i < _pool.Count; i++)
        {
            TrafficCar car = _pool[i];
            if (!car.Active) continue;

            car.Tick(dt);
            Vector3 cp = car.transform.position;
            float dz = cp.z - playerPos.z;
            float dx = cp.x - playerPos.x;

            // Track closest lateral approach while the cars are near each other.
            if (Mathf.Abs(dz) < 12f) car.ObserveLateral(playerPos.x);

            // Player fully passed this car → award overtake / near-miss once.
            if (!car.Passed && dz < -CrashLengthHalf)
            {
                car.Passed = true;
                gm.OnCarPassed(car.MinLateral < NearMissLateral);
            }

            // Overlap check → crash.
            if (Mathf.Abs(dz) < CrashLengthHalf && Mathf.Abs(dx) < CrashWidthHalf)
                gm.OnCrash();

            // Recycle.
            if (cp.z < playerPos.z - GameConstants.TrafficDespawnBehind || cp.z > playerPos.z + 420f)
                car.Deactivate();
        }

        // ── Spawning ─────────────────────────────────────────────
        _spawnTimer -= dt;
        if (_spawnTimer <= 0f)
        {
            SpawnOne(playerPos);
            _spawnTimer = Random.Range(0.7f, 1.5f);
        }
    }

    void SpawnOne(Vector3 playerPos)
    {
        // Grab a free pool object.
        TrafficCar car = null;
        for (int i = 0; i < _pool.Count; i++)
        {
            if (!_pool[i].Active) { car = _pool[i]; break; }
        }
        if (car == null) return;

        float spawnZ = playerPos.z + GameConstants.TrafficSpawnAhead + Random.Range(-20f, 40f);

        // Choose a lane that is NOT occupied near the spawn point.
        var freeLanes = new List<int>(3);
        for (int i = 0; i < LaneIndex.Length; i++)
        {
            float laneX = LaneIndex[i] * GameConstants.LaneWidth;
            bool occupied = false;
            for (int j = 0; j < _pool.Count; j++)
            {
                if (!_pool[j].Active) continue;
                Vector3 p = _pool[j].transform.position;
                if (Mathf.Abs(p.z - spawnZ) < 24f && Mathf.Abs(p.x - laneX) < 0.6f)
                {
                    occupied = true;
                    break;
                }
            }
            if (!occupied) freeLanes.Add(LaneIndex[i]);
        }
        if (freeLanes.Count == 0) return; // all lanes busy here → skip this tick

        int lane = freeLanes[Random.Range(0, freeLanes.Count)];
        float speed = Random.Range(GameConstants.TrafficMinKmh, GameConstants.TrafficMaxKmh);
        car.Activate(speed, new Vector3(lane * GameConstants.LaneWidth, 0f, spawnZ));
    }
}
