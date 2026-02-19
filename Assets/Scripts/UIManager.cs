using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Builds the entire UI hierarchy at runtime — no prefabs, no scenes.
///
/// Hierarchy created:
///   EventSystem (standalone input module)
///   Canvas (ScreenSpaceOverlay)
///     ├─ ScoreText
///     ├─ SpeedLabel
///     └─ GameOverPanel (hidden by default)
///           ├─ GameOverTitle
///           ├─ FinalScoreText
///           └─ RestartButton
///                 └─ ButtonLabel
/// </summary>
public class UIManager : MonoBehaviour
{
    // ── UI element references ──────────────────────────────────────────────
    private Text       _scoreText;
    private Text       _speedText;
    private Text       _gameOverTitle;
    private Text       _finalScoreText;
    private Text       _highScoreText;
    private GameObject _gameOverPanel;

    // ── Canvas reference for sorting ──────────────────────────────────────
    private Canvas _canvas;

    // ─────────────────────────────────────────────────────────────────────
    public void Initialize()
    {
        CreateEventSystem();
        CreateCanvas();
        CreateHUD();
        CreateGameOverPanel();
    }

    // ─────────────────────────────────────────────────────────────────────
    // Builder helpers
    // ─────────────────────────────────────────────────────────────────────
    private static void CreateEventSystem()
    {
        // Avoid duplicates
        if (FindObjectOfType<EventSystem>() != null) return;

        var esGO = new GameObject("EventSystem");
        esGO.AddComponent<EventSystem>();
        esGO.AddComponent<StandaloneInputModule>();
    }

    private void CreateCanvas()
    {
        var go    = new GameObject("Canvas");
        _canvas   = go.AddComponent<Canvas>();
        _canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 50;

        var scaler                = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode        = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight  = 0.5f;

        go.AddComponent<GraphicRaycaster>();
    }

    private void CreateHUD()
    {
        // Ana score text - size 38'den 76'ya çıkarıldı
        _scoreText = MakeText("ScoreText", _canvas.transform,
            font: GetFont(), size: 76, color: Color.white, text: "Score: 0",
            anchorMin: new Vector2(0, 1), anchorMax: new Vector2(0, 1),
            pivot: new Vector2(0, 1),
            pos: new Vector2(16, -75), sizeDelta: new Vector2(600, 100)); // sizeDelta da iki katına çıkarıldı

        // Shadow da aynı boyutta olmalı - size 38'den 76'ya çıkarıldı
        var shadow = MakeText("Shadow", _scoreText.transform,
            font: GetFont(), size: 76,
            color: new Color(0, 0, 0, 0.5f), text: "Score: 0",
            anchorMin: Vector2.zero, anchorMax: Vector2.one,
            pivot: new Vector2(0, 1),
            pos: new Vector2(4, -4), sizeDelta: Vector2.zero); // Gölge offseti de iki katına çıkarıldı

        shadow.alignment = _scoreText.alignment;
        shadow.transform.SetAsFirstSibling();

        // Speed label - size 30'dan 60'a çıkarıldı
        _speedText = MakeText("SpeedText", _canvas.transform,
            font: GetFont(), size: 60,
            color: new Color(0.9f, 0.9f, 0.5f), text: "",
            anchorMin: new Vector2(1, 1), anchorMax: new Vector2(1, 1),
            pivot: new Vector2(1, 1),
            pos: new Vector2(-16, -75), sizeDelta: new Vector2(520, 100)); // sizeDelta da iki katına çıkarıldı

        _speedText.alignment = TextAnchor.UpperRight;
    }


    private void CreateGameOverPanel()
    {
        // Semi-transparent dark overlay
        _gameOverPanel = new GameObject("GameOverPanel");
        _gameOverPanel.transform.SetParent(_canvas.transform, false);

        var img   = _gameOverPanel.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.72f);

        var rt = _gameOverPanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // Title
        _gameOverTitle = MakeText("GameOverTitle", _gameOverPanel.transform,
            font: GetFont(), size: 72, color: new Color(0.95f, 0.25f, 0.25f), text: "GAME OVER",
            anchorMin: new Vector2(0.5f, 0.5f), anchorMax: new Vector2(0.5f, 0.5f),
            pivot: new Vector2(0.5f, 0.5f),
            pos: new Vector2(0, 90), sizeDelta: new Vector2(600, 100));
        _gameOverTitle.alignment = TextAnchor.MiddleCenter;
        _gameOverTitle.fontStyle = FontStyle.Bold;

        // Final score
        _finalScoreText = MakeText("FinalScore", _gameOverPanel.transform,
            font: GetFont(), size: 42, color: Color.white, text: "",
            anchorMin: new Vector2(0.5f, 0.5f), anchorMax: new Vector2(0.5f, 0.5f),
            pivot: new Vector2(0.5f, 0.5f),
            pos: new Vector2(0, 20), sizeDelta: new Vector2(500, 60));
        _finalScoreText.alignment = TextAnchor.MiddleCenter;

        // Restart button
        CreateRestartButton(_gameOverPanel.transform);

