using UnityEngine;

/// <summary>
/// Manages the player's car: sprite creation, physics, input handling,
/// boundary clamping, and collision detection.
/// 
/// Physics model:
///   - Rigidbody2D kinematic (we move via MovePosition for precision).
///   - BoxCollider2D (non-trigger) detects overlap with traffic triggers.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    // ── Car geometry (world units) ─────────────────────────────────────────
    private const float CAR_HALF_W = 0.70f;
    private const float CAR_HALF_H = 1.30f;
    private const int TEX_W = 44;
    private const int TEX_H = 80;

    // ── Movement ──────────────────────────────────────────────────────────
    private const float MOVE_SPEED = 26f;   // units/sec

    // ── References ────────────────────────────────────────────────────────
    private Rigidbody2D _rb;
    private LaneSystem _lanes;

    // ── Spawn / boundary ──────────────────────────────────────────────────
    private Vector2 _spawnPosition;
    private float _minY, _maxY;    // vertical travel limits
    private float _roadHalfW;

    // ── State ─────────────────────────────────────────────────────────────
    private bool _controlEnabled;

    // ── Visuals ───────────────────────────────────────────────────────────
    private SpriteRenderer _sr;

    // ─────────────────────────────────────────────────────────────────────
    private Camera _mainCamera;
    public Vector2 _fingerOffset;
    private bool _dragActive;
    // ─────────────────────────────────────────────────────────────────────
    public AudioSource _audioSource;
    public AudioClip _audioClip;
    // ─────────────────────────────────────────────────────────────────────
    private void Start()
    {
        _mainCamera = Camera.main;
        _audioSource = GameObject.Find("Audio").GetComponent<AudioSource>();
        _audioClip = Resources.Load<AudioClip>("Audio/CarCrash");
    }

    public void Initialize(LaneSystem lanes, float camHalfH)
    {
        _lanes = lanes;
        _roadHalfW = lanes.RoadHalfWidth - CAR_HALF_W;
        _spawnPosition = new Vector2(0f, -camHalfH + 1.5f);
        _minY = -camHalfH + CAR_HALF_H + 0.2f;
        _maxY = -camHalfH + camHalfH * 0.6f;  // top of player-accessible area

        BuildGameObject();
        ResetPlayer();
    }

    private void BuildGameObject()
    {
        gameObject.name = "PlayerCar";
        gameObject.layer = LayerMask.NameToLayer("Default");

        // Sprite
        _sr = gameObject.AddComponent<SpriteRenderer>();
        _sr.sprite = TextureFactory.CreateCarSprite(TEX_W, TEX_H,
                               new Color(0.10f, 0.45f, 0.95f), isPlayer: true);
        _sr.sortingOrder = 3;

        // Scale sprite to desired world size
        Vector2 nativeSize = _sr.sprite.bounds.size;
        transform.localScale = new Vector3(
            CAR_HALF_W * 2f / nativeSize.x,
            CAR_HALF_H * 2f / nativeSize.y,
            1f);

        // Physics — Dynamic so the physics engine reliably fires
        // OnTriggerEnter2D against Kinematic traffic triggers.
        _rb = GetComponent<Rigidbody2D>();
        _rb.bodyType = RigidbodyType2D.Dynamic;
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
        _rb.mass = 1f;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        // Collider
        var col = gameObject.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.4f, 0.75f);   // size in local space; scaling handles world size
        col.isTrigger = false;
    }

    // ─────────────────────────────────────────────────────────────────────
    public void ResetPlayer()
    {
        transform.position = _spawnPosition;
        if (_rb != null) _rb.velocity = Vector2.zero;
        _controlEnabled = true;
        gameObject.SetActive(true);
    }

    public void DisableControl() => _controlEnabled = false;

    // ─────────────────────────────────────────────────────────────────────
    private void FixedUpdate()
    {
        if (!_controlEnabled ||
            GameManager.Instance == null ||
            GameManager.Instance.State != GameManager.GameState.Playing) return;

        Vector2 inputTarget = GetInputTarget();

        if (_dragActive)
        {
            Vector2 next = Vector2.MoveTowards(
                _rb.position,
                inputTarget,
                MOVE_SPEED * Time.fixedDeltaTime
            );

            next.x = Mathf.Clamp(next.x, -_roadHalfW, _roadHalfW);
            next.y = Mathf.Clamp(next.y, _minY, _maxY);

            _rb.MovePosition(next);
        }
    }


    private Vector2 GetInputTarget()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Vector2 worldPos = _mainCamera.ScreenToWorldPoint(Input.mousePosition);
            _fingerOffset = _rb.position - worldPos;
            _dragActive = true;
        }

        if (Input.GetMouseButtonUp(0))
            _dragActive = false;

        if (_dragActive)
        {
            Vector2 worldPos = _mainCamera.ScreenToWorldPoint(Input.mousePosition);
            return worldPos + _fingerOffset;
        }

        return _rb.position;
    }


    // ─────────────────────────────────────────────────────────────────────
    // Collision — traffic cars have BoxCollider2D set as trigger
    // ─────────────────────────────────────────────────────────────────────
    private void OnTriggerEnter2D(Collider2D other)
    {
        _audioSource.PlayOneShot(_audioClip);
        GoogleAdmobManager.Instance.adCounter++;
        if (!_controlEnabled) return;

        if (other.CompareTag("Traffic"))
            GameManager.Instance.TriggerGameOver();
    }
}
