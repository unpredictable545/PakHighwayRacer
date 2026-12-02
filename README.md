# Pak Highway Racer

An original, **offline** endless highway racing game for Android — built with
**Unity 2022 LTS + URP + C# + IL2CPP**. Every asset (cars, road, buildings,
UI, sound) is **generated procedurally in code**. No downloaded art, no ads,
no Firebase, no servers, no real-money IAP.

| | |
|---|---|
| **Game name** | Pak Highway Racer |
| **Package** | `com.myname.pakhighwayracer` |
| **Engine** | Unity 2022.3 LTS, URP, C#, IL2CPP |
| **Target** | Android 7.0+ (tested target: Android 10+), landscape, offline |

---

## 1. Open the project

1. Install **Unity 2022.3 LTS** via Unity Hub with modules:
   - **Android Build Support** (includes SDK + NDK + OpenJDK)
2. Unity Hub → **Add** → select this `PakHighwayRacer` folder → open.
3. Wait for the first import (package resolution + script compile).
4. Press **Play** — the game boots straight into the main menu.
   *The scene is empty on purpose: `Assets/Scripts/Bootstrap.cs` builds the
   whole game at runtime (no prefabs to break).*

> **TextMeshPro (optional):** the UI auto-detects TMP. If you want it,
> menu **Window → TextMeshPro → Import TMP Essentials** once; otherwise the
> game falls back to built-in UI text automatically.

## 2. Build the APK

Menu bar → **Pak Highway Racer → Build APK**

This applies all required player settings automatically:

- package id `com.myname.pakhighwayracer`
- **IL2CPP** + **ARM64**
- minSdk 24 (runs on Android 10+), landscape, version 1.0 (code 1)

and produces:

```
Builds/PakHighwayRacer.apk
```

Copy the APK to an Android phone (USB, cloud, whatever) and install —
it runs fully offline. First Android IL2CPP build takes a few minutes.

Menu **Pak Highway Racer → Apply Player Settings Only** applies the settings
without building (useful before tweaking Player Settings by hand).

## 3. Controls

| Action | Touch | Keyboard (editor) |
|---|---|---|
| Change lane | Swipe left/right **or tilt** | ← → / A D |
| Accelerate | Hold **GAS** (bottom right) | Hold ↑ / W |
| Brake | Hold **BRAKE** (bottom left) | Hold ↓ / S |
| Pause | **II** (top centre) | — |

**Scoring:** near-miss **+50**, overtake **+20**, distance bonus **+100 every
500 m**, daily cash **+500** once per day. Speed ramps up over time;
a collision ends the run.

---

## 4. How to customise (the three you asked for)

### 💰 Change coins

All economy numbers live in **`Assets/Scripts/GameConstants.cs`**:

```csharp
public const int StartingCoins = 5000;        // first-launch pouch
public const int NearMissReward = 50;
public const int OvertakeReward = 20;
public const int DistanceBonusCoins = 100;    // every 500 m
public const int DailyCashReward = 500;
public const int SpeedUpgradeBaseCost = 500;  // upgrade prices:
public const int BrakeUpgradeBaseCost = 400;  // cost = base × (level + 1)
public const int HandlingUpgradeBaseCost = 400;
```

Coin **packs** in the shop are in `Assets/Scripts/MyShopManager.cs`:

```csharp
new CoinPack("Pocket Pack", 100, 1000),   // (costCoins, grantCoins)
```

### 🚗 Add a new car

1. In Unity: **Assets → Create → Pak Highway Racer → Car**
2. In the Inspector fill in:

   | Field | Meaning |
   |---|---|
   | `carID` | unique number (next free: `5`) |
   | `carName` | e.g. `Sindh Racer` |
   | `bodyShape` | Sedan / Sport / SUV / Coupe / Hyper (5 shapes) |
   | `topSpeed`, `acceleration`, `braking`, `handling` | performance |
   | `price` | coins (0 = free starter) |
   | `colorOptions` | the 5 selectable colours |
   | `defaultColorIndex` | 0–4 |

3. Save the asset anywhere under **`Assets/Resources/Cars/`** — the garage
   picks it up automatically (no code changes).
