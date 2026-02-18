using System.Collections;
using UnityEngine;

/// <summary>
/// Represents a single AI traffic car.  
/// Moves straight down at <see cref="Speed"/> each frame.  
/// When it leaves the bottom of the visible area it calls back to
/// <see cref="TrafficSpawner"/> to be returned to the object pool.
///
/// Physics:
///   Rigidbody2D (kinematic) + BoxCollider2D (IsTrigger = true)
///   Tagged "Traffic" so PlayerController.OnTriggerEnter2D can detect it.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class TrafficCar : MonoBehaviour
{
    // ── World-space car half-extents ──────────────────────────────────────
    public const float CAR_HALF_W = 0.66f;
    public const float CAR_HALF_H = 1.20f;
    private const int TEX_W = 40;
    private const int TEX_H = 74;

    // ── Injected per-spawn ────────────────────────────────────────────────
    public float Speed { get; set; }
    public float DespawnBelowY { get; set; }

    // ── References set once at pool-creation time ─────────────────────────
    public TrafficSpawner Pool { private get; set; }

    // ── Components ────────────────────────────────────────────────────────
    private Rigidbody2D _rb;
    private SpriteRenderer _sr;

    // ── Color palette for variety ─────────────────────────────────────────
    private static readonly Color[] CarColors =
    {
        new Color(0.85f, 0.15f, 0.15f),   // red
        new Color(0.95f, 0.60f, 0.05f),   // orange
        new Color(0.15f, 0.70f, 0.25f),   // green
        new Color(0.80f, 0.80f, 0.15f),   // yellow
        new Color(0.55f, 0.20f, 0.75f),   // purple
        new Color(0.90f, 0.90f, 0.90f),   // white
        new Color(0.25f, 0.25f, 0.25f),   // dark grey
        new Color(0.70f, 0.35f, 0.10f),   // brown
    };

    // ── Sprite cache (one per colour) — avoids recreating textures ────────
    private static Sprite[] _spriteCache;

    // ─────────────────────────────────────────────────────────────────────
    /// <summary>
    /// Called once when the car GameObject is first created for the pool.
    /// Sets up components. Color is assigned per spawn in <see cref="Activate"/>.
    /// </summary>
    public void Build()
    {
        gameObject.name = "TrafficCar";
        gameObject.tag = "Traffic";

        // Sprite cache guarantee
        EnsureSpriteCache();

        // SpriteRenderer guarantee
        _sr = GetComponent<SpriteRenderer>();
        if (_sr == null)
            _sr = gameObject.AddComponent<SpriteRenderer>();

        _sr.sprite = _spriteCache[0];
        _sr.sortingOrder = 2;

        // Scale
        Vector2 native = _sr.sprite.bounds.size;
        transform.localScale = new Vector3(
            (CAR_HALF_W * 2f) / native.x,
            (CAR_HALF_H * 2f) / native.y,
            1f);

        // Rigidbody guarantee
        _rb = GetComponent<Rigidbody2D>();
        if (_rb == null)
            _rb = gameObject.AddComponent<Rigidbody2D>();

        _rb.bodyType = RigidbodyType2D.Kinematic;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // Collider guarantee
        var col = GetComponent<BoxCollider2D>();
        if (col == null)
            col = gameObject.AddComponent<BoxCollider2D>();

        col.isTrigger = true;
        col.size = new Vector2(0.45f, 0.8f);
    }

    private void EnsureSpriteCache()
    {
        if (_spriteCache != null && _spriteCache.Length > 0)
            return;

        if (CarColors == null || CarColors.Length == 0)
        {
            Debug.LogError("CarColors not defined!");
            return;
        }

        _spriteCache = new Sprite[CarColors.Length];

        for (int i = 0; i < CarColors.Length; i++)
        {
            _spriteCache[i] = TextureFactory.CreateCarSprite(
                TEX_W,
                TEX_H,
                CarColors[i]
            );
        }
    }

    private void GenerateSprites()
    {
        int variantCount = 4;
        _spriteCache = new Sprite[variantCount];

        for (int i = 0; i < variantCount; i++)
        {
            Texture2D tex = new Texture2D(32, 64);
            tex.filterMode = FilterMode.Point;

            Color col = Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f);

            for (int x = 0; x < tex.width; x++)
                for (int y = 0; y < tex.height; y++)
                    tex.SetPixel(x, y, col);

            tex.Apply();

            _spriteCache[i] = Sprite.Create(
                tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                32f
            );
        }
    }

    // ─────────────────────────────────────────────────────────────────────
    /// <summary>Called each time a pooled car is reused for a new spawn.</summary>
    public void Activate(Vector2 position, float speed, float despawnBelowY)
    {
        if (_sr == null || _spriteCache == null || _spriteCache.Length == 0)
        {
            Debug.LogWarning("TrafficCar was not properly built. Rebuilding...");
            Build();
        }

        transform.position = position;
        Speed = speed;
        DespawnBelowY = despawnBelowY;

        int idx = Random.Range(0, _spriteCache.Length);
        _sr.sprite = _spriteCache[idx];

        if (_rb != null)
            _rb.velocity = Vector2.zero;

        gameObject.SetActive(true);

        _sr.enabled = false; // önce görünmez

        StartCoroutine(DelayedVisualEnable());
    }

    private IEnumerator DelayedVisualEnable()
    {
        yield return new WaitForSeconds(0.5f);
        if (_sr != null)
            _sr.enabled = true;
    }



    // ─────────────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        if (GameManager.Instance == null ||
            GameManager.Instance.State != GameManager.GameState.Playing) return;

        // Move downward at combined scroll + own speed
        float totalSpeed = Speed;
        _rb.MovePosition(_rb.position + Vector2.down * (totalSpeed * Time.fixedDeltaTime));
    }

    private void Update()
    {
        if (!gameObject.activeSelf) return;

        if (transform.position.y < DespawnBelowY)
        {
            if (Pool != null)
                Pool.ReturnToPool(this);
            else
                gameObject.SetActive(false);
        }
    }

}
