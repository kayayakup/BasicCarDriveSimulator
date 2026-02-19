using UnityEngine;
using System.Collections;

/// <summary>
/// Central game-state controller. Owns all runtime systems.
/// Bootstrapped by Bootstrap.cs — call Initialize() exactly once.
/// </summary>
public class GameManager : MonoBehaviour
{
    // ── Singleton ─────────────────────────────────────────────────────────
    public static GameManager Instance { get; private set; }

    // ── Game-state enum ───────────────────────────────────────────────────
    public enum GameState { Playing, GameOver }
    public GameState State { get; private set; } = GameState.GameOver;

    // ── Difficulty parameters (public so subsystems can read them) ────────
    [Header("Starting values")]
    public float BaseScrollSpeed   = 4f;    // road scroll speed (world units/sec)
    public float TrafficExtraSpeed = 2f;    // extra speed added to traffic cars
    public float SpawnInterval     = 2.2f;  // seconds between traffic spawns

    [Header("Scaling per minute survived")]
    public float SpeedIncreasePerMinute  = 1.5f;
    public float SpawnRateIncreasePerMin = 0.25f;  // reduction in spawn interval
    public float MinSpawnInterval        = 0.45f;

    // ── Runtime values ─────────────────────────────────────────────────────
    public float CurrentScrollSpeed   { get; private set; }
    public float CurrentTrafficSpeed  { get; private set; }
    public float CurrentSpawnInterval { get; private set; }

    // ── Score ──────────────────────────────────────────────────────────────
    public int  Score          { get; private set; }
    public int  HighScore      { get; private set; }
    private float _survivalTime;

    // ── Systems ────────────────────────────────────────────────────────────
    public LaneSystem       Lanes          { get; private set; }
    public RoadScroller     Road           { get; private set; }
    public PlayerController Player         { get; private set; }
    public TrafficSpawner   Spawner        { get; private set; }
    public UIManager        UI             { get; private set; }

    // ── Config ─────────────────────────────────────────────────────────────
    private const int   LANE_COUNT    = 3;
    private const float ROAD_WIDTH    = 6f;   // drivable road in world units
    private const float CAM_HALF_H    = 7.5f;   // camera orthographic size

    // ─────────────────────────────────────────────────────────────────────
    // Bootstrap entry-point
    // ─────────────────────────────────────────────────────────────────────
    public void Initialize()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        HighScore = PlayerPrefs.GetInt("HighScore", 0);

        // Pure-data lane system
        Lanes = new LaneSystem(LANE_COUNT, ROAD_WIDTH);

        // Create and wire all subsystems
        Road    = CreateSystem<RoadScroller>("RoadScroller");
        UI      = CreateSystem<UIManager>("UIManager");
        Spawner = CreateSystem<TrafficSpawner>("TrafficSpawner");
        Player  = CreateSystem<PlayerController>("PlayerController");

        Road.Initialize(Lanes, CAM_HALF_H);
        UI.Initialize();
        Spawner.Initialize(Lanes, CAM_HALF_H);
        Player.Initialize(Lanes, CAM_HALF_H);

        StartGame();
    }

    // ─────────────────────────────────────────────────────────────────────
    // State transitions
    // ─────────────────────────────────────────────────────────────────────
    public void StartGame()
    {
        _survivalTime = 0f;
        Score = 0;

        ResetDifficulty();
        Spawner.ResetPool();
        Player.ResetPlayer();
        UI.HideGameOver();
        UI.UpdateScore(0);

        State = GameState.Playing;
    }

    public void RestartGame() => StartGame();

    public void TriggerGameOver()
    {
        if (State == GameState.GameOver) return;
        State = GameState.GameOver;

        if (Score > HighScore)
        {
            HighScore = Score;
            PlayerPrefs.SetInt("HighScore", HighScore);
            PlayerPrefs.Save();
        }

        Spawner.StopSpawning();
        Player.DisableControl();
        UI.ShowGameOver(Score, HighScore);
    }

    // ─────────────────────────────────────────────────────────────────────
    // Per-frame update (difficulty + score)
    // ─────────────────────────────────────────────────────────────────────
    private void Update()
    {
        if (State != GameState.Playing) return;

        _survivalTime += Time.deltaTime;
        Score = Mathf.FloorToInt(_survivalTime * 10f);
        UI.UpdateScore(Score);

        UpdateDifficulty();
    }

    private void ResetDifficulty()
    {
        CurrentScrollSpeed    = BaseScrollSpeed;
        CurrentTrafficSpeed   = BaseScrollSpeed + TrafficExtraSpeed;
        CurrentSpawnInterval  = SpawnInterval;
    }

    private void UpdateDifficulty()
    {
        float minutes = _survivalTime / 60f;

        CurrentScrollSpeed   = BaseScrollSpeed + SpeedIncreasePerMinute * minutes;
        CurrentTrafficSpeed  = CurrentScrollSpeed + TrafficExtraSpeed + minutes * 0.8f;
        CurrentSpawnInterval = Mathf.Max(MinSpawnInterval,
                                         SpawnInterval - SpawnRateIncreasePerMin * minutes);
    }

    // ─────────────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────────────
    private static T CreateSystem<T>(string goName) where T : Component
    {
        var go = new GameObject(goName);
        return go.AddComponent<T>();
    }
}
