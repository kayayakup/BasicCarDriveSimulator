using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages the traffic car object pool and controls spawn timing/lane assignment.
///
/// Pool design:
///   - Pre-warms INITIAL_POOL_SIZE cars on Start.
///   - GetFromPool() dequeues or creates; ReturnToPool() enqueues + deactivates.
///   - All instantiation uses AddComponent — no prefabs required.
///
/// Spawn logic:
///   - Uses a coroutine so spawn interval responds to real-time difficulty changes.
///   - Each spawn picks a random lane (with optional lane-blocking to prevent
///     impossible situations).
///   - Minimum lateral gap between simultaneous cars is enforced by tracking
///     the recently-used lane.
/// </summary>
public class TrafficSpawner : MonoBehaviour
{
    // ── Pool settings ─────────────────────────────────────────────────────
    private const int INITIAL_POOL_SIZE = 12;

    // ── Spawn bounds ─────────────────────────────────────────────────────
    private float _spawnY;       // Y just above camera top edge
    private float _despawnY;     // Y just below camera bottom edge

    // ── Systems ───────────────────────────────────────────────────────────
    private LaneSystem _lanes;

    // ── Object pool ───────────────────────────────────────────────────────
    private readonly Queue<TrafficCar> _pool = new Queue<TrafficCar>();

    // ── Spawn coroutine handle ────────────────────────────────────────────
    private Coroutine _spawnRoutine;

    // ── Lane-gap enforcement ──────────────────────────────────────────────
    // Tracks which lane was last used so consecutive spawns never share a lane.
    private int _lastLaneIndex = -1;

    // ─────────────────────────────────────────────────────────────────────
    public void Initialize(LaneSystem lanes, float camHalfH)
    {
        _lanes = lanes;
        _spawnY = camHalfH + TrafficCar.CAR_HALF_H + 0.5f;
        _despawnY = -camHalfH - TrafficCar.CAR_HALF_H - 0.5f;

        PreWarm(INITIAL_POOL_SIZE);
    }

    // ── Pool management ───────────────────────────────────────────────────
    private void PreWarm(int count)
    {
        for (int i = 0; i < count; i++)
            _pool.Enqueue(CreateCar());
    }

    private TrafficCar CreateCar()
    {
        var go = new GameObject("TrafficCar_Pooled");
        go.AddComponent<Rigidbody2D>();           // needed before Build()
        var car = go.AddComponent<TrafficCar>();
        car.Pool = this;
        car.Build();
        go.SetActive(false);
        return car;
    }

    private TrafficCar GetFromPool()
    {
        if (_pool.Count > 0)
        {
            var c = _pool.Dequeue();
            // Guard: car may have been destroyed (edge case during restart)
            if (c != null) return c;
        }
        return CreateCar();
    }

    public void ReturnToPool(TrafficCar car)
    {
        car.gameObject.SetActive(false);
        _pool.Enqueue(car);
    }

    // ── Lifecycle ─────────────────────────────────────────────────────────
    public void ResetPool()
    {
        // Deactivate all active cars and return them to the queue
        var active = FindObjectsByType<TrafficCar>(FindObjectsSortMode.None);
        foreach (var c in active)
        {
            if (c.gameObject.activeSelf)
            {
                c.gameObject.SetActive(false);
                _pool.Enqueue(c);
            }
        }

        StopSpawning();
        _lastLaneIndex = -1;
        _spawnRoutine = StartCoroutine(SpawnLoop());
    }

    public void StopSpawning()
    {
        if (_spawnRoutine != null)
        {
            StopCoroutine(_spawnRoutine);
            _spawnRoutine = null;
        }
    }

    // ── Spawn coroutine ───────────────────────────────────────────────────
    private IEnumerator SpawnLoop()
    {
        // Brief initial delay so player can see the road before traffic appears
        yield return new WaitForSeconds(1.2f);

        while (true)
        {
            if (GameManager.Instance != null &&
                GameManager.Instance.State == GameManager.GameState.Playing)
            {
                SpawnCar();
                float interval = GameManager.Instance.CurrentSpawnInterval;
                // Occasionally spawn two cars at once (side by side) for extra tension
                if (Random.value < 0.15f)
                {
                    yield return new WaitForSeconds(0.1f);
                    SpawnCar();
                }
                yield return new WaitForSeconds(interval);
            }
            else
            {
                yield return null;
            }
        }
    }

    private void SpawnCar()
    {
        int laneIndex = PickLane();
        if (laneIndex < 0) return;   // all lanes recently blocked

        float x = _lanes.GetLaneX(laneIndex);
        float speed = GameManager.Instance.CurrentTrafficSpeed
                      + Random.Range(-0.5f, 1.5f);   // per-car variance

        var car = GetFromPool();
        car.Activate(new Vector2(x, _spawnY + 5), speed, _despawnY);
        _lastLaneIndex = laneIndex;
    }

    /// <summary>
    /// Returns a lane index that is different from the last lane used,
    /// preventing impossible back-to-back blocks of the same lane.
    /// </summary>
    private int PickLane()
    {
        if (_lanes.LaneCount == 1) return 0;

        int attempts = 0;
        int idx;
        do
        {
            idx = _lanes.RandomLaneIndex();
            attempts++;
        }
        while (idx == _lastLaneIndex && attempts < 10);

        return idx;
    }
}
