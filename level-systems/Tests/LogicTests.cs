// Logic tests for level-systems, runnable with mono without Unity.
using System;
using System.Collections.Generic;
using UnityEngine;
using ClankerStudios.DarkPaladin.Core;
using ClankerStudios.DarkPaladin.Level;

public static class LogicTests
{
    static int passed, failed;

    static void Check(bool cond, string name)
    {
        if (cond) { passed++; Console.WriteLine("PASS " + name); }
        else { failed++; Console.WriteLine("FAIL " + name); }
    }

    static void Near(float a, float b, string name) { Check(Math.Abs(a - b) < 1e-4f, name + " (" + a + " vs " + b + ")"); }

    static Health NewHealth(float max)
    {
        GameObject go = new GameObject("actor");
        Health h = go.AddComponent<Health>();
        h.Configure(max);
        return h;
    }

    static void ResetWorld()
    {
        GameObject.ResetScene();
        Time.time = 0f;
    }

    public static int Main()
    {
        HealthTests();
        CheckpointTests();
        PrisonerTests();
        BlockoutTests();
        SpawnTests();
        WalkableLayerTests();
        Console.WriteLine();
        Console.WriteLine("Passed: " + passed + "  Failed: " + failed);
        return failed == 0 ? 0 : 1;
    }

    static void HealthTests()
    {
        ResetWorld();
        Health h = NewHealth(100f);
        IDamageable d = h;
        int damaged = 0; float lastApplied = 0; int died = 0; int revived = 0;
        h.Damaged += a => { damaged++; lastApplied = a; };
        h.Died += () => died++;
        h.Revived += () => revived++;

        Near(h.Current, 100f, "health starts full");
        d.TakeDamage(new DamageInfo(30f));
        Near(h.Current, 70f, "damage subtracts");
        Check(damaged == 1 && Math.Abs(lastApplied - 30f) < 1e-4f, "Damaged fired with applied amount");
        d.TakeDamage(new DamageInfo(-5f));
        d.TakeDamage(new DamageInfo(0f));
        Near(h.Current, 70f, "zero/negative damage ignored");
        Check(damaged == 1, "ignored hits do not fire Damaged");

        Near(h.Heal(10f), 10f, "heal restores");
        Near(h.Heal(1000f), 20f, "heal clamps to max");
        Near(h.Current, 100f, "healed to full");

        // timed i-frames
        h.BeginInvulnerable(0.5f);
        Check(h.IsInvulnerable, "timed i-frames active");
        d.TakeDamage(new DamageInfo(10f));
        Near(h.Current, 100f, "damage ignored during timed i-frames");
        Time.time = 0.6f;
        Check(!h.IsInvulnerable, "timed i-frames expire");
        d.TakeDamage(new DamageInfo(10f));
        Near(h.Current, 90f, "damage lands after i-frames");

        // event-driven i-frames
        h.BeginInvulnerable();
        h.BeginInvulnerable();
        h.EndInvulnerable();
        Check(h.IsInvulnerable, "nested holds: still invulnerable after one end");
        d.TakeDamage(new DamageInfo(10f));
        Near(h.Current, 90f, "held i-frames block damage");
        h.EndInvulnerable();
        Check(!h.IsInvulnerable, "holds released");
        h.EndInvulnerable();
        Check(h.InvulnerableHolds == 0, "extra EndInvulnerable is harmless");

        h.BeginInvulnerable(5f);
        h.BeginInvulnerable();
        h.EndInvulnerable();
        Check(h.IsInvulnerable, "EndInvulnerable does not cut a timed window");
        h.ClearInvulnerability();
        Check(!h.IsInvulnerable, "ClearInvulnerability clears timed window");

        // death
        d.TakeDamage(new DamageInfo(500f));
        Check(h.IsDead && d.IsDead, "lethal damage kills");
        Near(h.Current, 0f, "health clamps at 0");
        Check(died == 1, "Died fired once");
        Check(Math.Abs(lastApplied - 90f) < 1e-4f, "overkill reports only remaining HP");
        d.TakeDamage(new DamageInfo(10f));
        Check(died == 1, "Died not fired again while dead");
        Near(h.Heal(50f), 0f, "dead actors cannot be healed");
        h.Revive(40f);
        Check(!h.IsDead && revived == 1, "Revive brings back and fires Revived");
        Near(h.Current, 40f, "Revive sets health");
        d.TakeDamage(new DamageInfo(40f));
        Check(died == 2, "Died can fire once more in the next life");
    }

