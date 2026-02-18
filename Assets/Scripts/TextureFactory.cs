using UnityEngine;

/// <summary>
/// Static factory that programmatically generates Texture2D and Sprite objects.
/// All visuals in the game are created here — no external assets required.
/// </summary>
public static class TextureFactory
{
    // ── Pixel-Per-Unit for all generated sprites ──────────────────────────
    private const float PPU = 100f;

    // ─────────────────────────────────────────────────────────────────────
    // Public sprite creators
    // ─────────────────────────────────────────────────────────────────────

    /// <summary>Creates a flat solid-colour sprite.</summary>
    public static Sprite CreateSolidSprite(int w, int h, Color color)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode   = TextureWrapMode.Clamp
        };
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        tex.SetPixels(pixels);
        tex.Apply();
        return ToSprite(tex);
    }

    /// <summary>
    /// Creates a detailed car sprite viewed top-down.
    /// bodyColor drives the main paint; windows, wheels and highlights are generated.
    /// </summary>
    public static Sprite CreateCarSprite(int w, int h, Color bodyColor, bool isPlayer = false)
    {
        var tex    = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        var pixels = new Color[w * h];

        // Transparent background
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

        // --- Body ---
        FillRect(pixels, w, h, 0, 0, w, h, bodyColor);

        // --- Roof (slightly darker) ---
        Color roof = bodyColor * 0.8f; roof.a = 1f;
        FillRect(pixels, w, h, 3, h / 5, w - 6, h * 3 / 5, roof);

        // --- Windshields ---
        Color glass = new Color(0.55f, 0.80f, 1f, 0.85f);
        int glassW  = w - 10;
        int glassH  = h / 7;
        int glassX  = 5;
        // Front windshield (top of texture = front of car)
        FillRect(pixels, w, h, glassX, h - h / 5 - glassH, glassW, glassH, glass);
        // Rear windshield
        FillRect(pixels, w, h, glassX, h / 5, glassW, glassH, glass);

        // --- Wheels (4 corners) ---
        Color wheel    = new Color(0.08f, 0.08f, 0.08f, 1f);
        Color hubcap   = new Color(0.55f, 0.55f, 0.60f, 1f);
        int   wheelW   = Mathf.Max(3, w / 5);
        int   wheelH   = Mathf.Max(4, h / 7);
        // Front-left, front-right, rear-left, rear-right
        DrawWheel(pixels, w, h, 0,         h - wheelH - 1, wheelW, wheelH, wheel, hubcap);
        DrawWheel(pixels, w, h, w - wheelW, h - wheelH - 1, wheelW, wheelH, wheel, hubcap);
        DrawWheel(pixels, w, h, 0,         1,              wheelW, wheelH, wheel, hubcap);
        DrawWheel(pixels, w, h, w - wheelW, 1,              wheelW, wheelH, wheel, hubcap);

        // --- Player headlights ---
        if (isPlayer)
        {
            Color headlight = new Color(1f, 1f, 0.7f, 1f);
            FillRect(pixels, w, h, 2,     h - 3, wheelW - 1, 2, headlight);
            FillRect(pixels, w, h, w - wheelW + 1, h - 3, wheelW - 2, 2, headlight);
        }

        // --- Outline ---
        DrawOutline(pixels, w, h, new Color(0f, 0f, 0f, 0.6f));

        tex.SetPixels(pixels);
        tex.Apply();
        return ToSprite(tex);
    }

    /// <summary>
    /// Creates a scrollable road tile that includes the tarmac, kerbs,
    /// sidewalk strips, edge lines and dashed centre-lane dividers.
    /// </summary>
    public static Sprite CreateRoadTileSprite(int w, int h, int laneCount, float roadFraction)
    {
        var tex    = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        var pixels = new Color[w * h];

        // Grass / out-of-bounds background
        Color grass = new Color(0.20f, 0.45f, 0.15f, 1f);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = grass;

        // Kerb (checker strip between grass and road)
        Color kerbA = new Color(0.80f, 0.80f, 0.80f, 1f);
        Color kerbB = new Color(0.85f, 0.15f, 0.15f, 1f);
        int kerbW   = Mathf.Max(4, w / 20);

        int roadPx  = Mathf.RoundToInt(w * roadFraction);
        int roadX0  = (w - roadPx) / 2;
        int roadX1  = roadX0 + roadPx;

        // Draw kerb strips
        for (int y = 0; y < h; y++)
        {
            bool even = (y / 8) % 2 == 0;
            Color kc  = even ? kerbA : kerbB;
            FillRow(pixels, w, roadX0 - kerbW, roadX0, y, kc);
            FillRow(pixels, w, roadX1, roadX1 + kerbW, y, kc);
        }

        // Tarmac
        Color tarmac = new Color(0.22f, 0.22f, 0.22f, 1f);
        FillRect(pixels, w, h, roadX0, 0, roadPx, h, tarmac);

        // Edge white solid lines
        Color white = Color.white;
        FillRect(pixels, w, h, roadX0,       0, 3, h, white);
        FillRect(pixels, w, h, roadX1 - 3,   0, 3, h, white);

        // Dashed lane dividers
        Color dashColor = new Color(1f, 0.85f, 0.1f, 1f);
        int laneW       = roadPx / laneCount;
        int dashHeight  = h / 6;
        int dashGap     = h / 6;

        for (int lane = 1; lane < laneCount; lane++)
        {
            int lx = roadX0 + lane * laneW - 1;
            for (int dy = 0; dy < h; dy += dashHeight + dashGap)
                FillRect(pixels, w, h, lx, dy, 3, dashHeight, dashColor);
        }

        tex.SetPixels(pixels);
        tex.Apply();
        return ToSprite(tex);
    }

    // ─────────────────────────────────────────────────────────────────────
    // Internal helpers
    // ─────────────────────────────────────────────────────────────────────

    private static void FillRect(Color[] p, int tw, int th, int x, int y, int rw, int rh, Color c)
    {
        for (int py = y; py < y + rh && py < th; py++)
        for (int px = x; px < x + rw && px < tw; px++)
            if (px >= 0 && py >= 0)
                p[py * tw + px] = c;
    }

    private static void FillRow(Color[] p, int tw, int x0, int x1, int y, Color c)
    {
        if (y < 0) return;
        for (int x = Mathf.Max(0, x0); x < Mathf.Min(tw, x1); x++)
            p[y * tw + x] = c;
    }

    private static void DrawWheel(Color[] p, int tw, int th, int x, int y, int ww, int wh,
                                   Color outer, Color hub)
    {
        FillRect(p, tw, th, x,          y,          ww,     wh,     outer);
        FillRect(p, tw, th, x + 1,      y + 1,      ww - 2, wh - 2, hub);
    }

    private static void DrawOutline(Color[] p, int w, int h, Color c)
    {
        for (int x = 0; x < w; x++) { p[0 * w + x] = c; p[(h - 1) * w + x] = c; }
        for (int y = 0; y < h; y++) { p[y * w + 0] = c; p[y * w + w - 1]   = c; }
    }

    private static Sprite ToSprite(Texture2D tex) =>
        Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                      new Vector2(0.5f, 0.5f), PPU);
}
