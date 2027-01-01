using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// Every graybox dimension in one place, in metres. Retune here after Gamma's weapon
    /// reach values and Engy's controller speeds arrive; the builder reads only this table.
    /// Defaults assume a ~1.8 m paladin. Create an asset via
    /// Assets &gt; Create &gt; Dark Paladin &gt; Temple Layout to keep tuned copies.
    /// </summary>
    [CreateAssetMenu(fileName = "TempleLayout", menuName = "Dark Paladin/Temple Layout")]
    public class TempleLayout : ScriptableObject
    {
        /// <summary>Layer for every walkable surface. Must be added in Project Settings &gt; Tags and Layers. NavMesh baking can collect only this layer.</summary>
        public const string WalkableLayerName = "Walkable";

        [Header("Combat reach (Gamma starting numbers, metres) - used to sanity-check room sizes")]
        public float swordReach = 2.2f;
        public float swordLungeReach = 2.8f;
        public float axeReach = 2.6f;
        public float axeSweepDegrees = 150f;
        public float bowEffectiveRange = 35f;
        public float bowMaxRange = 60f;
        public float dodgeDistance = 3f;
        [Tooltip("Minimum side length of a melee arena for 3-4 enemies.")]
        public float minMeleeArenaSize = 12f;
        [Tooltip("Minimum side length for the larger courtyard / hall arenas.")]
        public float minLargeArenaSize = 18f;
        [Tooltip("Archer ledge sightlines should fall in this band, inside the effective bow range.")]
        public float minArcherSightline = 15f;
        public float maxArcherSightline = 30f;

        [Header("Scale")]
        public float paladinHeight = 1.8f;
        public float wallThickness = 1f;
        public float floorThickness = 1f;
        [Tooltip("Main doorway width. Must clear the largest bound weapon swing and a dodge (~3 m).")]
        public float doorWidth = 4f;
        public float doorHeight = 5f;
        public float corridorWidth = 6f;
        public float corridorLength = 10f;
        public float corridorHeight = 6f;

        [Header("Cover, ledges, chokepoints")]
        [Tooltip("Waist-high cover the paladin can shoot over / be shot over.")]
        public float lowCoverHeight = 1.1f;
        public float lowCoverSize = 2.5f;
        public float pillarRadius = 0.9f;
        [Tooltip("Archer ledge height above the arena floor.")]
        public float ledgeHeight = 4f;
        public float ledgeDepth = 4f;
        [Tooltip("Gap left open at a chokepoint.")]
        public float chokeGapWidth = 3.5f;

        [Header("Side rooms")]
        public float sideRoomWidth = 12f;
        public float sideRoomLength = 14f;
        public float sideRoomHeight = 6f;
        public float sideRoomDoorWidth = 3f;

        [Header("Descent stairs between sections")]
        public int stairSteps = 8;
        public float stairDrop = 3f;

        [Header("Command (black-screen start)")]
        public float commandWidth = 10f;
        public float commandLength = 10f;
        public float commandHeight = 5f;
        public float commandTargetMinutes = 2f;

        [Header("Outer Gate & Courtyard")]
        public float outerGateWidth = 14f;
        public float outerGateLength = 16f;
        public float outerGateHeight = 10f;
        public float courtyardWidth = 24f;
        public float courtyardLength = 32f;
        public float courtyardWallHeight = 12f;
        public float outerTargetMinutes = 6f;

        [Header("Hall of Worship")]
        public float hallWidth = 24f;
        public float hallLength = 36f;
        public float hallHeight = 16f;
        public float hallTargetMinutes = 7f;

        [Header("Crypts")]
        public float trapCorridorWidth = 6f;
        public float trapCorridorLength = 32f;
        public float trapCorridorHeight = 4.5f;
        public float brazierRoomWidth = 24f;
        public float brazierRoomLength = 24f;
        public float brazierRoomHeight = 8f;
        public float cryptPrisonWidth = 18f;
        public float cryptPrisonLength = 16f;
        public float cryptPrisonHeight = 6f;
        public float midBossWidth = 20f;
        public float midBossLength = 20f;
        public float midBossHeight = 12f;
        public float cryptsTargetMinutes = 7f;

        [Header("Reserved gap for the later Lower Sanctum extension")]
        public float lowerSanctumGapLength = 30f;
        public float lowerSanctumGapWidth = 10f;

        [Header("Inner Sanctum")]
        public float innerWidth = 24f;
        public float innerLength = 32f;
        public float innerHeight = 20f;
        public float innerTargetMinutes = 8f;

        /// <summary>Default table (same values as a fresh asset).</summary>
        public static TempleLayout CreateDefault()
        {
            return CreateInstance<TempleLayout>();
        }
    }
}