4. *Without assets:* the five default cars are also defined in code in
   `Assets/Scripts/CarDatabase.cs` → `DefaultCars()`; add an entry there if
   you prefer pure-code editing.

### 🎨 Change colours

- **Per car:** select its `CarProperties` asset → `colorOptions` (exactly
  5 colours) and `defaultColorIndex`.
- **All cars' palette defaults:** `CarDatabase.DefaultPalette()`.
- **Body shape proportions** (lengths, cabin, spoiler): `ProceduralCarBuilder.cs`.

### Other knobs

| What | Where |
|---|---|
| Traffic spawn speed/gap | `GameConstants.TrafficMinKmh/MaxKmh`, `TrafficManager` |
| Road width / lanes | `GameConstants.LaneWidth`, `RoadManager.RoadWidth` |
| Environments + day/night colours | `EnvironmentManager.cs` |
| Engine sound pitch/volume | `EngineSound.cs` |
| Quality tiers (Low/Med/High) | `GameSettings.cs` |
| Daily reward | `HUDManager.countDailyCash()` |

---

## 5. Project layout

```
PakHighwayRacer/
├── Packages/manifest.json          URP + TMP + modules (no ads/IAP/Firebase)
├── ProjectSettings/ProjectVersion.txt
├── Assets/
│   ├── Editor/AndroidBuilder.cs    ← Build APK menu
│   └── Scripts/
│       ├── Bootstrap.cs            runtime scene builder (entry point)
│       ├── GameConstants.cs        all economy/gameplay tunables
│       ├── SaveGameManager.cs      PlayerPrefs + JSON save (spec)
│       ├── SecureSaveGameManager.cs XOR+Base64 wrapper for coins/cars (spec)
│       ├── MManager.cs             menu/garage/shop UI (spec)
│       ├── HUDManager.cs           race HUD, pause, game over, daily cash (spec)
│       ├── MyShopManager.cs        fake coin-pack shop, no real money (spec)
│       ├── CarProperties.cs        ScriptableObject per car (spec)
│       ├── CarDatabase.cs          loads cars + 5 defaults
│       ├── CarController.cs        lanes, swipe/tilt, accel/brake
│       ├── ProceduralCarBuilder.cs 5 body shapes from primitives
│       ├── CarVisual.cs            wheel spin + paint
│       ├── TrafficManager.cs       spawn/recycle, near-miss & crash checks
│       ├── TrafficCar.cs
│       ├── RoadManager.cs          endless 3-lane road segments
│       ├── EnvironmentManager.cs   City / Desert / Night City + props
│       ├── GameManager.cs          state machine + scoring
│       ├── CameraFollow.cs
│       ├── EngineSound.cs          oscillator engine hum (no audio files)
│       ├── GameSettings.cs         quality + sound toggles
│       ├── MaterialLib.cs          cached URP Lit materials
│       ├── UIFactory.cs            code-built UI (TMP with fallback)
│       └── HoldButton.cs           press-and-hold buttons
└── README.md
```

## 6. Design notes

- **Everything is original:** car names (Lahore Falcon, Ravi Storm, GT Desert
  King, Chenab Phantom, Indus Hyper), geometry, code, colours, UI.
- **No external assets:** cars are scaled cubes + cylinder wheels; roadside
  props are boxes/cones/cylinders; the cone mesh is generated in code;
  UI is rectangles + text; sound is a `OnAudioFilterRead` oscillator.
- **Save security** (`SecureSaveGameManager`) is intentionally simple
  XOR + Base64 obfuscation — fine for an offline demo, *not* real crypto.
- **The shop is fake:** packs cost coins and grant coins so the purchase
  flow can be tested; no billing SDK is included.

## 7. Troubleshooting

| Symptom | Fix |
|---|---|
| Scripts don't compile | Make sure it's **2022.3 LTS**; Window → General → Console shows the error |
| "Android module missing" | Unity Hub → Add Modules → **Android Build Support** |
| Black screen in Game view | Press Play again; check Console for errors and open an issue with them |
| No sound | Settings → Sound = ON; check device volume/mute switch |
| Text looks plain | Import TMP Essentials (see §1) — optional |
