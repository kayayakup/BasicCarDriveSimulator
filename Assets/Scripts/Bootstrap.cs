using UnityEngine;

/// <summary>
/// ╔══════════════════════════════════════════════════════════════════════╗
/// ║                         BOOTSTRAP                                    ║
/// ║                                                                      ║
/// ║  This is the ONLY script you attach manually.                        ║
/// ║                                                                      ║
/// ║  Setup:                                                              ║
/// ║    1. Create an empty scene (File → New Scene → Basic 2D).          ║
/// ║    2. Create one empty GameObject (Ctrl+Shift+N).                   ║
/// ║    3. Name it "Bootstrap".                                           ║
/// ║    4. Add this script as a component.                                ║
/// ║    5. Press Play.                                                    ║
/// ║                                                                      ║
/// ║  Everything else (camera settings, road, player, traffic, UI)       ║
/// ║  is created programmatically at runtime by the systems below.       ║
/// ╚══════════════════════════════════════════════════════════════════════╝
/// </summary>
public class Bootstrap : MonoBehaviour
{
    [Header("Camera")]
    [Tooltip("Orthographic half-height of the gameplay view.")]
    [SerializeField] private float _cameraSize = 7.5f;

    [Header("Game Settings")]
    [Tooltip("Road lanes (minimum 2, recommended 3-5).")]
    [SerializeField] private int _laneCount = 3;

    // ─────────────────────────────────────────────────────────────────────
    private void Awake()
    {
        ConfigureCamera();
        CreateBackground();
        CreateGameManager();
    }

    // ── Camera ────────────────────────────────────────────────────────────
    private void ConfigureCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            // Scene had no camera — create one
            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            cam       = camGO.AddComponent<Camera>();
            camGO.AddComponent<AudioListener>();
        }

        cam.orthographic      = true;
        cam.orthographicSize  = _cameraSize;
        cam.backgroundColor   = new Color(0.13f, 0.13f, 0.13f, 1f);
        cam.clearFlags        = CameraClearFlags.SolidColor;
        cam.transform.position = new Vector3(0f, 0f, -10f);
        cam.transform.rotation = Quaternion.identity;
        cam.nearClipPlane     = 0.1f;
        cam.farClipPlane      = 100f;
    }

    // ── Background fills ──────────────────────────────────────────────────
    /// <summary>
    /// Creates a single large dark sprite behind the road to fill any
    /// screen area not covered by road tiles (extreme aspect ratios).
    /// </summary>
    private void CreateBackground()
    {
        var go       = new GameObject("Background");
        var sr       = go.AddComponent<SpriteRenderer>();
        sr.sprite    = TextureFactory.CreateSolidSprite(4, 4, new Color(0.10f, 0.10f, 0.10f));
        sr.sortingOrder = -10;

        // Scale to cover a very wide screen regardless of aspect ratio
        go.transform.localScale = new Vector3(40f, 20f, 1f);
        go.transform.position   = Vector3.zero;
    }

    // ── GameManager (owns all subsystems) ────────────────────────────────
    private void CreateGameManager()
    {
        var gmGO = new GameObject("GameManager");
        var gm   = gmGO.AddComponent<GameManager>();

        // Expose lane count to GameManager via the field — simple reflection-free
        // approach: we set it before Initialize() so it can read it.
        // (GameManager has its own const defaults; here we override for flexibility.)
        gm.Initialize();
    }
}