    class World
    {
        public CheckpointManager mgr;
        public GameObject player;
        public Health ph;
        public Dictionary<string, Checkpoint> cps = new Dictionary<string, Checkpoint>();
        public Dictionary<string, EncounterZone> enc = new Dictionary<string, EncounterZone>();
        public Dictionary<string, TempleDoor> doors = new Dictionary<string, TempleDoor>();
        public Dictionary<string, PrisonerChoice> prisoners = new Dictionary<string, PrisonerChoice>();
    }

    static World BuildWorld()
    {
        ResetWorld();
        World w = new World();
        GameObject m = new GameObject("CheckpointManager");
        w.mgr = m.AddComponent<CheckpointManager>();
        w.player = new GameObject("Player");
        w.player.AddComponent<PlayerMarker>();
        w.ph = w.player.AddComponent<Health>();
        w.ph.Configure(100f);
        w.player.transform.position = new Vector3(0, 0, 0);
        w.mgr.SetPlayer(w.player.transform);

        string[] cpIds = { "CP_A", "CP_B" };
        for (int i = 0; i < cpIds.Length; i++)
        {
            GameObject g = new GameObject("Checkpoint_" + cpIds[i]);
            g.transform.position = new Vector3(10f * (i + 1), 0, 5f * i);
            Checkpoint c = g.AddComponent<Checkpoint>();
            c.Id = cpIds[i];
            w.cps[cpIds[i]] = c;
        }
        foreach (string id in new string[] { "Enc_1", "Enc_Priest" })
        {
            GameObject g = new GameObject(id);
            EncounterZone e = g.AddComponent<EncounterZone>();
            e.Id = id;
            if (id == "Enc_Priest") e.ScriptedDefeat = true;
            w.enc[id] = e;
        }
        foreach (string id in new string[] { "Door_1" })
        {
            GameObject g = new GameObject(id);
            TempleDoor d = g.AddComponent<TempleDoor>();
            d.Id = id;
            w.doors[id] = d;
        }
        foreach (string id in new string[] { "Prisoner_1", "Prisoner_2" })
        {
            GameObject g = new GameObject(id);
            PrisonerChoice p = g.AddComponent<PrisonerChoice>();
            p.Id = id;
            w.prisoners[id] = p;
        }
        return w;
    }

    static void Kill(World w)
    {
        w.ph.ClearInvulnerability();
        w.ph.ApplyDamage(9999f);
        w.mgr.RespawnNow();
    }

