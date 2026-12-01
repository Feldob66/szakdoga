using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the course from a list of tiles and inserts expansion tiles between holes.
/// </summary>
public class MapBuilder : MonoBehaviour
{
    [Header("Base Map Prefabs")]
    public GameObject startFab;
    public GameObject straightFab;
    public GameObject castleFab;
    public GameObject endFab;

    [Header("Expansion/Insert Prefabs")]
    public GameObject bumpDownWallsFab;
    public GameObject splineDefaultStraightBumpUpFab;
    public GameObject roundCornerAFab;
    public GameObject rampFab;
    public GameObject rampLargeFab;
    public GameObject rampMediumFab;
    public GameObject rampLowFab;
    public GameObject roundLargeCornerFab;
    public GameObject splideDefaultCornerLargeFab;
    public GameObject splineDefaultCornerLargeRampFab;
    public GameObject splineDefaultCornerSmallFab;
    public GameObject splineDefaultCornerSmallRampFab;
    public GameObject splineDefaultStraightHillCompleteHalfFab;
    public GameObject splineDefaultStraightHillCompleteFab;
    public GameObject splineDefaultCurveFab;
    public GameObject bumpWallsFab;
    public GameObject narrowSquareFab;
    public GameObject crestFab;
    public GameObject hillRoundFab;
    public GameObject hillSquareFab;
    public GameObject narrowBlockFab;
    public GameObject gapFab;
    public GameObject narrowRoundFab;
    public GameObject obstacleBlockFab;
    public GameObject rampSharpFab;
    public GameObject rampSquareFab;
    public GameObject sideFab;
    public GameObject splitFab;
    public GameObject splitStartFab;
    public GameObject splitWallsToOpenFab;
    public GameObject tunnelDoubleFab;
    public GameObject tunnelNarrowFab;
    public GameObject tunnelWideFab;
    public GameObject wallLeftFab;
    public GameObject wallRightFab;
    public GameObject wallsToOpenFab;
    public GameObject windmillFab;
    public GameObject squareCornerAFab;
    public GameObject skewCornerFab;
    public GameObject roundCornerBFab;
    public GameObject splineDefaultStraightBumpDownFab;
    public GameObject splineDefaultStraightFab;
    public GameObject rampSideFab;
    public GameObject rampHighFab;
    public GameObject skewLargeCornerFab;
    public GameObject rampLargeSideFab;

    [Header("Testing/Debug: Choose what to insert next!")]
    public ExpansionMode troubleTestMode = ExpansionMode.roundCornerA;

    /// <summary>
    /// Inspector context menu entry that inserts the troubleTestMode tile.
    /// </summary>
    [ContextMenu("Test Insert Tile and Shift")]
    public void TestInsertTileAndShift()
    {
        InsertTileAndShiftForward();
    }

    [Header("Insert Index: Choose where u like to insert next!")]
    public int insertIndex = 0;
    public ExpansionMode expandStart;
    public ExpansionMode expandEnd;

    /// <summary>
    /// Rolls random expansion tiles for the start and end slots.
    /// </summary>
    public void PickRandomExpansionModes()
    {
        Array values = Enum.GetValues(typeof(ExpansionMode));
        System.Random random = new System.Random();

        expandStart = (ExpansionMode)values.GetValue(random.Next(values.Length));
        expandEnd = (ExpansionMode)values.GetValue(random.Next(values.Length));
    }

    /// <summary>
    /// Tiles that can be added between holes.
    /// </summary>
    public enum ExpansionMode
    {
        BumpDownWalls,
        SplineDefaultStraightBumpUp,
        roundCornerA,
        Ramp,
        RampLarge,
        RampMedium,
        RampLow,
        RoundLargeCorner,
        SplideDefaultCornerLarge,
        SplineDefaultCornerLargeRamp,
        SplineDefaultCornerSmall,
        SplineDefaultCornerSmallRamp,
        SplineDefaultStraightHillCompleteHalf,
        SplineDefaultStraightHillComplete,
        SplineDefaultCurve,
        BumpWalls,
        NarrowSquare,
        Crest,
        HillRound,
        HillSquare,
        NarrowBlock,
        Gap,
        NarrowRound,
        ObstacleBlock,
        RampSharp,
        RampSquare,
        Side,
        Split,
        SplitStart,
        SplitWallsToOpen,
        TunnelDouble,
        TunnelNarrow,
        TunnelWide,
        WallLeft,
        WallRight,
        WallsToOpen,
        Windmill,
        SquareCornerA,
        SkewCorner,
        RoundCornerB,
        SplineDefaultStraightBumpDown,
        SplineDefaultStraight,
        RampSide,
        RampHigh,
        SkewLargeCorner,
        RampLargeSide,
    }

