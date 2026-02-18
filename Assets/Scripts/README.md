# Top-Down Traffic Driving Game
### Unity 2D — Zero Assets, 100% Procedural C#

---

## Quick Start (5 Steps)

1. **Create a new Unity 2D project** (Unity 2021.3 LTS or newer recommended)
2. **Copy all `.cs` files** into `Assets/Scripts/`
3. **Open the SampleScene** (or create a new empty 2D scene)
4. **Delete the default Main Camera** if you want — Bootstrap will create one if missing, *or* leave it; Bootstrap will configure it
5. **Create one empty GameObject** → name it `Bootstrap` → **Add Component → Bootstrap** → **Press Play**

That's it. Everything else is generated at runtime.

---

## Project Folder Structure

```
YourUnityProject/
└── Assets/
    └── Scripts/
        ├── Bootstrap.cs          ← ATTACH THIS ONE to the empty GameObject
        ├── GameManager.cs        ← Singleton; owns all subsystems
        ├── PlayerController.cs   ← Input, physics, collision
        ├── TrafficCar.cs         ← AI car behaviour + pool integration
        ├── TrafficSpawner.cs     ← Object pool + spawn scheduling
        ├── RoadScroller.cs       ← Infinite scrolling road tiles
        ├── UIManager.cs          ← Canvas, HUD, game-over overlay
        ├── LaneSystem.cs         ← Pure data: lane positions & bounds
        └── TextureFactory.cs     ← Procedural Texture2D / Sprite generation
```

No other files, prefabs, materials, or packages are needed.

---

## Unity Project Settings

| Setting | Value |
|---|---|
| **Template** | 2D (Core) |
| **Color Space** | Linear (Edit → Project Settings → Player) |
| **Physics 2D → Default Contact Offset** | 0.01 |
| **Scripting Backend** | Mono (IL2CPP also works) |
| **API Compatibility** | .NET Standard 2.1 |

> ⚠️ **Built-in Font name:** UIManager resolves the built-in font automatically.
> If text doesn't appear, check the Console for font-loading errors and change
> `LegacyRuntime.ttf` → `Arial.ttf` in `UIManager.GetFont()`.

---

## Controls

| Key | Action |
|---|---|
| **← / A** | Steer left |
| **→ / D** | Steer right |
| **↑ / W** | Move up (slight forward lean) |
| **↓ / S** | Move down |

---

## Architecture Overview

### Instantiation Chain

```
Bootstrap.Awake()
  │
  ├─ ConfigureCamera()        — sets orthographic size, background colour
  ├─ CreateBackground()       — large dark sprite behind everything
  └─ CreateGameManager()
       │
       └─ GameManager.Initialize()
            │
            ├─ new LaneSystem(3 lanes, 6 world-unit road width)
            │
            ├─ RoadScroller.Initialize(lanes, camHalfH)
            │    └─ Creates 4 road-tile GameObjects with procedural sprites
            │       Tiles scroll down & recycle when below screen
            │
            ├─ UIManager.Initialize()
            │    └─ Creates EventSystem, Canvas, HUD texts, GameOverPanel
            │
            ├─ TrafficSpawner.Initialize(lanes, camHalfH)
            │    └─ Pre-warms pool of 12 TrafficCar GameObjects
            │       Starts SpawnLoop coroutine
            │
            └─ PlayerController.Initialize(lanes, camHalfH)
                 └─ Builds player car GameObject with sprite, Rigidbody2D,
                    BoxCollider2D (non-trigger)
```

---

## System Descriptions

### `TextureFactory` (static)
Generates `Texture2D` at runtime and wraps them in `Sprite.Create()`.
- **`CreateCarSprite`** — body, roof, windshields, wheels, outline, headlights (player only)
- **`CreateRoadTileSprite`** — tarmac, kerbs, grass edges, lane dashes, edge lines
- **`CreateSolidSprite`** — flat colour rectangle (used for background & UI images)
- All sprites use **PPU = 100** so 1 texture pixel = 0.01 world units before scale

### `LaneSystem` (POCO)
Pure data class — no MonoBehaviour.
- Stores X positions of lane centres derived from road width ÷ lane count
- `GetLaneX(index)` → deterministic lane position
- `ClampToRoad(x, halfWidth)` → keeps objects inside road bounds

### `GameManager` (MonoBehaviour — Singleton)
- Holds references to all subsystems
- Tracks `GameState` (Playing / GameOver)
- Updates `CurrentScrollSpeed`, `CurrentTrafficSpeed`, `CurrentSpawnInterval`
  every frame based on survived time (difficulty ramps linearly per minute)
- `TriggerGameOver()` → stops spawning, disables player control, shows UI
- `RestartGame()` → resets all subsystems without reloading the scene

### `RoadScroller` (MonoBehaviour)
- Creates **4 road tile GameObjects** (enough to cover screen height + buffer)
- Each frame: translates all tiles by `CurrentScrollSpeed × deltaTime` downward
- Recycling: when a tile's centre falls below `−camHalfH − tileHalfH`, it is
  repositioned to just above the topmost tile (`maxY + tileHeight`)