        // High score
        _highScoreText = MakeText("HighScore", _gameOverPanel.transform,
            font: GetFont(), size: 36, color: new Color(1f, 0.84f, 0f), text: "",
            anchorMin: new Vector2(0.5f, 0.5f), anchorMax: new Vector2(0.5f, 0.5f),
            pivot: new Vector2(0.5f, 0.5f),
            pos: new Vector2(0, -20), sizeDelta: new Vector2(500, 50));
        _highScoreText.alignment = TextAnchor.MiddleCenter;
        _highScoreText.fontStyle = FontStyle.Bold;

        // Hint text
        MakeText("HintText", _gameOverPanel.transform,
            font: GetFont(), size: 22, color: new Color(1, 1, 1, 0.55f),
            text: "WASD / Arrow Keys to drive",
            anchorMin: new Vector2(0.5f, 0.5f), anchorMax: new Vector2(0.5f, 0.5f),
            pivot: new Vector2(0.5f, 0.5f),
            pos: new Vector2(0, -210), sizeDelta: new Vector2(400, 36))
            .alignment = TextAnchor.MiddleCenter;

        _gameOverPanel.SetActive(false);
    }

    private void CreateRestartButton(Transform parent)
    {
        var btnGO     = new GameObject("RestartButton");
        btnGO.transform.SetParent(parent, false);

        var img       = btnGO.AddComponent<Image>();
        img.color     = new Color(0.15f, 0.65f, 0.20f, 1f);

        var btn       = btnGO.AddComponent<Button>();

        // Button colour transitions
        var colors        = btn.colors;
        colors.normalColor      = new Color(0.15f, 0.65f, 0.20f);
        colors.highlightedColor = new Color(0.20f, 0.80f, 0.25f);
        colors.pressedColor     = new Color(0.10f, 0.45f, 0.14f);
        btn.colors        = colors;

        btn.onClick.AddListener(() =>
        {
            if (GameManager.Instance != null)
                GameManager.Instance.RestartGame();
        });

        var rt            = btnGO.GetComponent<RectTransform>();
        rt.anchorMin      = new Vector2(0.5f, 0.5f);
        rt.anchorMax      = new Vector2(0.5f, 0.5f);
        rt.pivot          = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0, -145);
        rt.sizeDelta      = new Vector2(240, 65);

        var label         = MakeText("Label", btnGO.transform,
            font: GetFont(), size: 34, color: Color.white, text: "RESTART",
            anchorMin: Vector2.zero, anchorMax: Vector2.one,
            pivot: new Vector2(0.5f, 0.5f),
            pos: Vector2.zero, sizeDelta: Vector2.zero);
        label.alignment   = TextAnchor.MiddleCenter;
        label.fontStyle   = FontStyle.Bold;
    }

    // ─────────────────────────────────────────────────────────────────────
    // Public API
    // ─────────────────────────────────────────────────────────────────────
    public void UpdateScore(int score)
    {
        if (_scoreText == null) return;

        string text = $"Score: {score:N0}";
        _scoreText.text = text;

        var shadow = _scoreText.transform.Find("Shadow")?.GetComponent<Text>();
        if (shadow != null)
            shadow.text = text;

        if (_speedText != null && GameManager.Instance != null)
            _speedText.text = $"Speed: {GameManager.Instance.CurrentScrollSpeed:F1}";
    }

    public void ShowGameOver(int finalScore, int highScore)
    {
        if (_finalScoreText != null)
            _finalScoreText.text = $"Score: {finalScore:N0}";

        if (_highScoreText != null)
            _highScoreText.text = $"Best: {highScore:N0}";

        if (_gameOverPanel != null)
            _gameOverPanel.SetActive(true);
    }

    public void HideGameOver()
    {
        if (_gameOverPanel != null)
            _gameOverPanel.SetActive(false);
    }

    // ─────────────────────────────────────────────────────────────────────
    // Generic Text factory
    // ─────────────────────────────────────────────────────────────────────
    private Text MakeText(string name, Transform parent, Font font, int size,
                          Color color, string text,
                          Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
                          Vector2 pos, Vector2 sizeDelta)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        var t       = go.AddComponent<Text>();
        t.font      = font;
        t.fontSize  = size;
        t.color     = color;
        t.text      = text;

        var rt           = go.GetComponent<RectTransform>();
        rt.anchorMin     = anchorMin;
        rt.anchorMax     = anchorMax;
        rt.pivot         = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta     = sizeDelta;
        return t;
    }

    // ─────────────────────────────────────────────────────────────────────
    // Font resolution — handles differences across Unity versions
    // ─────────────────────────────────────────────────────────────────────
    private static Font _cachedFont;
    private static Font GetFont()
    {
        if (_cachedFont != null) return _cachedFont;

        // Unity 2022+ built-in font name
        _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_cachedFont != null) return _cachedFont;

        // Unity 2021 and earlier
        _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (_cachedFont != null) return _cachedFont;

        // OS fallback
        _cachedFont = Font.CreateDynamicFontFromOSFont("Arial", 24);
        return _cachedFont;
    }
}
