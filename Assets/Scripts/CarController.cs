using UnityEngine;

/// <summary>
/// CarController.cs — the player's car.
/// • 3 lanes: swipe, tilt or arrow keys to change lane
/// • Hold ACCEL / BRAKE buttons (or W/S, Up/Down) to control speed
/// • Speed target grows over time ("Speed increases over time" per spec)
/// • Collision checks are done manually against TrafficManager (no physics
///   engine needed — simple and deterministic for an arcade racer).
/// </summary>
public class CarController : MonoBehaviour
{
    public float SpeedKmh { get; private set; }
    public float DistanceTravelled => transform.position.z; // races start at z = 0
    public CarProperties CurrentCar { get; private set; }

    int _lane = 1;                       // 0 = left, 1 = centre, 2 = right
    float _targetLaneX;
    float _raceTime;

    // Button state (UI HoldButtons) and keyboard state are combined each frame.
    bool _brakeBtn, _accelBtn;
    bool BrakeHeld => _brakeBtn || Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S);
    bool AccelHeld => _accelBtn || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);

    // Swipe / tilt state.
    Vector2 _swipeStart;
    bool _swiping;
    float _tiltCooldown;

    CarVisual _visual;

    void Awake()
    {
        _targetLaneX = 0f;
    }

    /// <summary>(Re)build the visual from the selected car + customisation in the save.</summary>
    public void ApplyFromSave()
    {
        SaveGameManager save = SaveGameManager.Instance;
        CurrentCar = CarDatabase.Get(save.Data.selectedCarID);
        CarSaveData cs = save.GetOrCreateCar(CurrentCar.carID);

        if (_visual != null) Destroy(_visual.gameObject);
        GameObject go = ProceduralCarBuilder.Build(CurrentCar, cs.colorIndex, cs.wheelIndex);
        go.transform.SetParent(transform, false);
        _visual = go.GetComponent<CarVisual>();
    }

    public void ResetForRace()
    {
        transform.position = new Vector3(0f, 0f, 0f);
        _lane = 1;
        _targetLaneX = 0f;
        SpeedKmh = GameConstants.BaseSpeedKmh;
        _raceTime = 0f;
        _brakeBtn = _accelBtn = false;
        transform.rotation = Quaternion.identity;
    }

    // Called by HUD HoldButtons.
    public void SetBrakeHeld(bool held) { _brakeBtn = held; }
    public void SetAccelHeld(bool held) { _accelBtn = held; }

    public float TopSpeedWithUpgrades()
    {
        CarSaveData cs = SaveGameManager.Instance.GetOrCreateCar(CurrentCar.carID);
        return CurrentCar.topSpeed + cs.speedLevel * GameConstants.TopSpeedPerLevel;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || CurrentCar == null) return;

        if (gm.State == GameState.Racing)
        {
            _raceTime += Time.deltaTime;
            HandleLaneInput();
            UpdateSpeed();
            MoveForward();
        }

        if (_visual != null)
            _visual.SpinWheels(SpeedKmh * Time.deltaTime * 2.2f);

        EngineSound.Instance.UpdateEngine(SpeedKmh, TopSpeedWithUpgrades());
    }

    // ───────────────────────── Speed ─────────────────────────

    void UpdateSpeed()
    {
        CarSaveData cs = SaveGameManager.Instance.GetOrCreateCar(CurrentCar.carID);

        // Target speed ramps up over time, capped by the car's (upgraded) top speed.
        float top = CurrentCar.topSpeed + cs.speedLevel * GameConstants.TopSpeedPerLevel;
        float target = Mathf.Min(top,
            GameConstants.BaseSpeedKmh + _raceTime * GameConstants.SpeedRampPerSecond);

        float accelRate = CurrentCar.acceleration;
        float brakeRate = CurrentCar.braking * (1f + cs.brakingLevel * GameConstants.BrakePerLevel);

        if (BrakeHeld)
            SpeedKmh -= brakeRate * Time.deltaTime;
        else if (AccelHeld)
            SpeedKmh += accelRate * Time.deltaTime;
        else
            SpeedKmh += accelRate * 0.35f * Time.deltaTime; // gentle auto-accelerate

        SpeedKmh = Mathf.Clamp(SpeedKmh, GameConstants.MinimumSpeedKmh,
            Mathf.Max(GameConstants.MinimumSpeedKmh, target));
    }

    void MoveForward()
    {
        CarSaveData cs = SaveGameManager.Instance.GetOrCreateCar(CurrentCar.carID);

        Vector3 p = transform.position;
        p.z += SpeedKmh / 3.6f * Time.deltaTime;

        // Lane change speed = car handling + handling upgrades.
        float steerSpeed = 6f + CurrentCar.handling *
                           (1f + cs.handlingLevel * GameConstants.HandlingPerLevel);
        p.x = Mathf.MoveTowards(p.x, _targetLaneX, steerSpeed * Time.deltaTime);
        transform.position = p;

        // Small visual lean toward the target lane.
        float lean = Mathf.Clamp((p.x - _targetLaneX) * -5f, -8f, 8f);
        transform.rotation = Quaternion.Euler(0f, 0f, lean);
    }

    // ───────────────────────── Lane input ─────────────────────────

    void HandleLaneInput()
    {
        // Keyboard (desktop / editor).
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) ChangeLane(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) ChangeLane(1);

        // Touch swipe.
        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began)
            {
                _swipeStart = t.position;
                _swiping = true;
            }
            else if (t.phase == TouchPhase.Ended && _swiping)
            {
                _swiping = false;
                Vector2 delta = t.position - _swipeStart;
                if (Mathf.Abs(delta.x) > 60f && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    ChangeLane(delta.x > 0f ? 1 : -1);
            }
        }
        // Mouse swipe (editor testing).
        else if (Input.GetMouseButtonDown(0))
        {
            _swipeStart = Input.mousePosition;
            _swiping = true;
        }
        else if (Input.GetMouseButtonUp(0) && _swiping)
        {
            _swiping = false;
            Vector2 delta = (Vector2)Input.mousePosition - _swipeStart;
            if (Mathf.Abs(delta.x) > 60f && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                ChangeLane(delta.x > 0f ? 1 : -1);
        }

        // Tilt steering (device accelerometer), with a small cooldown.
        _tiltCooldown -= Time.deltaTime;
        float tilt = Input.acceleration.x;
        if (_tiltCooldown <= 0f && Mathf.Abs(tilt) > 0.25f)
        {
            ChangeLane(tilt > 0f ? 1 : -1);
            _tiltCooldown = 0.6f;
        }
    }

    void ChangeLane(int direction)
    {
        int newLane = Mathf.Clamp(_lane + direction, 0, GameConstants.LaneCount - 1);
        if (newLane == _lane) return;
        _lane = newLane;
        _targetLaneX = (_lane - 1) * GameConstants.LaneWidth;
    }
}