    /// <summary>
    /// Every tile the map can hold: the base tiles plus all expansions, with the same names as ExpansionMode.
    /// </summary>
    private enum TileKind
    {
        Start,
        Straight,
        Castle,
        End,
        BumpDownWalls,
        SplineDefaultStraightBumpUp,
        roundCornerA,
        Ramp,
        RampLarge,
        RampMedium,
        RampLow,
        RoundLargeCorner,
        SplideDefaultCornerLarge,
        SplineDefaultCornerLargeRamp,
        SplineDefaultCornerSmall,
        SplineDefaultCornerSmallRamp,
        SplineDefaultStraightHillCompleteHalf,
        SplineDefaultStraightHillComplete,
        SplineDefaultCurve,
        BumpWalls,
        NarrowSquare,
        Crest,
        HillRound,
        HillSquare,
        NarrowBlock,
        Gap,
        NarrowRound,
        ObstacleBlock,
        RampSharp,
        RampSquare,
        Side,
        Split,
        SplitStart,
        SplitWallsToOpen,
        TunnelDouble,
        TunnelNarrow,
        TunnelWide,
        WallLeft,
        WallRight,
        WallsToOpen,
        Windmill,
        SquareCornerA,
        SkewCorner,
        RoundCornerB,
        SplineDefaultStraightBumpDown,
        SplineDefaultStraight,
        RampSide,
        RampHigh,
        SkewLargeCorner,
        RampLargeSide,
    }

    [Header("Map Parent (root of built map)")]
    public Transform mapParent;

    private List<TileKind> logicalMap = new List<TileKind>();
    private List<Transform> spawnedTiles = new List<Transform>();

    /// <summary>
    /// Index of the last tile, the end tile.
    /// </summary>
    /// <returns>The last index.</returns>
    public int GetEndIndex()
    {
        return logicalMap.Count - 1;
    }

    /// <summary>
    /// Rolls the first expansions and builds the base course: start, straight, castle, end.
    /// </summary>
    private void Start()
    {
        PickRandomExpansionModes();

        logicalMap.Clear();
        logicalMap.Add(TileKind.Start);
        logicalMap.Add(TileKind.Straight);
        logicalMap.Add(TileKind.Castle);
        logicalMap.Add(TileKind.End);

        RebuildPhysicalMap();
    }

    /// <summary>
    /// Inserts the tile chosen in troubleTestMode after insertIndex and rebuilds the map.
    /// </summary>
    public void InsertTileAndShiftForward()
    {
        logicalMap.Insert(insertIndex + 1, ToTileKind(troubleTestMode));
        RebuildPhysicalMap();
    }

    /// <summary>
    /// The prefab used for an expansion tile, for previews.
    /// </summary>
    /// <param name="mode">The expansion tile.</param>
    /// <returns>The prefab, or null if none is assigned.</returns>
    public GameObject GetPrefab(ExpansionMode mode)
    {
        return GetPrefab(ToTileKind(mode));
    }

    /// <summary>
    /// Maps an expansion choice to its tile kind. Both enums share the same names.
    /// </summary>
    /// <param name="mode">The expansion tile.</param>
    /// <returns>The matching tile kind.</returns>
    private static TileKind ToTileKind(ExpansionMode mode)
    {
        return (TileKind)Enum.Parse(typeof(TileKind), mode.ToString());
    }

