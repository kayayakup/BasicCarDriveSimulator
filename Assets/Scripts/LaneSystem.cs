using UnityEngine;

/// <summary>
/// Pure data class. Defines lane X-positions, road bounds, and helper methods
/// for deterministic lane queries. No MonoBehaviour — instantiated by GameManager.
/// </summary>
public class LaneSystem
{
    // ── Road geometry ─────────────────────────────────────────────────────
    public float RoadHalfWidth  { get; }          // half the drivable road width
    public float LaneWidth      { get; }
    public int   LaneCount      { get; }

    private readonly float[] _laneCentreX;

    // ── Construction ─────────────────────────────────────────────────────
    /// <param name="laneCount">Number of traffic lanes (≥2).</param>
    /// <param name="roadWidth">Total drivable road width in world units.</param>
    public LaneSystem(int laneCount, float roadWidth)
    {
        LaneCount     = Mathf.Max(2, laneCount);
        RoadHalfWidth = roadWidth * 0.5f;
        LaneWidth     = roadWidth / LaneCount;

        _laneCentreX = new float[LaneCount];
        float startX  = -RoadHalfWidth + LaneWidth * 0.5f;

        for (int i = 0; i < LaneCount; i++)
            _laneCentreX[i] = startX + i * LaneWidth;
    }

    // ── Queries ───────────────────────────────────────────────────────────
    /// <summary>Returns the world-space X centre of the requested lane.</summary>
    public float GetLaneX(int laneIndex) =>
        _laneCentreX[Mathf.Clamp(laneIndex, 0, LaneCount - 1)];

    /// <summary>Picks a random lane index.</summary>
    public int RandomLaneIndex() => Random.Range(0, LaneCount);

    /// <summary>Clamps a world-space X to stay within the road bounds.</summary>
    public float ClampToRoad(float x, float halfCarWidth) =>
        Mathf.Clamp(x, -RoadHalfWidth + halfCarWidth, RoadHalfWidth - halfCarWidth);
}