    static void CheckpointTests()
    {
        World w = BuildWorld();
        int restored = 0;
        w.mgr.CheckpointRestored += s => restored++;

        // State at CP_A: full health, nothing cleared, door closed.
        w.cps["CP_A"].TryActivate();
        Check(w.mgr.LastCheckpointId == "CP_A", "checkpoint A recorded");
        Check(w.mgr.RegisteredCount == 5, "5 persistent objects registered (got " + w.mgr.RegisteredCount + ")");

        // Progress after A
        w.ph.ApplyDamage(60f);
        w.enc["Enc_1"].MarkCleared();
        w.doors["Door_1"].Open();
        w.cps["CP_B"].TryActivate();
        Near(w.mgr.CurrentSnapshot.PlayerHealth, 40f, "snapshot stores player health at B");
        Check(w.mgr.CurrentSnapshot.IsEncounterCleared("Enc_1"), "snapshot stores cleared encounter");
        Check(w.mgr.CurrentSnapshot.GetDoorOpen("Door_1", false), "snapshot stores open door");

        // More progress, then die
        w.enc["Enc_Priest"].MarkCleared();
        w.player.transform.position = new Vector3(99, 0, 99);
        int died = 0; w.ph.Died += () => died++;
        Kill(w);
        Check(died == 1, "player died");
        Check(restored == 1, "restore event fired");
        Check(!w.ph.IsDead, "player revived on respawn");
        Near(w.ph.Current, 40f, "health restored to snapshot");
        Check(Vector3.Distance(w.player.transform.position, w.cps["CP_B"].SpawnPoint.position) < 1e-4f, "player moved to checkpoint B spawn");
        Check(w.enc["Enc_1"].IsCleared, "encounter cleared before B stays cleared");
        Check(!w.enc["Enc_Priest"].IsCleared, "encounter cleared after B is reset");
        Check(w.doors["Door_1"].IsOpen, "door state restored to snapshot");

        // Scripted defeat
        int scripted = 0; EncounterZone scriptedZone = null;
        w.mgr.ScriptedDefeatTriggered += e => { scripted++; scriptedZone = e; };
        w.player.transform.position = new Vector3(50, 0, 50);
        w.enc["Enc_Priest"].NotifyPlayerEntered();
        restored = 0;
        Kill(w);
        Check(scripted == 1 && scriptedZone == w.enc["Enc_Priest"], "death in scripted defeat zone raises ending event");
        Check(restored == 0 && w.ph.IsDead, "no checkpoint respawn during scripted defeat");
        Check(Vector3.Distance(w.player.transform.position, new Vector3(50, 0, 50)) < 1e-4f, "player not moved during scripted defeat");
        w.mgr.RespawnNow();
        Check(restored == 0, "RespawnNow is refused during scripted defeat");

        // Leaving the zone restores normal respawn
        World w2 = BuildWorld();
        int scripted2 = 0;
        w2.mgr.ScriptedDefeatTriggered += e => scripted2++;
        w2.cps["CP_A"].TryActivate();
        w2.enc["Enc_Priest"].NotifyPlayerEntered();
        w2.enc["Enc_Priest"].NotifyPlayerExited();
        Kill(w2);
        Check(scripted2 == 0 && !w2.ph.IsDead, "after leaving scripted zone, death respawns normally");
        Check(Vector3.Distance(w2.player.transform.position, w2.cps["CP_A"].SpawnPoint.position) < 1e-4f, "respawned at A");
    }

