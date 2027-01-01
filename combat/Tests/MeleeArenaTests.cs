using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using ClankerStudios.DarkPaladin.Combat;
using ClankerStudios.DarkPaladin.Level;

public static class MeleeArenaTests
{
    static int checks, failures;

    static void Check(bool ok, string what)
    {
        checks++;
        if (!ok) { failures++; Console.Error.WriteLine("FAIL: " + what); }
    }

    static void Eq(float a, float b, string what)
    {
        Check(Math.Abs(a - b) < 0.001f, what + ": got " + a + ", expected " + b);
    }

    static void Call(object o, string method)
    {
        MethodInfo m = o.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (m == null) throw new Exception("Missing method " + method);
        m.Invoke(o, null);
    }

    static TrainingDummy Dummy(bool guard)
    {
        var go = new GameObject(guard ? "Guard" : "Dummy");
        go.transform.rotation = Quaternion.LookRotation(new Vector3(0, 0, -1));
        go.transform.position = new Vector3(0, 0, 2);
        var h = go.AddComponent<Health>();
        var p = go.AddComponent<PoiseComponent>();
        var w = go.AddComponent<WeaknessProfileHolder>();
        w.profile = new WeaknessProfile();
        var hb = go.AddComponent<Hurtbox>();
        hb.damageableSource = h;
        hb.poise = p;
        hb.weaknessSource = w;
        hb.teamId = 1;
        hb.canBlock = hb.isBlocking = guard;
        var d = go.AddComponent<TrainingDummy>();
        d.health = h; d.poise = p; d.weakness = w; d.hurtbox = hb; d.guarding = guard;
        Call(h, "Awake");
        Call(p, "Awake");
        Call(d, "Awake");
        Call(hb, "Awake");
        Call(d, "OnEnable");
        return d;
    }

    static AttackDefinition Attack(string key)
    {
        var a = new AttackDefinition();
        if (key == "Sword_Light1") CombatPresetValues.ApplySwordLight1(a);
        else if (key == "Axe_Heavy") CombatPresetValues.ApplyAxeHeavyOverhead(a);
        else MeleeArenaValues.Find(key).Apply(a);
        return a;
    }

    static HitOutcome Hit(TrainingDummy d, string key, bool behind = false)
    {
        AttackDefinition a = Attack(key);
        HitInfo h = HitInfo.FromAttack(a, null, d.transform.position, behind ? new Vector3(0, 0, -1) : Vector3.forward);
        return d.hurtbox.ReceiveHit(in h);
    }

    static float Num(string s) { return float.Parse(Regex.Match(s, @"-?[0-9]+([.][0-9]+)?").Value, CultureInfo.InvariantCulture); }

