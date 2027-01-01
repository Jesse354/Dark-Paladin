using System.Collections.Generic;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// Script-driven graybox of the linear temple descent, built from primitives
    /// (cubes and cylinders) with grey placeholder materials only.
    /// Runs in play mode (buildOnStart) or from the component context menu "Build Blockout".
    /// Editor-independent: no UnityEditor references.
    ///
    /// Order: Command -&gt; Outer Gate &amp; Courtyard -&gt; Hall of Worship -&gt; Crypts -&gt;
    /// [reserved Lower Sanctum gap] -&gt; Inner Sanctum. The path runs along +Z and steps
    /// down between sections.
    /// </summary>
    [AddComponentMenu("Dark Paladin/Level/Temple Blockout Builder")]
    public class TempleBlockoutBuilder : MonoBehaviour
    {
        public const string RootName = "TempleBlockout_Graybox";

        [SerializeField, Tooltip("Optional tuned layout asset. Empty = default table.")]
        TempleLayout layout;
        [SerializeField] bool buildOnStart = true;
        [SerializeField, Tooltip("Also create a CheckpointManager if the scene has none.")]
        bool ensureCheckpointManager = true;
        [SerializeField, Tooltip("Placeholder capsule player (Health + PlayerMarker) for walking the graybox before the real paladin exists.")]
        bool createPlaceholderPlayer = true;

        public TempleLayout Layout { get { return layout; } set { layout = value; } }

        /// <summary>Names of everything built, for tests and review.</summary>
        public readonly List<string> BuiltNames = new List<string>();

        Material greyFloor, greyWall, greyCover, greyAccent, greyDoor;
        Transform root;
        float z;       // next free Z (south edge of the next piece)
        float floorY;  // current floor height
        int walkableLayer;

        void Start()
        {
            if (buildOnStart) Build();
        }

        [ContextMenu("Build Blockout")]
        public void Build()
        {
            TempleLayout L = layout != null ? layout : TempleLayout.CreateDefault();
            ClearExisting();
            walkableLayer = LayerMask.NameToLayer(TempleLayout.WalkableLayerName);
            if (walkableLayer == -1)
            {
                Debug.LogWarning("Layer '" + TempleLayout.WalkableLayerName + "' is not defined. Walkable surfaces use the Default layer. Add it in Project Settings > Tags and Layers.");
                walkableLayer = 0; // Default
            }
            CreateMaterials();
            BuiltNames.Clear();

            GameObject rootGo = new GameObject(RootName);
            root = rootGo.transform;
            root.SetParent(transform, false);

            if (ensureCheckpointManager && CheckpointManager.Instance == null)
            {
                GameObject m = new GameObject("CheckpointManager");
                m.transform.SetParent(root, false);
                m.AddComponent<CheckpointManager>();
            }

            z = 0f;
            floorY = 0f;

            BuildCommand(L);
            BuildOuterGateAndCourtyard(L);
            BuildHallOfWorship(L);
            BuildCrypts(L);
            BuildLowerSanctumGap(L);
            BuildInnerSanctum(L);

            PlayerSpawnPoint spawn = FindSpawnInRoot();
            Transform existingPlayer = PlayerSpawnPoint.FindExistingPlayer();
            CheckpointManager mgr = CheckpointManager.Instance;
            if (existingPlayer == null && mgr != null && mgr.Player != null && !PlayerSpawnPoint.IsRetiring(mgr.Player))
                existingPlayer = mgr.Player;

            if (existingPlayer != null)
            {
                // An existing player (e.g. Engy's controller) is used as is; never spawn a second one.
                if (mgr != null)
                {
                    if (mgr.Player == null || PlayerSpawnPoint.IsRetiring(mgr.Player)) mgr.SetPlayer(existingPlayer);
                    mgr.PlacePlayerAtInitialSpawn();
                }
                else if (spawn != null)
                {
                    existingPlayer.SetPositionAndRotation(spawn.transform.position, spawn.transform.rotation);
                }
            }
            else if (createPlaceholderPlayer && spawn != null)
            {
                BuildPlaceholderPlayer(L, spawn);
            }
        }

        PlayerSpawnPoint FindSpawnInRoot()
        {
            foreach (PlayerSpawnPoint p in root.gameObject.GetComponentsInChildren<PlayerSpawnPoint>(true)) return p;
            return null;
        }

        [ContextMenu("Clear Blockout")]
        public void ClearExisting()
        {
            Transform existing = transform.Find(RootName);
            if (existing != null)
            {
                // Destroy is deferred until the end of the frame; ignore the old blockout meanwhile.
                PlayerSpawnPoint.Retire(existing.gameObject);
                existing.SetParent(null);
                Destroy(existing.gameObject);
            }
        }

        // ---------------- sections ----------------

        Vector3 BuildCommand(TempleLayout L)
        {
            Transform s = Section("Section_00_Command");
            float cz = z + L.commandLength * 0.5f;
            Room(s, "Command_Room", 0f, cz, floorY, L.commandWidth, L.commandLength, L.commandHeight, L,
                 false, true, 0f, 0f);
            Vector3 spot = new Vector3(0f, floorY, cz);
            GameObject start = Marker(s, "StartSpot_Command_BlackScreen", spot, MarkerKind.StartSpot, Vector3.one);
            start.transform.rotation = transform.rotation;
            // Keep exactly one initial spawn point in the scene.
            foreach (PlayerSpawnPoint other in FindObjectsByType<PlayerSpawnPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (other != null && !PlayerSpawnPoint.IsRetiring(other.transform)) Destroy(other);
            start.AddComponent<PlayerSpawnPoint>();
            CheckpointAt(s, "CP_Command", new Vector3(0f, floorY, z + 2f), L);
            z += L.commandLength;
            Corridor(s, "Corridor_Command_to_OuterGate", L);
            return spot;
        }

        void BuildOuterGateAndCourtyard(TempleLayout L)
        {
            Transform s = Section("Section_01_OuterGate_Courtyard");
            Stairs(s, "Stairs_Down_to_OuterGate", L);

            // Outer gate
            float gz = z + L.outerGateLength * 0.5f;
            Room(s, "OuterGate", 0f, gz, floorY, L.outerGateWidth, L.outerGateLength, L.outerGateHeight, L, true, true, 0f, 0f);
            CheckpointAt(s, "CP_OuterGate_SectionStart", new Vector3(0f, floorY, z + 2.5f), L);
            Box(s, "OuterGate_GateDoor_Placeholder", new Vector3(0f, floorY + L.doorHeight * 0.5f, z + 0.3f),
                new Vector3(L.doorWidth, L.doorHeight, 0.4f), greyDoor);
            PatrolRoute gateRoute = Route(s, "PatrolRoute_OuterGate", true, new Vector3[] {
                new Vector3(-3f, floorY, gz - 2f), new Vector3(3f, floorY, gz + 4f) });
            SpawnZone(s, "SpawnZone_OuterGate_Swordsmen", new Vector3(0f, floorY, gz + 2f), new Vector3(6f, 0.2f, 5f), gateRoute);
            z += L.outerGateLength;

            Corridor(s, "Corridor_OuterGate_to_Courtyard", L);

            // Courtyard arena
            float cy = z + L.courtyardLength * 0.5f;
            float hw = L.courtyardWidth * 0.5f;
            Room(s, "Courtyard_Arena", 0f, cy, floorY, L.courtyardWidth, L.courtyardLength, L.courtyardWallHeight, L,
                 true, true, L.sideRoomDoorWidth, 0f);

            // Cover: broken masonry blocks and pillars
            LowCover(s, "Courtyard_Cover_Low_01", new Vector3(-0.3f * L.courtyardWidth, floorY, cy - 0.22f * L.courtyardLength), L);
            LowCover(s, "Courtyard_Cover_Low_02", new Vector3(0.32f * L.courtyardWidth, floorY, cy - 0.1f * L.courtyardLength), L);
            LowCover(s, "Courtyard_Cover_Low_03", new Vector3(-0.15f * L.courtyardWidth, floorY, cy + 0.2f * L.courtyardLength), L);
            Pillar(s, "Courtyard_Pillar_Cover_01", new Vector3(-0.28f * L.courtyardWidth, floorY, cy + 0.04f * L.courtyardLength), L.courtyardWallHeight, L);
            Pillar(s, "Courtyard_Pillar_Cover_02", new Vector3(0.28f * L.courtyardWidth, floorY, cy + 0.1f * L.courtyardLength), L.courtyardWallHeight, L);
            Pillar(s, "Courtyard_Pillar_Cover_03", new Vector3(0f, floorY, cy - 2f), L.courtyardWallHeight, L);

            // Archer high ground: ledges along both side walls, reached by steps
            Ledge(s, "Courtyard_ArcherLedge_West", new Vector3(-hw + L.ledgeDepth * 0.5f, floorY, cy + 0.15f * L.courtyardLength), L.ledgeDepth, 0.3f * L.courtyardLength, L, +1);
            Ledge(s, "Courtyard_ArcherLedge_East", new Vector3(hw - L.ledgeDepth * 0.5f, floorY, cy - 0.18f * L.courtyardLength), L.ledgeDepth, 0.25f * L.courtyardLength, L, -1);

            // Chokepoint before the exit
            Chokepoint(s, "Courtyard_Chokepoint_Exit", cy + L.courtyardLength * 0.5f - 6f, L.courtyardWidth, L.courtyardWallHeight, L);

            // Optional side room on the west side
            SideRoom(s, "Courtyard_SideRoom_Optional", -1, cy, L.courtyardWidth, L);

            Encounter(s, "Encounter_Courtyard", "courtyard.arena", new Vector3(0f, floorY + 3f, cy), new Vector3(L.courtyardWidth, 6f, L.courtyardLength), false);

            PatrolRoute ground = Route(s, "PatrolRoute_Courtyard_Ground", true, new Vector3[] {
                new Vector3(-0.25f * L.courtyardWidth, floorY, cy - 0.3f * L.courtyardLength),
                new Vector3(0.25f * L.courtyardWidth, floorY, cy),
                new Vector3(-0.08f * L.courtyardWidth, floorY, cy + 0.3f * L.courtyardLength) });
            PatrolRoute westRoute = Route(s, "PatrolRoute_Courtyard_Archer_WestLedge", false, new Vector3[] {
                new Vector3(-hw + L.ledgeDepth * 0.5f, floorY + L.ledgeHeight, cy + 0.05f * L.courtyardLength),
                new Vector3(-hw + L.ledgeDepth * 0.5f, floorY + L.ledgeHeight, cy + 0.27f * L.courtyardLength) });
            PatrolRoute eastRoute = Route(s, "PatrolRoute_Courtyard_Archer_EastLedge", false, new Vector3[] {
                new Vector3(hw - L.ledgeDepth * 0.5f, floorY + L.ledgeHeight, cy - 0.28f * L.courtyardLength),
                new Vector3(hw - L.ledgeDepth * 0.5f, floorY + L.ledgeHeight, cy - 0.08f * L.courtyardLength) });
            SpawnZone(s, "SpawnZone_Courtyard_Swordsmen", new Vector3(0f, floorY, cy - 4f), new Vector3(10f, 0.2f, 8f), ground);
            SpawnZone(s, "SpawnZone_Courtyard_Archers_WestLedge", new Vector3(-hw + L.ledgeDepth * 0.5f, floorY + L.ledgeHeight, cy + 0.15f * L.courtyardLength), new Vector3(L.ledgeDepth, 0.2f, 0.3f * L.courtyardLength), westRoute);
            SpawnZone(s, "SpawnZone_Courtyard_Archers_EastLedge", new Vector3(hw - L.ledgeDepth * 0.5f, floorY + L.ledgeHeight, cy - 0.18f * L.courtyardLength), new Vector3(L.ledgeDepth, 0.2f, 0.25f * L.courtyardLength), eastRoute);

            z += L.courtyardLength;
            Corridor(s, "Corridor_Courtyard_to_Hall", L);
        }

        void BuildHallOfWorship(TempleLayout L)
        {
            Transform s = Section("Section_02_HallOfWorship");
            Stairs(s, "Stairs_Down_to_Hall", L);

            float hz = z + L.hallLength * 0.5f;
            float hw = L.hallWidth * 0.5f;
            Room(s, "HallOfWorship_Arena", 0f, hz, floorY, L.hallWidth, L.hallLength, L.hallHeight, L, true, true, 0f, L.sideRoomDoorWidth);
            CheckpointAt(s, "CP_Hall_SectionStart", new Vector3(0f, floorY, z + 2.5f), L);

            // Colonnade: two rows of pillars (cover + sightline breaks)
            for (int i = 0; i < 4; i++)
            {
                float pz = z + 10f + i * (L.hallLength - 20f) / 3f;
                Pillar(s, "Hall_Pillar_West_" + (i + 1), new Vector3(-hw * 0.45f, floorY, pz), L.hallHeight, L);
                Pillar(s, "Hall_Pillar_East_" + (i + 1), new Vector3(hw * 0.45f, floorY, pz), L.hallHeight, L);
            }
            LowCover(s, "Hall_Cover_Pews_01", new Vector3(-3f, floorY, hz - 8f), L);
            LowCover(s, "Hall_Cover_Pews_02", new Vector3(3f, floorY, hz + 2f), L);

            // Raised altar platform at the north end with archer ledge above on the east wall
            Walkable(Box(s, "Hall_Altar_Platform", new Vector3(0f, floorY + 0.6f, z + L.hallLength - 6f), new Vector3(10f, 1.2f, 6f), greyAccent));
            Ledge(s, "Hall_ArcherLedge_East", new Vector3(hw - L.ledgeDepth * 0.5f, floorY, hz + 0.12f * L.hallLength), L.ledgeDepth, 0.3f * L.hallLength, L, -1);
            Ledge(s, "Hall_ArcherLedge_West", new Vector3(-hw + L.ledgeDepth * 0.5f, floorY, hz - 0.2f * L.hallLength), L.ledgeDepth, 0.25f * L.hallLength, L, +1);

            Chokepoint(s, "Hall_Chokepoint_Entrance", z + 5f, L.hallWidth, L.hallHeight, L);

            // First prisoner choice, west side alcove
            Prisoner(s, "Prisoner_Hall_01", new Vector3(-hw + 2.5f, floorY, hz + 0.3f * L.hallLength), L);

            SideRoom(s, "Hall_SideRoom_Optional", +1, hz, L.hallWidth, L);

            Encounter(s, "Encounter_Hall", "hall.arena", new Vector3(0f, floorY + 3f, hz), new Vector3(L.hallWidth, 6f, L.hallLength), false);
            Door(s, "Door_Hall_Exit", new Vector3(0f, floorY, z + L.hallLength), L.doorWidth, L.doorHeight, false);

            PatrolRoute hallRoute = Route(s, "PatrolRoute_Hall_Ground", true, new Vector3[] {
                new Vector3(-0.2f * L.hallWidth, floorY, hz - 0.25f * L.hallLength),
                new Vector3(0.2f * L.hallWidth, floorY, hz + 0.05f * L.hallLength),
                new Vector3(0f, floorY, hz + 0.3f * L.hallLength) });
            PatrolRoute hallArchers = Route(s, "PatrolRoute_Hall_Archer_EastLedge", false, new Vector3[] {
                new Vector3(hw - L.ledgeDepth * 0.5f, floorY + L.ledgeHeight, hz),
                new Vector3(hw - L.ledgeDepth * 0.5f, floorY + L.ledgeHeight, hz + 0.24f * L.hallLength) });
            SpawnZone(s, "SpawnZone_Hall_ShieldCultists", new Vector3(0f, floorY, hz), new Vector3(8f, 0.2f, 8f), hallRoute);
            SpawnZone(s, "SpawnZone_Hall_Archers_EastLedge", new Vector3(hw - L.ledgeDepth * 0.5f, floorY + L.ledgeHeight, hz + 0.12f * L.hallLength), new Vector3(L.ledgeDepth, 0.2f, 0.3f * L.hallLength), hallArchers);
            SpawnZone(s, "SpawnZone_Hall_Swordsmen_Altar", new Vector3(0f, floorY + 1.2f, z + L.hallLength - 6f), new Vector3(8f, 0.2f, 4f), hallRoute);

            z += L.hallLength;
            Corridor(s, "Corridor_Hall_to_Crypts", L);
        }

        void BuildCrypts(TempleLayout L)
        {
            Transform s = Section("Section_03_Crypts");
            Stairs(s, "Stairs_Down_to_Crypts", L);

            // Trap corridor
            float tz = z + L.trapCorridorLength * 0.5f;
            Room(s, "Crypts_TrapCorridor", 0f, tz, floorY, L.trapCorridorWidth, L.trapCorridorLength, L.trapCorridorHeight, L, true, true, 0f, 0f);
            CheckpointAt(s, "CP_Crypts_SectionStart", new Vector3(0f, floorY, z + 2f), L);
            for (int i = 0; i < 4; i++)
            {
                float pz = z + 7f + i * 6f;
                float side = (i % 2 == 0) ? -1f : 1f;
                GameObject trap = Box(s, "TrapPlaceholder_Crypts_" + (i + 1), new Vector3(0f, floorY + 0.05f, pz),
                    new Vector3(L.trapCorridorWidth - 1f, 0.1f, 2f), greyAccent);
                MarkerGizmo mg = trap.AddComponent<MarkerGizmo>();
                mg.kind = MarkerKind.TrapPlaceholder;
                mg.size = new Vector3(L.trapCorridorWidth - 1f, 0.1f, 2f);
                Marker(s, "TrapPlaceholder_Crypts_" + (i + 1) + "_Emitter", new Vector3(side * (L.trapCorridorWidth * 0.5f - 0.2f), floorY + 1.2f, pz),
                    MarkerKind.TrapPlaceholder, new Vector3(0.4f, 0.4f, 2f));
            }
            z += L.trapCorridorLength;
            Corridor(s, "Corridor_Trap_to_BrazierRoom", L, 4f);

            // Brazier puzzle room
            float bz = z + L.brazierRoomLength * 0.5f;
            Room(s, "Crypts_BrazierPuzzleRoom_Placeholder", 0f, bz, floorY, L.brazierRoomWidth, L.brazierRoomLength, L.brazierRoomHeight, L,
                 true, true, 0f, L.sideRoomDoorWidth);
            float bo = 6f;
            Brazier(s, "BrazierPlaceholder_01", new Vector3(-bo, floorY, bz - bo));
            Brazier(s, "BrazierPlaceholder_02", new Vector3(bo, floorY, bz - bo));
            Brazier(s, "BrazierPlaceholder_03", new Vector3(-bo, floorY, bz + bo));
            Brazier(s, "BrazierPlaceholder_04", new Vector3(bo, floorY, bz + bo));
            SideRoom(s, "Crypts_SideRoom_Optional", +1, bz, L.brazierRoomWidth, L);
            Door(s, "Door_BrazierPuzzle_Exit", new Vector3(0f, floorY, z + L.brazierRoomLength), L.doorWidth, L.doorHeight, false);
            z += L.brazierRoomLength;
            Corridor(s, "Corridor_BrazierRoom_to_Prison", L, 4f);

            // Second prisoner choice
            float pz2 = z + L.cryptPrisonLength * 0.5f;
            Room(s, "Crypts_PrisonRoom", 0f, pz2, floorY, L.cryptPrisonWidth, L.cryptPrisonLength, L.cryptPrisonHeight, L, true, true, 0f, 0f);
            Prisoner(s, "Prisoner_Crypts_02", new Vector3(0f, floorY, pz2 + 3f), L);
            PatrolRoute prisonRoute = Route(s, "PatrolRoute_Crypts_Prison", true, new Vector3[] {
                new Vector3(-4f, floorY, pz2 - 2f), new Vector3(4f, floorY, pz2 - 2f),
                new Vector3(4f, floorY, pz2 + 3f), new Vector3(-4f, floorY, pz2 + 3f) });
            SpawnZone(s, "SpawnZone_Crypts_Prison_Guards", new Vector3(0f, floorY, pz2 - 3f), new Vector3(8f, 0.2f, 4f), prisonRoute);
            z += L.cryptPrisonLength;
            Corridor(s, "Corridor_Prison_to_MidBoss", L, 6f);

            // Checkpoint before mid-boss, in the corridor just built
            CheckpointAt(s, "CP_BeforeMidBoss", new Vector3(0f, floorY, z - 3f), L);

            // Mid-boss arena
            float mz = z + L.midBossLength * 0.5f;
            float mw = L.midBossWidth * 0.5f;
            Room(s, "Crypts_MidBoss_Arena", 0f, mz, floorY, L.midBossWidth, L.midBossLength, L.midBossHeight, L, true, true, 0f, 0f);
            Pillar(s, "MidBoss_Pillar_Cover_01", new Vector3(-mw * 0.5f, floorY, mz - mw * 0.4f), L.midBossHeight, L);
            Pillar(s, "MidBoss_Pillar_Cover_02", new Vector3(mw * 0.5f, floorY, mz - mw * 0.4f), L.midBossHeight, L);
            Pillar(s, "MidBoss_Pillar_Cover_03", new Vector3(-mw * 0.5f, floorY, mz + mw * 0.4f), L.midBossHeight, L);
            Pillar(s, "MidBoss_Pillar_Cover_04", new Vector3(mw * 0.5f, floorY, mz + mw * 0.4f), L.midBossHeight, L);
            EncounterZone enc = Encounter(s, "Encounter_MidBoss", "crypts.mid_boss", new Vector3(0f, floorY + 3f, mz), new Vector3(L.midBossWidth, 6f, L.midBossLength), false);
            TempleDoor exit = Door(s, "Door_MidBoss_Exit", new Vector3(0f, floorY, z + L.midBossLength), L.doorWidth, L.doorHeight, false);
            enc.SetLockDoors(exit != null ? new TempleDoor[] { exit } : new TempleDoor[0]);
            PatrolRoute midRoute = Route(s, "PatrolRoute_MidBoss", true, new Vector3[] {
                new Vector3(-0.25f * L.midBossWidth, floorY, mz), new Vector3(0.25f * L.midBossWidth, floorY, mz) });
            SpawnZone(s, "SpawnZone_MidBoss_TempleWarden", new Vector3(0f, floorY, mz + 0.2f * L.midBossLength), new Vector3(6f, 0.2f, 6f), midRoute);
            z += L.midBossLength;
        }

        void BuildLowerSanctumGap(TempleLayout L)
        {
            Transform s = Section("Section_04_Reserved_LowerSanctum");
            // A plain connecting passage with a marked anchor on its west wall where the
            // Lower Sanctum extension can branch off later without rebuilding the core path.
            float len = L.lowerSanctumGapLength;
            float gz = z + len * 0.5f;
            Room(s, "Reserved_LowerSanctum_Passage", 0f, gz, floorY, L.lowerSanctumGapWidth, len, L.corridorHeight + 2f, L, true, true, L.doorWidth, 0f);
            Marker(s, "Anchor_LowerSanctum_Extension", new Vector3(-L.lowerSanctumGapWidth * 0.5f, floorY, gz), MarkerKind.Anchor,
                   new Vector3(L.doorWidth, 4f, 0.5f));
            // Sealed placeholder slab on the west wall at the anchor.
            Box(s, "Reserved_LowerSanctum_SealedDoor", new Vector3(-L.lowerSanctumGapWidth * 0.5f + 0.1f, floorY + L.doorHeight * 0.5f, gz),
                new Vector3(0.3f, L.doorHeight, L.doorWidth), greyAccent);
            z += len;
        }

        void BuildInnerSanctum(TempleLayout L)
        {
            Transform s = Section("Section_05_InnerSanctum");
            Stairs(s, "Stairs_Down_to_InnerSanctum", L);

            float iz = z + L.innerLength * 0.5f;
            float iw = L.innerWidth * 0.5f;
            Room(s, "InnerSanctum_PriestArena", 0f, iz, floorY, L.innerWidth, L.innerLength, L.innerHeight, L, true, false, L.sideRoomDoorWidth, 0f);
            CheckpointAt(s, "CP_InnerSanctum_SectionStart_BeforePriest", new Vector3(0f, floorY, z + 3f), L);

            // Colonnade around the arena edges as cover
            for (int i = 0; i < 3; i++)
            {
                float pz = z + 0.3f * L.innerLength + i * (0.4f * L.innerLength) / 2f;
                Pillar(s, "Inner_Pillar_West_" + (i + 1), new Vector3(-iw * 0.6f, floorY, pz), L.innerHeight, L);
                Pillar(s, "Inner_Pillar_East_" + (i + 1), new Vector3(iw * 0.6f, floorY, pz), L.innerHeight, L);
            }
            // Dais for the priest at the north end
            Walkable(Box(s, "Inner_Priest_Dais", new Vector3(0f, floorY + 0.75f, z + L.innerLength - 6f), new Vector3(12f, 1.5f, 7f), greyAccent));
            Marker(s, "Anchor_Ending_PriestFatalBlow", new Vector3(0f, floorY + 1.5f, z + L.innerLength - 11f), MarkerKind.Anchor, new Vector3(2f, 4f, 0.5f));

            SideRoom(s, "Inner_SideRoom_Optional", -1, iz, L.innerWidth, L);

            Encounter(s, "Encounter_DarkPriest_ScriptedDefeatZone", "inner-sanctum.priest", new Vector3(0f, floorY + 3f, iz), new Vector3(L.innerWidth, 6f, L.innerLength), true);
            SpawnZone(s, "SpawnZone_InnerSanctum_DarkPriest", new Vector3(0f, floorY + 1.5f, z + L.innerLength - 6f), new Vector3(6f, 0.2f, 4f), null);
            PatrolRoute priestRoute = Route(s, "PatrolRoute_InnerSanctum_Priest", true, new Vector3[] {
                new Vector3(-0.25f * L.innerWidth, floorY, iz + 0.2f * L.innerLength),
                new Vector3(0.25f * L.innerWidth, floorY, iz + 0.2f * L.innerLength),
                new Vector3(0f, floorY, iz) });
            SpawnZone(s, "SpawnZone_InnerSanctum_Summons", new Vector3(0f, floorY, iz), new Vector3(12f, 0.2f, 10f), priestRoute);
            z += L.innerLength;
        }

        // ---------------- pieces ----------------

        Transform Section(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(root, false);
            BuiltNames.Add(name);
            return go.transform;
        }

        /// <summary>Axis-aligned room: floor plus four walls. South/north walls get a doorway gap when requested.
        /// westDoorWidth / eastDoorWidth &gt; 0 cuts a centred gap in that side wall (side rooms, extension anchor).</summary>
        void Room(Transform parent, string name, float cx, float cz, float fy, float w, float l, float h, TempleLayout L,
                  bool southDoor, bool northDoor, float westDoorWidth, float eastDoorWidth)
        {
            Transform r = Child(parent, name);
            float t = L.wallThickness;
            Walkable(Box(r, name + "_Floor", new Vector3(cx, fy - L.floorThickness * 0.5f, cz), new Vector3(w + 2f * t, L.floorThickness, l + 2f * t), greyFloor));
            WallWithGap(r, name + "_Wall_South", true, cx, cz - l * 0.5f - t * 0.5f, w + 2f * t, fy, h, t, southDoor ? L.doorWidth : 0f, L);
            WallWithGap(r, name + "_Wall_North", true, cx, cz + l * 0.5f + t * 0.5f, w + 2f * t, fy, h, t, northDoor ? L.doorWidth : 0f, L);
            WallWithGap(r, name + "_Wall_West", false, cx - w * 0.5f - t * 0.5f, cz, l, fy, h, t, westDoorWidth, L);
            WallWithGap(r, name + "_Wall_East", false, cx + w * 0.5f + t * 0.5f, cz, l, fy, h, t, eastDoorWidth, L);
        }

        /// <summary>Wall running along X (alongX) or Z, centred at (cx, cz), with an optional centred gap and lintel above it.</summary>
        void WallWithGap(Transform parent, string name, bool alongX, float cx, float cz, float length, float fy, float h, float t, float gap, TempleLayout L)
        {
            if (gap <= 0f || gap >= length)
            {
                Vector3 size = alongX ? new Vector3(length, h, t) : new Vector3(t, h, length);
                Box(parent, name, new Vector3(cx, fy + h * 0.5f, cz), size, greyWall);
                return;
            }
            float seg = (length - gap) * 0.5f;
            for (int i = -1; i <= 1; i += 2)
            {
                float off = i * (gap * 0.5f + seg * 0.5f);
                Vector3 pos = alongX ? new Vector3(cx + off, fy + h * 0.5f, cz) : new Vector3(cx, fy + h * 0.5f, cz + off);
                Vector3 size = alongX ? new Vector3(seg, h, t) : new Vector3(t, h, seg);
                Box(parent, name + (i < 0 ? "_A" : "_B"), pos, size, greyWall);
            }
            if (h > L.doorHeight)
            {
                float lh = h - L.doorHeight;
                Vector3 pos = new Vector3(cx, fy + L.doorHeight + lh * 0.5f, cz);
                Vector3 size = alongX ? new Vector3(gap, lh, t) : new Vector3(t, lh, gap);
                Box(parent, name + "_Lintel", pos, size, greyWall);
            }
        }

        void Corridor(Transform parent, string name, TempleLayout L) { Corridor(parent, name, L, L.corridorLength); }

        void Corridor(Transform parent, string name, TempleLayout L, float length)
        {
            float cz = z + length * 0.5f;
            Transform c = Child(parent, name);
            float t = L.wallThickness;
            float w = L.corridorWidth;
            Walkable(Box(c, name + "_Floor", new Vector3(0f, floorY - L.floorThickness * 0.5f, cz), new Vector3(w + 2f * t, L.floorThickness, length), greyFloor));
            Box(c, name + "_Wall_West", new Vector3(-w * 0.5f - t * 0.5f, floorY + L.corridorHeight * 0.5f, cz), new Vector3(t, L.corridorHeight, length), greyWall);
            Box(c, name + "_Wall_East", new Vector3(w * 0.5f + t * 0.5f, floorY + L.corridorHeight * 0.5f, cz), new Vector3(t, L.corridorHeight, length), greyWall);
            z += length;
        }

        /// <summary>Straight staircase descending along +Z.</summary>
        void Stairs(Transform parent, string name, TempleLayout L)
        {
            int n = Mathf.Max(1, L.stairSteps);
            float length = L.corridorLength;
            float stepLen = length / n;
            float drop = L.stairDrop / n;
            Transform st = Child(parent, name);
            float w = L.corridorWidth;
            float t = L.wallThickness;
            for (int i = 0; i < n; i++)
            {
                float top = floorY - drop * (i + 1);
                float bottom = floorY - L.stairDrop - L.floorThickness;
                float hgt = top - bottom;
                float cz = z + stepLen * (i + 0.5f);
                Walkable(Box(st, name + "_Step_" + (i + 1), new Vector3(0f, bottom + hgt * 0.5f, cz), new Vector3(w, hgt, stepLen), greyFloor));
            }
            float baseY = floorY - L.stairDrop;
            Box(st, name + "_Wall_West", new Vector3(-w * 0.5f - t * 0.5f, floorY + L.corridorHeight * 0.5f - L.stairDrop * 0.5f, z + length * 0.5f), new Vector3(t, L.corridorHeight + L.stairDrop, length), greyWall);
            Box(st, name + "_Wall_East", new Vector3(w * 0.5f + t * 0.5f, floorY + L.corridorHeight * 0.5f - L.stairDrop * 0.5f, z + length * 0.5f), new Vector3(t, L.corridorHeight + L.stairDrop, length), greyWall);
            floorY = baseY;
            z += length;
        }

        void LowCover(Transform parent, string name, Vector3 floorPos, TempleLayout L)
        {
            Box(parent, name, floorPos + Vector3.up * L.lowCoverHeight * 0.5f, new Vector3(L.lowCoverSize, L.lowCoverHeight, L.lowCoverSize * 0.6f), greyCover);
        }

        void Pillar(Transform parent, string name, Vector3 floorPos, float height, TempleLayout L)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            // Unity cylinder primitive is 2 m tall with radius 0.5.
            go.transform.localScale = new Vector3(L.pillarRadius * 2f, height * 0.5f, L.pillarRadius * 2f);
            go.transform.position = floorPos + Vector3.up * height * 0.5f;
            Paint(go, greyCover);
            BuiltNames.Add(name);
        }

        /// <summary>Raised ledge against a side wall with a stepped ramp at one end. dir = +1 ramp descends toward -X side etc. (only used for naming clarity).</summary>
        void Ledge(Transform parent, string name, Vector3 floorCenter, float depth, float length, TempleLayout L, int dir)
        {
            Transform lg = Child(parent, name);
            Walkable(Box(lg, name + "_Platform", floorCenter + Vector3.up * L.ledgeHeight * 0.5f, new Vector3(depth, L.ledgeHeight, length), greyAccent));
            int steps = 6; // ledge steps
            float rise = L.ledgeHeight / steps;
            float run = 0.8f;
            for (int i = 0; i < steps; i++)
            {
                float top = rise * (i + 1);
                float sz = floorCenter.z - length * 0.5f - run * (steps - i) + run * 0.5f;
                Walkable(Box(lg, name + "_Step_" + (i + 1), new Vector3(floorCenter.x, floorCenter.y + top * 0.5f, sz), new Vector3(depth * 0.6f, top, run), greyAccent));
            }
        }

        void Chokepoint(Transform parent, string name, float cz, float roomWidth, float height, TempleLayout L)
        {
            float seg = (roomWidth - L.chokeGapWidth) * 0.5f;
            float off = L.chokeGapWidth * 0.5f + seg * 0.5f;
            Box(parent, name + "_West", new Vector3(-off, floorY + height * 0.35f, cz), new Vector3(seg, height * 0.7f, L.wallThickness), greyWall);
            Box(parent, name + "_East", new Vector3(off, floorY + height * 0.35f, cz), new Vector3(seg, height * 0.7f, L.wallThickness), greyWall);
        }

        void SideRoom(Transform parent, string name, int side, float cz, float roomWidth, TempleLayout L)
        {
            // side: -1 west, +1 east. Attaches to the outer face of the section's side wall.
            Transform sr = Child(parent, name);
            float sectionHalf = roomWidth * 0.5f;
            float innerFace = sectionHalf + L.wallThickness;
            float cx = side * (innerFace + L.sideRoomWidth * 0.5f);
            float t = L.wallThickness;
            float w = L.sideRoomWidth, l = L.sideRoomLength, h = L.sideRoomHeight;
            // Floor runs from the arena wall's outer face to the side room's outer wall face.
            Walkable(Box(sr, name + "_Floor", new Vector3(side * (innerFace + (w + t) * 0.5f), floorY - L.floorThickness * 0.5f, cz), new Vector3(w + t, L.floorThickness, l + 2f * t), greyFloor));
            Box(sr, name + "_Wall_Outer", new Vector3(side * (innerFace + w + t * 0.5f), floorY + h * 0.5f, cz), new Vector3(t, h, l + 2f * t), greyWall);
            Box(sr, name + "_Wall_South", new Vector3(cx, floorY + h * 0.5f, cz - l * 0.5f - t * 0.5f), new Vector3(w, h, t), greyWall);
            Box(sr, name + "_Wall_North", new Vector3(cx, floorY + h * 0.5f, cz + l * 0.5f + t * 0.5f), new Vector3(w, h, t), greyWall);
            Marker(sr, name + "_LootOrLore_Placeholder", new Vector3(cx, floorY, cz), MarkerKind.Anchor, Vector3.one);
        }

        void Brazier(Transform parent, string name, Vector3 floorPos)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(1.2f, 0.6f, 1.2f);
            go.transform.position = floorPos + Vector3.up * 0.6f;
            Paint(go, greyAccent);
            MarkerGizmo m = go.AddComponent<MarkerGizmo>();
            m.kind = MarkerKind.BrazierPlaceholder;
            BuiltNames.Add(name);
        }

        void Prisoner(Transform parent, string id, Vector3 floorPos, TempleLayout L)
        {
            GameObject go = new GameObject(id);
            go.transform.SetParent(parent, false);
            go.transform.position = floorPos;
            BuiltNames.Add(id);
            // Cage placeholder: four thin bars and a top.
            for (int i = 0; i < 4; i++)
            {
                float ox = (i < 2 ? -1f : 1f) * 0.9f;
                float oz = (i % 2 == 0 ? -1f : 1f) * 0.9f;
                Box(go.transform, id + "_CageBar_" + (i + 1), floorPos + new Vector3(ox, 1.3f, oz), new Vector3(0.12f, 2.6f, 0.12f), greyAccent);
            }
            Box(go.transform, id + "_CageTop", floorPos + Vector3.up * 2.6f, new Vector3(2f, 0.12f, 2f), greyAccent);
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = id + "_PrisonerPlaceholder";
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = new Vector3(0.6f, 0.75f, 0.6f);
            body.transform.position = floorPos + Vector3.up * 0.75f;
            Paint(body, greyCover);
            BoxCollider trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3f, 2.6f, 3f);
            trigger.center = new Vector3(0f, 1.3f, 0f);
            PrisonerChoice pc = go.AddComponent<PrisonerChoice>();
            pc.Id = id;
            MarkerGizmo m = go.AddComponent<MarkerGizmo>();
            m.kind = MarkerKind.PrisonerPlaceholder;
        }

        Checkpoint CheckpointAt(Transform parent, string id, Vector3 floorPos, TempleLayout L)
        {
            GameObject go = new GameObject("Checkpoint_" + id);
            go.transform.SetParent(parent, false);
            go.transform.position = floorPos;
            BuiltNames.Add(go.name);
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(L.corridorWidth + 4f, 4f, 3f);
            bc.center = new Vector3(0f, 2f, 0f);
            Checkpoint cp = go.AddComponent<Checkpoint>();
            cp.Id = id;
            GameObject spawn = new GameObject("Spawn_" + id);
            spawn.transform.SetParent(go.transform, false);
            spawn.transform.position = floorPos;
            spawn.transform.rotation = Quaternion.identity; // facing +Z, down the descent
            cp.SetSpawnPoint(spawn.transform);
            // Flat placeholder disc so the checkpoint is visible in graybox.
            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.name = "CheckpointMarker_" + id;
            disc.transform.SetParent(go.transform, false);
            disc.transform.localScale = new Vector3(2f, 0.05f, 2f);
            disc.transform.position = floorPos + Vector3.up * 0.05f;
            Collider dc = disc.GetComponent<Collider>();
            if (dc != null) dc.enabled = false;
            Paint(disc, greyAccent);
            return cp;
        }

        EncounterZone Encounter(Transform parent, string id, string encounterId, Vector3 center, Vector3 size, bool scripted)
        {
            GameObject go = new GameObject(id);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            BuiltNames.Add(id);
            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = size;
            EncounterZone e = go.AddComponent<EncounterZone>();
            e.Id = encounterId; // {section}.{encounter}, matches Cortana's EncounterCheckpointId format
            e.ScriptedDefeat = scripted;
            return e;
        }

        TempleDoor Door(Transform parent, string id, Vector3 floorPos, float width, float height, bool open)
        {
            GameObject go = new GameObject(id);
            go.transform.SetParent(parent, false);
            go.transform.position = floorPos;
            BuiltNames.Add(id);
            Box(go.transform, "Slab", floorPos + Vector3.up * height * 0.5f, new Vector3(width, height, 0.5f), greyDoor);
            TempleDoor d = go.AddComponent<TempleDoor>();
            d.Id = id;
            if (open) d.Open();
            return d;
        }

        TempleDoor FindDoor(Transform parent, string id)
        {
            Transform t = parent.Find(id);
            return t != null ? t.GetComponent<TempleDoor>() : null;
        }

        EnemySpawnZone SpawnZone(Transform parent, string name, Vector3 floorPos, Vector3 size, PatrolRoute route)
        {
            GameObject go = Marker(parent, name, floorPos, MarkerKind.EnemySpawnZone, size);
            EnemySpawnZone zone = go.AddComponent<EnemySpawnZone>();
            zone.ZoneId = name;
            zone.Size = size;
            zone.PatrolRoute = route;
            return zone;
        }

        /// <summary>Ordered patrol route: child empties named WP_01, WP_02... in visit order.</summary>
        PatrolRoute Route(Transform parent, string name, bool loop, Vector3[] points)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (points.Length > 0) go.transform.position = points[0];
            BuiltNames.Add(name);
            PatrolRoute route = go.AddComponent<PatrolRoute>();
            route.RouteId = name;
            route.Loop = loop;
            for (int i = 0; i < points.Length; i++)
            {
                GameObject wp = Marker(go.transform, "WP_" + (i + 1).ToString("00"), points[i], MarkerKind.PatrolPoint, Vector3.one);
                route.AddWaypoint(wp.transform);
            }
            return route;
        }

        GameObject Marker(Transform parent, string name, Vector3 pos, MarkerKind kind, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            MarkerGizmo m = go.AddComponent<MarkerGizmo>();
            m.kind = kind;
            m.size = size;
            BuiltNames.Add(name);
            return go;
        }

        void BuildPlaceholderPlayer(TempleLayout L, PlayerSpawnPoint spawn)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            p.name = "PlaceholderPlayer_Paladin";
            p.transform.SetParent(root, false);
            p.transform.localScale = new Vector3(0.7f, L.paladinHeight * 0.5f, 0.7f);
            float pivot = L.paladinHeight * 0.5f + 0.05f;
            p.transform.position = spawn.transform.position + Vector3.up * pivot;
            p.transform.rotation = spawn.transform.rotation;
            Paint(p, greyAccent);
            p.AddComponent<Health>();
            PlayerMarker marker = p.AddComponent<PlayerMarker>();
            marker.PivotHeight = pivot;
            BuiltNames.Add(p.name);
            CheckpointManager mgr = CheckpointManager.Instance;
            if (mgr != null) mgr.SetPlayer(p.transform);
        }

        // ---------------- primitives ----------------

        Transform Child(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            BuiltNames.Add(name);
            return go.transform;
        }

        GameObject Walkable(GameObject go)
        {
            go.layer = walkableLayer;
            return go;
        }

        GameObject Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localScale = size;
            Paint(go, mat);
            BuiltNames.Add(name);
            return go;
        }

        static void Paint(GameObject go, Material m)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = m;
        }

        void CreateMaterials()
        {
            greyFloor = Grey("Graybox_Floor", 0.42f);
            greyWall = Grey("Graybox_Wall", 0.32f);
            greyCover = Grey("Graybox_Cover", 0.5f);
            greyAccent = Grey("Graybox_Accent", 0.6f);
            greyDoor = Grey("Graybox_Door", 0.25f);
        }

        static Material Grey(string name, float v)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit");
            if (s == null) s = Shader.Find("Standard");
            Material m = new Material(s);
            m.name = name;
            Color c = new Color(v, v, v, 1f);
            m.color = c;
            m.SetColor("_BaseColor", c);
            return m;
        }
    }
}