    static void PrisonerTests()
    {
        World w = BuildWorld();
        PrisonerChoice p1 = w.prisoners["Prisoner_1"];
        PrisonerChoice p2 = w.prisoners["Prisoner_2"];
        int freed = 0, left = 0;
        p1.OnFreed.AddListener(() => freed++);
        p1.OnLeft.AddListener(() => left++);

        w.cps["CP_A"].TryActivate(); // before any choice
        Check(!p1.IsDecided, "prisoner starts undecided");
        Check(p1.ChooseFree(), "free succeeds");
        Check(freed == 1 && left == 0, "OnFreed fired once");
        Check(!p1.ChooseLeave(), "cannot change decision");
        Check(!p1.ChooseFree(), "cannot repeat decision");
        Check(freed == 1 && p1.Decision == PrisonerDecision.Freed, "decision unchanged");
        Check(w.mgr.Decisions.GetPrisoner("Prisoner_1") == PrisonerDecision.Freed, "RunDecisions records freed");

        // progress, checkpoint B, then leave second prisoner, die -> back to A (before choices)
        w.cps["CP_B"].TryActivate();
        Check(p2.ChooseLeave(), "leave succeeds");
        Check(w.mgr.Decisions.CountLeft() == 1 && w.mgr.Decisions.CountFreed() == 1, "RunDecisions counts");
        Kill(w);
        Check(w.mgr.LastCheckpointId == "CP_B", "still at B");
        w.cps["CP_A"].TryActivate();
        Kill(w);
        Check(p1.Decision == PrisonerDecision.Freed, "freed decision survives reload to earlier checkpoint");
        Check(p2.Decision == PrisonerDecision.Left, "left decision survives reload to earlier checkpoint");
        Check(!p1.ChooseLeave() && !p2.ChooseFree(), "decisions still locked after reload");
        Check(freed == 1, "outcome events not re-fired on restore");

        string export = w.mgr.Decisions.Export();
        RunDecisions copy = new RunDecisions();
        copy.Import(export);
        Check(copy.GetPrisoner("Prisoner_1") == PrisonerDecision.Freed && copy.GetPrisoner("Prisoner_2") == PrisonerDecision.Left, "RunDecisions export/import round trip: " + export);
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.gameObject.name == name) return t;
        foreach (Transform c in t) { Transform f = FindDeep(c, name); if (f != null) return f; }
        return null;
    }

    static void BlockoutTests()
    {
        ResetWorld();
        GameObject b = new GameObject("BlockoutBuilder");
        TempleBlockoutBuilder builder = b.AddComponent<TempleBlockoutBuilder>();
        builder.Build();
        Transform root = b.transform.Find(TempleBlockoutBuilder.RootName);
        Check(root != null, "blockout root created");

        string[] required = {
            "Section_00_Command", "StartSpot_Command_BlackScreen",
            "Section_01_OuterGate_Courtyard", "Courtyard_Arena", "Courtyard_ArcherLedge_West", "Courtyard_Chokepoint_Exit_West", "Courtyard_Chokepoint_Exit_East", "Hall_Chokepoint_Entrance_West", "Courtyard_SideRoom_Optional",
            "Section_02_HallOfWorship", "Prisoner_Hall_01", "Hall_SideRoom_Optional",
            "Section_03_Crypts", "Crypts_TrapCorridor", "TrapPlaceholder_Crypts_1", "Crypts_BrazierPuzzleRoom_Placeholder", "BrazierPlaceholder_04",
            "Prisoner_Crypts_02", "Crypts_MidBoss_Arena", "Crypts_SideRoom_Optional",
            "Section_04_Reserved_LowerSanctum", "Anchor_LowerSanctum_Extension",
            "Section_05_InnerSanctum", "Inner_SideRoom_Optional", "Encounter_DarkPriest_ScriptedDefeatZone",
            "Checkpoint_CP_Command", "Checkpoint_CP_OuterGate_SectionStart", "Checkpoint_CP_Hall_SectionStart",
            "Checkpoint_CP_Crypts_SectionStart", "Checkpoint_CP_BeforeMidBoss", "Checkpoint_CP_InnerSanctum_SectionStart_BeforePriest",
            "PlaceholderPlayer_Paladin" };
        foreach (string n in required) Check(FindDeep(root, n) != null, "blockout has " + n);

        EncounterZone priest = FindDeep(root, "Encounter_DarkPriest_ScriptedDefeatZone").GetComponent<EncounterZone>();
        Check(priest != null && priest.ScriptedDefeat, "priest encounter flagged ScriptedDefeat");
        EncounterZone mid = FindDeep(root, "Encounter_MidBoss").GetComponent<EncounterZone>();
        Check(mid != null && !mid.ScriptedDefeat, "mid-boss encounter is a normal respawn encounter");
        Check(priest.Id == "inner-sanctum.priest" && mid.Id == "crypts.mid_boss", "boss zone ids use {section}.{encounter}");
        Check(FindDeep(root, "Encounter_Courtyard").GetComponent<EncounterZone>().Id == "courtyard.arena", "courtyard zone id");
        Check(FindDeep(root, "Encounter_Hall").GetComponent<EncounterZone>().Id == "hall.arena", "hall zone id");
        foreach (EncounterZone ez in root.gameObject.GetComponentsInChildren<EncounterZone>(true))
            Check(System.Text.RegularExpressions.Regex.IsMatch(ez.Id, "^[a-z0-9][a-z0-9_-]*\\.[a-z0-9][a-z0-9_-]*$"), "zone id format: " + ez.Id);

        int routes = 0, zones = 0, badRoutes = 0, unlinked = 0;
        foreach (PatrolRoute r in root.gameObject.GetComponentsInChildren<PatrolRoute>(true))
        {
            routes++;
            if (r.WaypointCount < 2) badRoutes++;
            for (int i = 0; i < r.WaypointCount; i++)
                if (r.GetWaypoint(i).gameObject.name != "WP_" + (i + 1).ToString("00")) badRoutes++;
        }
        foreach (EnemySpawnZone z in root.gameObject.GetComponentsInChildren<EnemySpawnZone>(true))
        {
            zones++;
            if (z.PatrolRoute == null && !z.ZoneId.Contains("DarkPriest")) unlinked++;
        }
        Check(routes >= 8, "patrol routes created (" + routes + ")");
        Check(badRoutes == 0, "every route has >= 2 waypoints in WP_01.. order");
        Check(zones >= 10, "enemy spawn zones created (" + zones + ")");
        Check(unlinked == 0, "spawn zones link a patrol route (" + unlinked + " unlinked)");

        int prisoners = root.gameObject.GetComponentsInChildren<PrisonerChoice>(true).Length;
        Check(prisoners == 2, "two prisoner choices");
        int cps = root.gameObject.GetComponentsInChildren<Checkpoint>(true).Length;
        Check(cps == 6, "six checkpoints (" + cps + ")");

        // Descent goes downward overall
        Transform start = FindDeep(root, "StartSpot_Command_BlackScreen");
        Transform inner = FindDeep(root, "Checkpoint_CP_InnerSanctum_SectionStart_BeforePriest");
        Check(inner.position.y < start.position.y - 6f, "path descends from Command to Inner Sanctum");
        Check(inner.position.z > start.position.z, "path runs forward along +Z");

        // Order along Z
        string[] order = { "Section_00_Command", "Section_01_OuterGate_Courtyard", "Section_02_HallOfWorship", "Section_03_Crypts", "Section_04_Reserved_LowerSanctum", "Section_05_InnerSanctum" };
        float prev = float.NegativeInfinity; bool ordered = true;
        foreach (string s in order)
        {
            Transform sec = FindDeep(root, s);
            float minZ = float.PositiveInfinity;
            foreach (Transform room in sec) { Transform f = room.Find(room.gameObject.name + "_Floor"); if (f != null) minZ = Math.Min(minZ, f.position.z); }
            if (minZ < prev) ordered = false;
            prev = minZ;
        }
        Check(ordered, "sections appear in descent order along +Z");

        // Arena sizing vs Gamma reach numbers
        TempleLayout L = TempleLayout.CreateDefault();
        Check(L.outerGateWidth >= L.minMeleeArenaSize && L.outerGateLength >= L.minMeleeArenaSize, "outer gate >= 12x12 melee arena");
        Check(L.midBossWidth >= L.minMeleeArenaSize && L.midBossLength >= L.minMeleeArenaSize, "mid-boss arena >= 12x12");
        Check(L.courtyardWidth >= L.minLargeArenaSize && L.hallWidth >= L.minLargeArenaSize, "courtyard and hall are large arenas (>= 18 m wide)");
        Check(L.doorWidth > L.dodgeDistance, "doorways wider than a dodge");
        Check(L.chokeGapWidth >= L.dodgeDistance, "chokepoint gap allows a dodge");
        float[] sight = {
            L.courtyardWidth - L.ledgeDepth * 0.5f,
            L.hallWidth - L.ledgeDepth * 0.5f };
        foreach (float s in sight)
            Check(s >= L.minArcherSightline && s <= L.maxArcherSightline && s < L.bowEffectiveRange,
                "archer ledge cross-arena sightline " + s.ToString("0.0") + " m within 15-30 m and under 35 m bow range");
        // diagonal from ledge to far corner of arena
        float diagC = (float)Math.Sqrt(Math.Pow(L.courtyardWidth - L.ledgeDepth * 0.5f, 2) + Math.Pow(L.courtyardLength * 0.5f, 2));
        float diagH = (float)Math.Sqrt(Math.Pow(L.hallWidth - L.ledgeDepth * 0.5f, 2) + Math.Pow(L.hallLength * 0.5f, 2));
        Console.WriteLine("INFO courtyard ledge->opposite wall " + sight[0].ToString("0.0") + " m, ledge->far corner " + diagC.ToString("0.0") + " m");
        Console.WriteLine("INFO hall ledge->opposite wall " + sight[1].ToString("0.0") + " m, ledge->far corner " + diagH.ToString("0.0") + " m");
        Check(diagC <= L.bowMaxRange && diagH <= L.bowMaxRange, "ledge diagonals within bow max range");

        // Side rooms attach to their room wall (floor touches outer wall face)
        string[][] pairs = { new string[] { "Courtyard_SideRoom_Optional", "Courtyard_Arena" }, new string[] { "Hall_SideRoom_Optional", "HallOfWorship_Arena" },
            new string[] { "Crypts_SideRoom_Optional", "Crypts_BrazierPuzzleRoom_Placeholder" }, new string[] { "Inner_SideRoom_Optional", "InnerSanctum_PriestArena" } };
        foreach (string[] pr in pairs)
        {
            Transform sr = FindDeep(root, pr[0] + "_Floor");
            Transform rf = FindDeep(root, pr[1] + "_Floor");
            float roomHalf = rf.localScale.x * 0.5f; // includes walls
            float srInner = Math.Abs(sr.position.x) - sr.localScale.x * 0.5f;
            Check(Math.Abs(srInner - roomHalf) < 0.01f && Math.Abs(sr.position.z - rf.position.z) < 0.01f,
                pr[0] + " sits flush against " + pr[1] + " (gap " + (srInner - roomHalf).ToString("0.00") + ")");
        }

        // Rebuild is idempotent
        int before = root.gameObject.GetComponentsInChildren<Transform>(true).Length;
        builder.Build();
        Transform root2 = b.transform.Find(TempleBlockoutBuilder.RootName);
        int after = root2.gameObject.GetComponentsInChildren<Transform>(true).Length;
        Check(before == after && b.transform.childCount == 1, "rebuilding replaces the old blockout (" + before + " vs " + after + ")");

        // Grey materials only
        bool grey = true;
        foreach (Renderer r in root2.gameObject.GetComponentsInChildren<Renderer>(true))
        {
            Color c = r.sharedMaterial.color;
            if (Math.Abs(c.r - c.g) > 1e-4f || Math.Abs(c.g - c.b) > 1e-4f) grey = false;
        }
        Check(grey, "all blockout materials are grey");
    }
    class ThirdPersonController : MonoBehaviour { }

    static void CallPrivate(object o, string method)
    {
        o.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(o, null);
    }

    static int CountPlaceholders()
    {
        int n = 0;
        foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.gameObject.name == "PlaceholderPlayer_Paladin") n++;
        return n;
    }

    static TempleBlockoutBuilder NewBuilder()
    {
        TempleBlockoutBuilder b = new GameObject("BlockoutBuilder").AddComponent<TempleBlockoutBuilder>();
        b.Build();
        return b;
    }

    static void SpawnTests()
    {
        ResetWorld();
        Check(PlayerSpawnPoint.Find() == null, "no spawn point before a temple exists");
        TempleBlockoutBuilder builder = NewBuilder();
        PlayerSpawnPoint spawn = PlayerSpawnPoint.Find();
        Check(spawn != null, "PlayerSpawnPoint.Find detects the temple");
        Transform start = FindDeep(builder.transform, "StartSpot_Command_BlackScreen");
        Check(UnityEngine.Object.FindObjectsByType<PlayerSpawnPoint>(FindObjectsSortMode.None).Length == 1, "blockout creates exactly one PlayerSpawnPoint");
        Check(spawn != null && start != null && spawn.transform == start, "PlayerSpawnPoint is at the Command start spot");
        GameObject capsule = GameObject.Find("PlaceholderPlayer_Paladin");
        Check(CountPlaceholders() == 1 && capsule != null, "placeholder capsule spawns when no player exists");
        if (capsule != null && spawn != null)
        {
            float bottom = capsule.transform.position.y - 0.95f;
            Check(Mathf.Abs(capsule.transform.position.x - spawn.transform.position.x) < 1e-4f &&
                  Mathf.Abs(capsule.transform.position.z - spawn.transform.position.z) < 1e-4f &&
                  Mathf.Abs(bottom - spawn.transform.position.y) < 1e-4f, "placeholder capsule spawns at PlayerSpawnPoint");
            capsule.transform.position = new Vector3(50, 0, 50);
            CheckpointManager.Instance.RestoreLastCheckpoint();
            Check(Mathf.Abs(capsule.transform.position.x - spawn.transform.position.x) < 1e-4f &&
                  Mathf.Abs(capsule.transform.position.z - spawn.transform.position.z) < 1e-4f &&
                  Mathf.Abs(capsule.transform.position.y - 0.95f - spawn.transform.position.y) < 1e-4f,
                  "death without a checkpoint returns capsule to PlayerSpawnPoint");
        }
        builder.Build();
        Check(CountPlaceholders() == 1 && UnityEngine.Object.FindObjectsByType<PlayerSpawnPoint>(FindObjectsSortMode.None).Length == 1,
              "rebuild keeps one capsule and one spawn point");
        builder.ClearExisting();
        Check(PlayerSpawnPoint.Find() == null, "clearing the temple removes the spawn point");

        for (int kind = 0; kind < 3; kind++)
        {
            ResetWorld();
            string label = kind == 0 ? "Player-tagged object" : kind == 1 ? "PlayerMarker" : "ThirdPersonController name";
            GameObject existing = new GameObject("ExistingPlayer");
            existing.transform.position = new Vector3(20, 1, 20);
            Health h = existing.AddComponent<Health>();
            if (kind == 0) existing.tag = "Player";
            else if (kind == 1) existing.AddComponent<PlayerMarker>();
            else existing.AddComponent<ThirdPersonController>();

            // External manager starts before the builder, as can happen in Unity.
            CheckpointManager mgr = new GameObject("ExternalManager").AddComponent<CheckpointManager>();
            CallPrivate(mgr, "Start");
            TempleBlockoutBuilder b = NewBuilder();
            PlayerSpawnPoint sp = PlayerSpawnPoint.Find();
            Check(CountPlaceholders() == 0, "no double player when existing player is " + label);
            Check(mgr.Player == existing.transform && mgr.PlayerHealth == h, "manager uses existing player: " + label);
            Check(sp != null && Vector3.Distance(existing.transform.position, sp.transform.position) < 1e-4f,
                  "existing player placed at PlayerSpawnPoint: " + label);

            existing.transform.position = new Vector3(30, 1, 30);
            CallPrivate(mgr, "Start");
            Check(Vector3.Distance(existing.transform.position, sp.transform.position) < 1e-4f,
                  "manager Start places player at PlayerSpawnPoint: " + label);

            existing.transform.position = new Vector3(30, 1, 30);
            h.ApplyDamage(1000f);
            mgr.RespawnNow();
            Check(!h.IsDead && Vector3.Distance(existing.transform.position, sp.transform.position) < 1e-4f,
                  "respawn without checkpoint uses PlayerSpawnPoint: " + label);

            Checkpoint cp = FindDeep(b.transform, "Checkpoint_CP_Hall_SectionStart").GetComponent<Checkpoint>();
            existing.transform.position = cp.SpawnPoint.position;
            cp.TryActivate();
            Check(!mgr.PlacePlayerAtInitialSpawn() && Vector3.Distance(existing.transform.position, cp.SpawnPoint.position) < 1e-4f,
                  "initial placement does not override an active checkpoint: " + label);
            existing.transform.position = new Vector3(30, 1, 30);
            h.ApplyDamage(1000f);
            mgr.RespawnNow();
            Check(Vector3.Distance(existing.transform.position, cp.SpawnPoint.position) < 1e-4f,
                  "respawn with active checkpoint uses that checkpoint: " + label);

            b.Build();
            Check(CountPlaceholders() == 0, "rebuild does not spawn a second player: " + label);
        }
    }

    static void WalkableLayerTests()
    {
        ResetWorld();
        Check(TempleLayout.WalkableLayerName == "Walkable", "walkable layer name constant");
        Debug.Messages.Clear();
        TempleBlockoutBuilder b = new GameObject("BlockoutBuilder").AddComponent<TempleBlockoutBuilder>();
        b.Build();
        Transform root = b.transform.Find(TempleBlockoutBuilder.RootName);
        int layer = LayerMask.NameToLayer("Walkable");
        int floors = 0, sideFloors = 0, steps = 0, ledges = 0, bad = 0, others = 0, badOthers = 0;
        foreach (Renderer r in root.gameObject.GetComponentsInChildren<Renderer>(true))
        {
            string n = r.gameObject.name;
            bool floor = n.EndsWith("_Floor");
            bool step = n.Contains("_Step_");
            bool platform = n.EndsWith("_Platform") || n == "Inner_Priest_Dais";
            if (floor) floors++;
            if (floor && n.Contains("_SideRoom_Optional")) sideFloors++;
            if (step) steps++;
            if (n.EndsWith("_Platform") && n.Contains("_ArcherLedge_")) ledges++;
            if (floor || step || platform)
            {
                if (r.gameObject.layer != layer) { bad++; Console.WriteLine("INFO not walkable: " + n); }
            }
            else
            {
                others++;
                if (r.gameObject.layer == layer) { badOthers++; Console.WriteLine("INFO unexpectedly walkable: " + n); }
            }
        }
        Check(floors >= 20 && sideFloors == 4, "blockout has floors, including four side-room floors (" + floors + ")");
        Check(steps == 4 * 8 + 4 * 6 && ledges == 4, "blockout has descent stairs and ledge steps (" + steps + ") and ledges (" + ledges + ")");
        Check(bad == 0, "all floors, stairs, ledge tops, side-room floors, altar and dais use Walkable layer (" + bad + " wrong)");
        Check(others > 0 && badOthers == 0, "walls, cover and props are off the Walkable layer (" + badOthers + " wrong)");
        Check(!Debug.Messages.Exists(m => m.Contains("Walkable")), "no warning when Walkable layer exists");

        b.ClearExisting();
        try
        {
            LayerMask.Layers.Remove("Walkable");
            Debug.Messages.Clear();
            b.Build();
            Transform root2 = b.transform.Find(TempleBlockoutBuilder.RootName);
            Transform floor = FindDeep(root2, "Command_Room_Floor");
            int warnings = Debug.Messages.FindAll(m => m.StartsWith("WARN") && m.Contains("Walkable")).Count;
            Check(floor != null && floor.gameObject.layer == 0, "missing Walkable layer falls back to Default");
            Check(warnings == 1, "missing Walkable layer logs one warning (" + warnings + ")");
        }
        finally
        {
            LayerMask.Layers["Walkable"] = 6;
        }
    }

}