    static int Main(string[] args)
    {
        Time.deltaTime = 1f / 60f;
        Check(MeleeArenaValues.FloorSize >= 12f, "floor meets minimum arena size");
        Eq(MeleeArenaValues.FloorSize, 16f, "floor size");
        float[] expected = { 3f, 6f, 9f };
        var xs = new float[MeleeArenaValues.DummyCount];
        var zs = new float[MeleeArenaValues.DummyCount];
        for (int i = 0; i < MeleeArenaValues.DummyCount; i++)
        {
            MeleeArenaValues.DummyOffset(i, out xs[i], out zs[i]);
            if (i < 3) Eq((float)Math.Sqrt(xs[i] * xs[i] + zs[i] * zs[i]), expected[i], "dummy distance " + i);
            float wx = xs[i] + MeleeArenaValues.SpawnX, wz = zs[i] + MeleeArenaValues.SpawnZ;
            Check(Math.Abs(wx) < 7.5f && Math.Abs(wz) < 7.5f && zs[i] > 0f, "dummy on floor in front of spawn " + i);
            for (int j = 0; j < i; j++)
                Check(Math.Sqrt((xs[i] - xs[j]) * (xs[i] - xs[j]) + (zs[i] - zs[j]) * (zs[i] - zs[j])) > 2f,
                    "dummies separated " + i + "/" + j);
        }
        bool threw = false;
        try { float x, z; MeleeArenaValues.DummyOffset(-1, out x, out z); }
        catch (ArgumentOutOfRangeException) { threw = true; }
        Check(threw, "invalid dummy index rejected");

        string root = args.Length > 0 ? args[0] : ".";
        string[] keys = {
            "Sword_Light1", "Sword_Light2", "Sword_Light3", "Sword_Thrust", "Sword_Heavy", "Sword_HeavyLunge", "Sword_Riposte",
            "Axe_Light1", "Axe_Light2", "Axe_Light3", "Axe_Heavy"
        };
        int rowIndex = 0;
        foreach (string line in File.ReadAllLines(Path.Combine(root, "combat/docs/combat-design.md")))
        {
            if (!line.StartsWith("| ")) continue;
            string[] c = line.Trim().Trim('|').Split('|');
            if (c.Length != 9) continue;
            for (int i = 0; i < c.Length; i++) c[i] = c[i].Trim();
            if (!Regex.IsMatch(c[1], @"^\d+$") || !c[6].EndsWith(" m")) continue;
            if (c[0].Contains("shield hook")) continue;
            if (rowIndex >= keys.Length) break;
            AttackDefinition a = Attack(keys[rowIndex++]);
            string n = a.displayName + " ";
            Eq(a.startupFrames, Num(c[1]), n + "startup");
            Eq(a.activeFrames, Num(c[2]), n + "active");
            Eq(a.recoveryFrames, Num(c[3]), n + "recovery");
            Eq(a.damage, Num(c[4]), n + "damage");
            Eq(a.poiseDamage, Num(c[5]), n + "poise");
            Eq(a.rootMotionDistance, Num(c[6]), n + "step");
            Eq(a.reach, Num(c[7]), n + "reach");
            Check(a.breaksGuard == c[8].Contains("yes"), n + "guard break");
            Check(a.hitboxOffset.z + a.hitboxSize.z * 0.5f >= 2f, n + "hitbox extends forward");
        }
        Eq(rowIndex, keys.Length, "all arena attacks compared with design table");

        var log = new CombatDebugLog();
        Check(log.LastHit.Contains("none") && log.LastParry.Contains("no attempts"), "initial overlay text");
        log.RecordHit("Dummy", "Sword", HitOutcome.Damaged, 18f, 15f, 1.5f, 1.25f);
        Check(log.LastHit.Contains("Damage 18") && log.LastHit.Contains("Poise damage 15") &&
              log.LastHit.Contains("x1.5") && log.LastHit.Contains("x1.25"), "hit text includes damage, poise and weakness");
        log.RecordHit("Player", "EnemyMelee", HitOutcome.PerfectParried, 0, 0, 1, 1);
        Check(log.LastHit.Contains("Weakness n/a"), "parried hit has no weakness multiplier");

        log.OnPlayerStateChanged(CombatState.Idle, CombatState.ParryStartup);
        log.OnPlayerStateChanged(CombatState.ParryStartup, CombatState.ParryActive);
        log.OnPlayerHit(HitOutcome.PerfectParried, CombatState.ParryActive, 4);
        log.OnPlayerStateChanged(CombatState.ParryActive, CombatState.ParryRecovery);
        log.OnPlayerStateChanged(CombatState.ParryRecovery, CombatState.Idle);
        Check(log.PerfectParries == 1 && log.MissedParries == 0 && log.LastParry.Contains("PERFECT at frame 4"), "perfect parry recorded once");

        log.OnPlayerStateChanged(CombatState.Idle, CombatState.ParryStartup);
        log.OnPlayerHit(HitOutcome.Parried, CombatState.ParryActive, 10);
        log.OnPlayerStateChanged(CombatState.ParryRecovery, CombatState.AttackStartup);
        Check(log.NormalParries == 1 && log.MissedParries == 0 && log.LastParry.Contains("normal at frame 10"), "normal parry recorded");

        log.OnPlayerStateChanged(CombatState.Idle, CombatState.ParryStartup);
        log.OnPlayerStateChanged(CombatState.ParryStartup, CombatState.ParryActive);
        log.OnPlayerStateChanged(CombatState.ParryActive, CombatState.ParryRecovery);
        log.OnPlayerStateChanged(CombatState.ParryRecovery, CombatState.Idle);
        Check(log.MissedParries == 1 && log.LastParry.Contains("no hit"), "whiffed parry recorded");

        log.OnPlayerStateChanged(CombatState.Idle, CombatState.ParryStartup);
        log.OnPlayerHit(HitOutcome.Damaged, CombatState.ParryStartup, 1);
        Check(log.LastParry.Contains("too late"), "hit during parry startup");
        log.OnPlayerHit(HitOutcome.Damaged, CombatState.ParryRecovery, 16);
        Check(log.LastParry.Contains("too early"), "hit during parry recovery");
        log.OnPlayerHit(HitOutcome.Damaged, CombatState.ParryActive, 5);
        Check(log.LastParry.Contains("could not be parried"), "unparryable hit");
        Eq(log.MissedParries, 4, "missed parry count");
        log.OnPlayerStateChanged(CombatState.ParryRecovery, CombatState.Idle);
        Eq(log.MissedParries, 4, "recorded failure is not counted twice");
        string last = log.LastParry;
        log.OnPlayerHit(HitOutcome.Damaged, CombatState.Idle, 0);
        Check(log.LastParry == last, "ordinary hit preserves last parry result");

        log.OnPlayerStateChanged(CombatState.AttackRecovery, CombatState.ParryStartup);
        log.OnPlayerStateChanged(CombatState.ParryStartup, CombatState.Dodge);
        Check(log.MissedParries == 5 && log.LastParry.Contains("cancelled"), "cancelled parry");
        log.Clear();
        Check(log.PerfectParries == 0 && log.NormalParries == 0 && log.MissedParries == 0, "clear resets log");

        AttackDefinition sword = Attack("Sword_Light1");
        Check(CombatDebugLog.AttackText(CombatState.AttackStartup, 3, sword, null).Contains("Phase 3 / 10"), "startup phase display");
        Check(CombatDebugLog.AttackText(CombatState.AttackActive, 12, sword, null).Contains("Phase 2 / 4"), "active phase display");
        Check(CombatDebugLog.AttackText(CombatState.AttackRecovery, 20, sword, null).Contains("Phase 6 / 16"), "recovery phase display");
        Check(!CombatDebugLog.AttackText(CombatState.Idle, 0, null, null).Contains("Attack:"), "idle display");
        Check(CombatDebugLog.ParryWindows(new WeaponDefinition()).Contains("perfect 3 to 9, normal 9 to 15"), "parry window display");

        Check(CombatDebugLog.DummyState(false, false, true, true, false) == "GUARD BROKEN", "guard break display");
        Check(CombatDebugLog.DummyState(false, true, false, true, false) == "STAGGERED", "stagger display");
        Check(CombatDebugLog.DummyState(true, true, false, false, false) == "DEAD", "death display");
        Check(CombatDebugLog.DummyState(false, false, false, true, true) == "GUARDING", "guard display");
        Check(CombatDebugLog.DummyState(false, false, false, false, false) == "ready", "ready display");

        int registered = LockOnSystem.RegisteredCount;
        TrainingDummy d = Dummy(false);
        Eq(LockOnSystem.RegisteredCount, registered + 1, "dummy registers for lock-on");
        Eq(d.health.Current, 1000f, "dummy starts with training health");

        Check(Hit(d, "Sword_Light1") == HitOutcome.Damaged, "sword damages dummy");
        Eq(d.health.Current, 988f, "sword removes health");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Eq(d.hurtbox.LastDebugHit.Damage, 12f, "recorded sword damage");
        Eq(d.hurtbox.LastDebugHit.PoiseDamage, 10f, "recorded sword poise damage");
        Eq(d.hurtbox.LastDebugHit.WeaknessMultiplier, 1f, "recorded neutral weakness");
#endif
        d.weakness.profile.swordDamageMultiplier = 1.5f;
        d.weakness.profile.swordPoiseMultiplier = 1.2f;
        Hit(d, "Sword_Light1");
        Eq(d.health.Current, 970f, "weakness applied once");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Eq(d.hurtbox.LastDebugHit.Damage, 18f, "recorded weakness damage");
        Eq(d.hurtbox.LastDebugHit.PoiseDamage, 12f, "recorded weakness poise");
        Eq(d.hurtbox.LastDebugHit.WeaknessMultiplier, 1.5f, "recorded weakness multiplier");
#endif
        Hit(d, "Axe_Heavy");
        Check(d.poise.IsStaggered, "axe heavy staggers dummy");
        Eq(d.poise.RemainingStateFrames, 45f, "stagger lasts 45 frames");
        Hit(d, "Sword_Light1");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Eq(d.hurtbox.LastDebugHit.PoiseDamage, 0f, "staggered dummy takes no poise damage");
#endif
        for (int i = 0; i < 46; i++) Call(d.poise, "Update");
        Check(!d.poise.IsStaggered, "stagger ends");

        d.health.ApplyDamage(2000f);
        Check(!d.IsValid, "dead dummy is not a lock-on target");
        Check(Hit(d, "Sword_Light1") == HitOutcome.Ignored, "dead dummy ignores hits");
        d.ResetDummy();
        Check(d.IsValid && !d.poise.IsStaggered, "reset restores dummy");
        Eq(d.health.Current, 1000f, "reset restores health");
        Eq(d.poise.CurrentPoise, 40f, "reset restores poise");

        TrainingDummy g = Dummy(true);
        Check(Hit(g, "Sword_Light1") == HitOutcome.Blocked, "guard blocks frontal sword");
        Eq(g.health.Current, 1000f, "block prevents damage");
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Eq(g.hurtbox.LastDebugHit.Damage, 0f, "recorded blocked damage");
#endif
        Check(Hit(g, "Sword_Light1", true) == HitOutcome.Damaged, "attack from behind bypasses guard");
        g.ResetDummy();
        Check(Hit(g, "Axe_Heavy") == HitOutcome.GuardBroken, "axe heavy breaks guard");
        // Existing behaviour: the breaking hit also receives the +25% guard-broken multiplier (40 * 0.5 * 1.25).
        Eq(g.health.Current, 975f, "current guard-breaking hit deals 25 damage");
        Eq(g.poise.RemainingStateFrames, 90f, "guard break lasts 90 frames");
        Call(g, "Update");
        Check(!g.hurtbox.isBlocking, "guard stays lowered while broken");
        Hit(g, "Sword_Light1");
        Eq(g.health.Current, 960f, "guard-broken dummy takes 25 percent more damage");
        for (int i = 0; i < 91; i++) Call(g.poise, "Update");
        Call(g, "Update");
        Check(g.hurtbox.isBlocking && !g.poise.IsGuardBroken, "guard returns after 90 frames");

        // Guard dummy attacks the player through the normal hurtbox path.
        var playerGo = new GameObject("Player");
        playerGo.transform.position = new Vector3(0, 0, 0.5f);
        var ph = playerGo.AddComponent<Health>();
        var pp = playerGo.AddComponent<PoiseComponent>();
        var pb = playerGo.AddComponent<Hurtbox>();
        pb.damageableSource = ph; pb.poise = pp; pb.teamId = 0;
        Call(ph, "Awake"); Call(pp, "Awake"); Call(pb, "Awake");
        g.autoAttack = false;
        Check(g.BeginAttack(pb), "guard starts attack against nearby player");
        Check(!g.BeginAttack(pb), "guard does not start overlapping attacks");
        for (int i = 0; i < 74; i++) Call(g, "Update");
        Eq(ph.Current, 100f, "guard does not strike before windup ends");
        Call(g, "Update"); Call(g, "Update");
        Eq(ph.Current, 95f, "guard strike damages player after windup");
        Check(g.BeginAttack(pb), "guard can attack again");
        Hit(g, "Axe_Heavy");
        Check(!g.IsWindingUp, "guard break cancels pending attack");
        g.ResetDummy();
        playerGo.transform.position = new Vector3(0, 0, 8);
        Check(!g.BeginAttack(pb), "guard does not attack distant player");

        Call(d, "OnDisable");
        Call(g, "OnDisable");
        Eq(LockOnSystem.RegisteredCount, registered, "disabled dummies unregister");

        Console.WriteLine((failures == 0 ? "PASS" : "FAIL") + ": " + checks + " melee arena checks, " + failures + " failures");
        return failures == 0 ? 0 : 1;
    }
}