    /// <summary>
    /// Destroys the spawned tiles and places them again from the tile list, tracking position, turn and height.
    /// </summary>
    private void RebuildPhysicalMap()
    {
        foreach (var t in spawnedTiles)
            if (t) Destroy(t.gameObject);
        spawnedTiles.Clear();

        Vector3 pos = new Vector3(0f, -1f, 0f);
        float rot = 0f;
        float tileLength = 10f;
        float elevationOffset = 0f;
        float splideCornerLargeZOffset = 0f;

        for (int i = 0; i < logicalMap.Count; ++i)
        {
            // The start tile faces the other way
            float thisRot = i == 0 ? 180f : rot;

            GameObject prefab = GetPrefab(logicalMap[i]);
            if (!prefab) continue;

            if (logicalMap[i] == TileKind.SplineDefaultStraightBumpUp
                || logicalMap[i] == TileKind.SplineDefaultStraightBumpDown
                || logicalMap[i] == TileKind.SplineDefaultStraight)
            {
                Vector3 forward = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                Vector3 splinePos = pos + forward * -5f + forward * splideCornerLargeZOffset;

                var t = Instantiate(prefab, splinePos + Vector3.up * elevationOffset, Quaternion.Euler(0, thisRot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                pos += forward * 40f;
            }
            else if (logicalMap[i] == TileKind.SplineDefaultStraightHillCompleteHalf)
            {
                Vector3 forward = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                Vector3 splinePos = pos + forward * -5f + forward * splideCornerLargeZOffset;

                var t = Instantiate(prefab, splinePos + Vector3.up * elevationOffset, Quaternion.Euler(0, thisRot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                pos += forward * 40f;
                elevationOffset += 5f;
            }
            else if (logicalMap[i] == TileKind.SplineDefaultStraightHillComplete)
            {
                Vector3 forward = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                Vector3 splinePos = pos + forward * -5f + forward * splideCornerLargeZOffset;

                var t = Instantiate(prefab, splinePos + Vector3.up * elevationOffset, Quaternion.Euler(0, thisRot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                pos += forward * 40f;
                elevationOffset += 10f;
            }
            else if (logicalMap[i] == TileKind.RampLarge
                    || logicalMap[i] == TileKind.RampLargeSide)
            {
                Vector3 forward = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                Vector3 rampLargePos = pos + forward * 5f + forward * splideCornerLargeZOffset;

                var t = Instantiate(prefab, rampLargePos + Vector3.up * elevationOffset, Quaternion.Euler(0, thisRot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                pos += forward * 20f;
                elevationOffset += 5f;
            }
            else if (logicalMap[i] == TileKind.Ramp
                    || logicalMap[i] == TileKind.RampSide
                    || logicalMap[i] == TileKind.RampHigh)
            {
                var t = Instantiate(prefab, pos + Vector3.up * elevationOffset, Quaternion.Euler(0, thisRot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                Vector3 moveDir = Quaternion.Euler(0, rot, 0) * Vector3.forward;

                pos += moveDir * tileLength;
                elevationOffset += 5f;
            }
            else if (logicalMap[i] == TileKind.RampMedium)
            {
                var t = Instantiate(prefab, pos + Vector3.up * elevationOffset + Quaternion.Euler(0, rot, 0) * Vector3.forward * splideCornerLargeZOffset, Quaternion.Euler(0, thisRot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                Vector3 moveDir = Quaternion.Euler(0, rot, 0) * Vector3.forward;

                pos += moveDir * tileLength;
                elevationOffset += 2.5f;
            }
            else if (logicalMap[i] == TileKind.RampLow)
            {
                var t = Instantiate(prefab, pos + Vector3.up * elevationOffset + Quaternion.Euler(0, rot, 0) * Vector3.forward * splideCornerLargeZOffset, Quaternion.Euler(0, thisRot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                Vector3 moveDir = Quaternion.Euler(0, rot, 0) * Vector3.forward;

                pos += moveDir * tileLength;
                elevationOffset += 1f;
            }
            else if (logicalMap[i] == TileKind.RoundLargeCorner
                    || logicalMap[i] == TileKind.SkewLargeCorner)
            {
                Vector3 forward = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0, rot, 0) * Vector3.right;

                var t = Instantiate(prefab, pos + forward * 5f + right * 5f + Vector3.up * elevationOffset + forward * splideCornerLargeZOffset, Quaternion.Euler(0, rot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                pos += forward * 10f + right * 20f;
                rot += 90f;
            }
            else if (logicalMap[i] == TileKind.SplideDefaultCornerLarge)
            {
                Vector3 forward = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0, rot, 0) * Vector3.right;

                var t = Instantiate(prefab, pos + forward * -5f + Vector3.up * elevationOffset, Quaternion.Euler(0, rot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                pos += forward * 35f + right * 45f;
                rot += 90f;
            }
            else if (logicalMap[i] == TileKind.SplineDefaultCornerLargeRamp)
            {
                Vector3 forward = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0, rot, 0) * Vector3.right;

                var t = Instantiate(prefab, pos + forward * -5f + Vector3.up * elevationOffset, Quaternion.Euler(0, rot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                pos += forward * 35f + right * 45f;
                elevationOffset += 10f;
                rot += 90f;
            }
            else if (logicalMap[i] == TileKind.SplineDefaultCornerSmall)
            {
                Vector3 forward = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0, rot, 0) * Vector3.right;

                var t = Instantiate(prefab, pos + forward * -5f + Vector3.up * elevationOffset, Quaternion.Euler(0, rot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                pos += forward * 15f + right * 25f;
                rot += 90f;
            }
            else if (logicalMap[i] == TileKind.SplineDefaultCornerSmallRamp)
            {
                Vector3 forward = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0, rot, 0) * Vector3.right;

                var t = Instantiate(prefab, pos + forward * -5f + Vector3.up * elevationOffset, Quaternion.Euler(0, rot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                pos += forward * 15f + right * 25f;
                elevationOffset += 10f;
                rot += 90f;
            }
            else if (logicalMap[i] == TileKind.SplineDefaultCurve)
            {
                Vector3 forward = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                Vector3 right = Quaternion.Euler(0, rot, 0) * Vector3.right;

                var t = Instantiate(prefab, pos + forward * -5f + Vector3.up * elevationOffset, Quaternion.Euler(0, rot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                pos += forward * 40f + right * 20f;
            }
            else
            {
                // Default instantiation for generic tile types
                var t = Instantiate(prefab, pos + Vector3.up * elevationOffset + Quaternion.Euler(0, rot, 0) * Vector3.forward * splideCornerLargeZOffset, Quaternion.Euler(0, thisRot, 0), mapParent).transform;
                spawnedTiles.Add(t);

                // Rotate map builder if current tile is a corner type
                if (logicalMap[i] == TileKind.roundCornerA
                    || logicalMap[i] == TileKind.SquareCornerA
                    || logicalMap[i] == TileKind.SkewCorner
                    || logicalMap[i] == TileKind.RoundCornerB)
                {
                    rot += 90f;
                }

                Vector3 moveDir = Quaternion.Euler(0, rot, 0) * Vector3.forward;
                pos += moveDir * tileLength;
            }
        }
    }

    /// <summary>
    /// The prefab assigned for a tile kind.
    /// </summary>
    /// <param name="kind">The tile kind.</param>
    /// <returns>The prefab, or null if none is assigned.</returns>
    private GameObject GetPrefab(TileKind kind)
    {
        switch (kind)
        {
            case TileKind.Start: return startFab;
            case TileKind.Straight: return straightFab;
            case TileKind.Castle: return castleFab;
            case TileKind.End: return endFab;
            case TileKind.roundCornerA: return roundCornerAFab;
            case TileKind.BumpDownWalls: return bumpDownWallsFab;
            case TileKind.SplineDefaultStraightBumpUp: return splineDefaultStraightBumpUpFab;
            case TileKind.Ramp: return rampFab;
            case TileKind.RampLarge: return rampLargeFab;
            case TileKind.RampMedium: return rampMediumFab;
            case TileKind.RampLow: return rampLowFab;
            case TileKind.RoundLargeCorner: return roundLargeCornerFab;
            case TileKind.SplideDefaultCornerLarge: return splideDefaultCornerLargeFab;
            case TileKind.SplineDefaultCornerLargeRamp: return splineDefaultCornerLargeRampFab;
            case TileKind.SplineDefaultCornerSmall: return splineDefaultCornerSmallFab;
            case TileKind.SplineDefaultCornerSmallRamp: return splineDefaultCornerSmallRampFab;
            case TileKind.SplineDefaultStraightHillCompleteHalf: return splineDefaultStraightHillCompleteHalfFab;
            case TileKind.SplineDefaultStraightHillComplete: return splineDefaultStraightHillCompleteFab;
            case TileKind.SplineDefaultCurve: return splineDefaultCurveFab;
            case TileKind.BumpWalls: return bumpWallsFab;
            case TileKind.NarrowSquare: return narrowSquareFab;
            case TileKind.Crest: return crestFab;
            case TileKind.HillRound: return hillRoundFab;
            case TileKind.HillSquare: return hillSquareFab;
            case TileKind.NarrowBlock: return narrowBlockFab;
            case TileKind.Gap: return gapFab;
            case TileKind.NarrowRound: return narrowRoundFab;
            case TileKind.ObstacleBlock: return obstacleBlockFab;
            case TileKind.RampSharp: return rampSharpFab;
            case TileKind.RampSquare: return rampSquareFab;
            case TileKind.Side: return sideFab;
            case TileKind.Split: return splitFab;
            case TileKind.SplitStart: return splitStartFab;
            case TileKind.SplitWallsToOpen: return splitWallsToOpenFab;
            case TileKind.TunnelDouble: return tunnelDoubleFab;
            case TileKind.TunnelNarrow: return tunnelNarrowFab;
            case TileKind.TunnelWide: return tunnelWideFab;
            case TileKind.WallLeft: return wallLeftFab;
            case TileKind.WallRight: return wallRightFab;
            case TileKind.WallsToOpen: return wallsToOpenFab;
            case TileKind.Windmill: return windmillFab;
            case TileKind.SquareCornerA: return squareCornerAFab;
            case TileKind.SkewCorner: return skewCornerFab;
            case TileKind.RoundCornerB: return roundCornerBFab;
            case TileKind.SplineDefaultStraightBumpDown: return splineDefaultStraightBumpDownFab;
            case TileKind.SplineDefaultStraight: return splineDefaultStraightFab;
            case TileKind.RampSide: return rampSideFab;
            case TileKind.RampHigh: return rampHighFab;
            case TileKind.SkewLargeCorner: return skewLargeCornerFab;
            case TileKind.RampLargeSide: return rampLargeSideFab;
        }
        return null;
    }
}