- Road tile texture is shared (single `Sprite` instance) — no redundant allocations

### `PlayerController` (MonoBehaviour)
- `Rigidbody2D` (Kinematic) + `BoxCollider2D` (non-trigger, layer Default)
- `FixedUpdate` reads `Input.GetAxisRaw` → `MovePosition` for sub-pixel accuracy
- X clamped to road bounds; Y clamped to bottom portion of screen
- `OnTriggerEnter2D` fires when a traffic car's trigger collider overlaps →
  calls `GameManager.TriggerGameOver()`

### `TrafficCar` (MonoBehaviour)
- `Rigidbody2D` (Kinematic) + `BoxCollider2D` (**IsTrigger = true**), **Tag = "Traffic"**
- `FixedUpdate` calls `MovePosition` downward at `Speed` (which includes scroll speed)
- `Update` checks if `position.y < despawnY` → calls `Pool.ReturnToPool(this)`
- Sprite color picked from a palette of 8 at `Activate()` time — cheap variety

### `TrafficSpawner` (MonoBehaviour)
- **Object Pool**: `Queue<TrafficCar>` — pre-warmed with 12 cars at start
  - `GetFromPool()` — dequeue existing or `CreateCar()` if empty
  - `ReturnToPool()` — `SetActive(false)` + enqueue
- **SpawnLoop** coroutine:
  - Waits 1.2 s at start
  - Picks random lane ≠ last lane used (prevents consecutive same-lane blocks)
  - 15% chance of double spawn (two cars 0.1 s apart) for difficulty spikes
  - `WaitForSeconds(CurrentSpawnInterval)` — live difficulty scaling
- `ResetPool()` on restart: deactivates all active cars, clears the queue, restarts coroutine

### `UIManager` (MonoBehaviour)
- Creates `EventSystem` + `StandaloneInputModule` (needed for Button clicks)
- Creates `Canvas` (Screen Space Overlay, `CanvasScaler` for resolution independence)
- **HUD**: Score (top-left) + drop shadow + Speed label (top-right)
- **GameOverPanel**: dark overlay + title + final score + styled Restart button
- All `Text` components use the Unity built-in font with automatic version fallback
- `UpdateScore(int)` called every frame from GameManager
- `ShowGameOver(int)` / `HideGameOver()` toggle panel visibility

---

## Difficulty Scaling

```
CurrentScrollSpeed   = BaseScrollSpeed   + SpeedIncreasePerMinute  × minutes
CurrentTrafficSpeed  = CurrentScrollSpeed + TrafficExtraSpeed       + minutes × 0.8
CurrentSpawnInterval = max(MinSpawnInterval,
                           SpawnInterval - SpawnRateIncreasePerMin × minutes)
```

Defaults (tweakable in Inspector via `GameManager` serialized fields):

| Parameter | Default |
|---|---|
| BaseScrollSpeed | 4 u/s |
| TrafficExtraSpeed | 2 u/s |
| SpawnInterval | 2.2 s |
| SpeedIncreasePerMinute | 1.5 u/s |
| SpawnRateIncreasePerMin | 0.25 s |
| MinSpawnInterval | 0.45 s |

---

## Extending the Game

| Feature | Where to add |
|---|---|
| Sound effects | `GameManager.TriggerGameOver()`, `PlayerController.OnTriggerEnter2D` |
| High score persistence | `GameManager` → `PlayerPrefs.SetInt("HighScore", …)` |
| More lane counts | Change `LANE_COUNT` const in `GameManager` |
| Oncoming traffic | Add a second `TrafficSpawner` with cars moving upward |
| Power-ups | New `Pickup.cs` MonoBehaviour, spawned by `TrafficSpawner` |
| Mobile touch input | Replace `Input.GetAxisRaw` in `PlayerController.GetInput()` |
| Particle effects on crash | `ParticleSystem` component added in `TriggerGameOver()` |

---

## Physics Layer Setup (Optional but Recommended)

By default everything is on the Default layer and physics works via trigger detection.
For production, create dedicated layers in **Edit → Project Settings → Physics 2D**:

| Layer | Used by |
|---|---|
| `Player` | PlayerController |
| `Traffic` | TrafficCar |

Then set the layer matrix so Player↔Traffic can collide, but Traffic↔Traffic cannot
(prevents cars from triggering each other). Update the layer assignments in
`PlayerController.Build()` and `TrafficCar.Build()`.

---

## Common Issues

| Symptom | Fix |
|---|---|
| Text not visible | Change font name in `UIManager.GetFont()` to `"Arial.ttf"` |
| Cars don't collide | Ensure TrafficCar tag is `"Traffic"` (check Tags & Layers in Project Settings) |
| Road tiles flash | Increase `NUM_TILES` const in `RoadScroller` |
| Game runs too fast | Lower `BaseScrollSpeed` in GameManager Inspector |
| Double singleton error | Ensure only one Bootstrap GameObject exists in the scene |
