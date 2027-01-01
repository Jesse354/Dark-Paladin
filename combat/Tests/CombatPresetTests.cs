using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using ClankerStudios.DarkPaladin.Combat;

// Standalone logic test. Arguments: repository root (default: current directory).
public static class CombatPresetTests
{
    static int checks, failures;

    static void Check(bool ok, string what)
    {
        checks++;
        if (!ok) { failures++; Console.Error.WriteLine("FAIL: " + what); }
    }

    static void Eq(float actual, float expected, string what)
    {
        Check(Math.Abs(actual - expected) < 0.0001f, what + ": got " + actual + ", expected " + expected);
    }

    static string Section(string text, string start, string end)
    {
        int a = text.IndexOf(start, StringComparison.Ordinal);
        int b = a < 0 ? -1 : text.IndexOf(end, a + start.Length, StringComparison.Ordinal);
        if (a < 0 || b < 0) throw new Exception("Missing section " + start);
        return text.Substring(a, b - a);
    }

    static string[] Row(string text, string firstCell)
    {
        foreach (string line in text.Split('\n'))
        {
            if (!line.StartsWith("|")) continue;
            string[] c = line.Trim().Trim('|').Split('|');
            for (int i = 0; i < c.Length; i++) c[i] = c[i].Trim().Replace(((char)96).ToString(), "").Replace("**", "");
            if (c[0] == firstCell || c[0].StartsWith(firstCell)) return c;
        }
        throw new Exception("Missing table row: " + firstCell);
    }

    static float Num(string s)
    {
        Match m = Regex.Match(s, @"-?\d+(\.\d+)?");
        if (!m.Success) throw new Exception("No number in: " + s);
        return float.Parse(m.Value, CultureInfo.InvariantCulture);
    }

    static void Window(string text, string label, int start, int end, string what)
    {
            int at = text.IndexOf(label, StringComparison.Ordinal);
            Match m = at < 0 ? Match.Empty : Regex.Match(text.Substring(at + label.Length), @"(\d+)\s*(?:–|≤ f <)\s*(\d+)");
        Check(m.Success, what + " found");
        if (!m.Success) return;
        Eq(start, Num(m.Groups[1].Value), what + " start");
        Eq(end, Num(m.Groups[2].Value), what + " end");
    }

    static void CheckAttack(AttackDefinition a, string[] r, string[] timing, string sec)
    {
        string n = a.displayName + " ";
        Eq(a.startupFrames, Num(r[1]), n + "startup");
        Eq(a.activeFrames, Num(r[2]), n + "active");
        Eq(a.recoveryFrames, Num(r[3]), n + "recovery");
        Eq(a.damage, Num(r[4]), n + "damage");
        Eq(a.poiseDamage, Num(r[5]), n + "poise damage");
        Eq(a.rootMotionDistance, Num(r[6]), n + "step");
        Eq(a.reach, Num(r[7]), n + "reach");
        Check(a.breaksGuard == r[8].Contains("yes"), n + "guard break");
        Eq(a.TotalFrames, Num(timing[1]), n + "total");

        int fields = 0;
        // Row() already strips backticks from cells.
        foreach (Match m in Regex.Matches(timing[2], @"\b([a-z][A-Za-z]+) (\d+(?:\.\d+)?|true|false)\b"))
        {
            var f = typeof(AttackDefinition).GetField(m.Groups[1].Value);
            if (f == null) continue;
            fields++;
            object v = f.GetValue(a);
            if (v is bool) Check((bool)v == bool.Parse(m.Groups[2].Value), n + f.Name);
            else Eq(Convert.ToSingle(v), Num(m.Groups[2].Value), n + f.Name);
        }
        Check(fields >= 8, n + "pipeline spec fields read");

        int end = a.startupFrames + a.activeFrames;
        string cancels = Line(sec, "- **Cancels:**");
        Window(Line(sec, "- **Hitbox:**"), "active", a.startupFrames, end, n + "hitbox");
        Window(cancels, "Dash", end + a.dodgeCancelStart, a.TotalFrames, n + "dash");
        Window(cancels, "Weapon switch", end + a.switchCancelStart, a.TotalFrames, n + "switch");
        Window(cancels, "Parry", end + a.recoveryFrames / 2, a.TotalFrames, n + "parry");
    }

    static string Line(string text, string prefix)
    {
        foreach (string l in text.Split('\n'))
            if (l.StartsWith(prefix, StringComparison.Ordinal)) return l;
        throw new Exception("Missing line " + prefix);
    }

    static int ParryValue(string cell)
    {
        int i = cell.IndexOf('(');
        return (int)Num(i >= 0 ? cell.Substring(i + 1) : cell);
    }

    static int Main(string[] args)
    {
        string root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
        string design = File.ReadAllText(Path.Combine(root, "combat/docs/combat-design.md"));
        string spec = File.ReadAllText(Path.Combine(root, "combat/docs/pipeline-test-animation-spec.md"));

        AttackDefinition sword = new AttackDefinition(), axe = new AttackDefinition();
        BowDefinition bow = new BowDefinition();
        CombatPresetValues.ApplySwordLight1(sword);
        CombatPresetValues.ApplyAxeHeavyOverhead(axe);
        CombatPresetValues.ApplyBow(bow);

        string swordSec = Section(spec, "## 1. Sword light 1", "## 2. Axe heavy");
        string axeSec = Section(spec, "## 2. Axe heavy", "## 3. Bow");
        CheckAttack(sword, Row(Section(design, "### Sword (", "### Axe ("), "Light 1 right Oberhau"),
            Row(spec, "Sword_Light1_Oberhau"), swordSec);
        CheckAttack(axe, Row(Section(design, "### Axe (", "### Bow"), "Heavy overhead cleave"),
            Row(spec, "Axe_Heavy_Overhead"), axeSec);

        Eq(sword.rootMotionDistance, .6f, "sword step is 0.6 m");
        Check(!sword.breaksGuard, "sword does not break guard");
        Check(axe.breaksGuard && axe.weapon == WeaponKind.Axe && axe.strength == AttackStrength.Heavy, "axe heavy breaks guard");
        Eq(sword.TotalFrames, 30, "sword 30 frames");
        Eq(axe.TotalFrames, 74, "axe 74 frames");
        Window(Line(swordSec, "- **Cancels:**"), "**Combo", sword.startupFrames + sword.activeFrames + sword.comboWindowStart,
            sword.TotalFrames, "sword combo");
        Eq(sword.animationIndex, 0, "sword AttackIndex");
        Eq(axe.animationIndex, 1, "axe AttackIndex");

        Eq(CombatPresetValues.SwordLight1.StepDistance, sword.rootMotionDistance, "sword constant step");
        Eq(CombatPresetValues.SwordLight1.Total, sword.TotalFrames, "sword constant total");
        Eq(CombatPresetValues.SwordLight1.DodgeStart, 22, "sword dodge frame");
        Eq(CombatPresetValues.AxeHeavyOverhead.Total, axe.TotalFrames, "axe constant total");
        Eq(CombatPresetValues.AxeHeavyOverhead.DodgeStart, 55, "axe dodge frame");

        BowCheck("Bow_EnterAim", bow.enterAimFrames, spec);
        BowCheck("Bow_Nock", bow.nockFrames, spec);
        BowCheck("Bow_Draw", bow.fullDrawFrames, spec);
        BowCheck("Bow_Hold", CombatPresetValues.Bow.HoldLoop, spec);
        BowCheck("Bow_Release", bow.releaseFrames + bow.followThroughFrames, spec);
        BowCheck("Bow_ExitAim", bow.exitAimFrames, spec);
        string[] shot = Row(design, "Full draw");
        Eq(bow.fullDrawFrames, Num(shot[1]), "bow draw design");
        Eq(bow.fullDrawFrames, 48, "bow full draw 48");
        Eq(bow.fullDrawDamage, Num(shot[2]), "bow damage");
        Eq(bow.fullDrawPoiseDamage, Num(shot[3]), "bow poise damage");
        Eq(bow.maxArrowSpeed, Num(shot[4]), "bow max speed");
        Eq(bow.minArrowSpeed, Num(Row(design, "Partial (")[4]), "bow min speed");

        WeaponDefinition sw = new WeaponDefinition(), aw = new WeaponDefinition(), bw = new WeaponDefinition();
        CombatPresetValues.ApplySwordWeapon(sw, sword);
        CombatPresetValues.ApplyAxeWeapon(aw, axe);
        CombatPresetValues.ApplyBowWeapon(bw, bow);
        string[] labels = { "Startup", "Perfect parry", "Normal parry window", "Recovery on whiff", "Recovery on successful parry" };
        int[] s = { sw.parryStartupFrames, sw.perfectParryFrames, sw.normalParryFrames, sw.parryWhiffRecoveryFrames, sw.parrySuccessRecoveryFrames };
        int[] x = { aw.parryStartupFrames, aw.perfectParryFrames, aw.normalParryFrames, aw.parryWhiffRecoveryFrames, aw.parrySuccessRecoveryFrames };
        string parries = Section(design, "## 7. Parry", "## 8. Dodge");
        for (int i = 0; i < labels.Length; i++)
        {
            string[] r = Row(parries, labels[i]);
            Eq(s[i], ParryValue(r[1]), "sword parry " + labels[i]);
            Eq(x[i], ParryValue(r[2]), "axe parry " + labels[i]);
        }
        Check(ReferenceEquals(sw.lightCombo[0], sword), "sword links light 1");
        Check(ReferenceEquals(aw.heavy, axe), "axe links heavy");
        Check(ReferenceEquals(bw.bowDefinition, bow), "bow links bow definition");
        Check(sw.kind == WeaponKind.Sword && aw.kind == WeaponKind.Axe && bw.kind == WeaponKind.Bow, "weapon kinds");
        Check(sw.handSocket == "Hand_Prop_R" && aw.handSocket == "Hand_Prop_R" && bw.handSocket == "Hand_Prop_L", "hand sockets");
        Check(sw.stowedSocket == "Spine_Back_Prop" && aw.stowedSocket == "Spine_Back_Prop" && bw.stowedSocket == "Spine_Back_Prop", "stowed sockets");
        Check(!bw.canParry && sw.canParry && aw.canParry, "parry availability");
        Check(bw.handSocketLocalPosition == UnityEngine.Vector3.zero && bw.handSocketLocalEulerAngles == UnityEngine.Vector3.zero, "bow attaches with identity");
        Check(sw.handSocketLocalPosition == UnityEngine.Vector3.zero && sw.handSocketLocalEulerAngles == UnityEngine.Vector3.zero, "sword attaches with identity");
        Check(aw.handSocketLocalPosition == UnityEngine.Vector3.zero && aw.handSocketLocalEulerAngles == UnityEngine.Vector3.zero, "axe attaches with identity");
        Eq(bow.stringRestLocal.x, .17f, "string on socket +X");
        Eq(bow.stringRestLocal.y, 0f, "string rest y");
        Eq(bow.stringRestLocal.z, 0f, "string rest z");
        Eq(bow.arrowRestLocal.x, 0f, "arrow rest x");
        Eq(bow.arrowRestLocal.y, -.035f, "arrow rest left of riser");
        Eq(bow.arrowRestLocal.z, 0f, "arrow rest z");
        BowStringRig rig = new BowStringRig();
        Check(rig.defaultStringRestLocal == bow.stringRestLocal, "string rig default string rest");
        Check(rig.defaultArrowRestLocal == bow.arrowRestLocal, "string rig default arrow rest");
        Eq(bow.referenceAnchorCharacter.x, .235f, "superseded/provisional bow anchor character x");
        Eq(bow.referenceAnchorCharacter.y, 1.565f, "superseded/provisional bow anchor character y");
        Eq(bow.referenceAnchorCharacter.z, .11f, "superseded/provisional bow anchor character z");
        Eq(bow.referenceMidDrawRightOffset, .035f, "superseded/provisional bow mid-draw offset to character right");
        BowDefinition defaultBow = new BowDefinition();
        Check(defaultBow.referenceAnchorCharacter == bow.referenceAnchorCharacter
            && defaultBow.referenceMidDrawRightOffset == bow.referenceMidDrawRightOffset, "bow definition default superseded/provisional anchor matches preset");
        Check(spec.Contains("**(+0.235, 1.565, +0.11)**"), "spec retains superseded/provisional bow anchor");
        UnityEngine.Vector3 anchorLocal = new UnityEngine.Vector3(.62f - bow.referenceAnchorCharacter.z,
            bow.referenceAnchorCharacter.x + .03f, bow.referenceAnchorCharacter.y - 1.55f);
        Check(spec.Contains("provisional — pending Jesse approval of side-on poses"), "spec marks bow anchor provisional");
        Check(CombatPresetValues.Bow.AnchorStatus == "provisional — pending Jesse approval of side-on poses", "preset marks bow anchor provisional");
        Eq(rig.maxDrawLength, .65f, "rig default max draw from rest");
        Eq(rig.maxDrawFromGrip, .80f, "rig default max draw from grip");
        Eq(bow.maxDrawLength, .65f, "preset max draw from rest");
        Eq(bow.maxDrawFromGrip, .80f, "preset max draw from grip");
        Eq(defaultBow.maxDrawLength, .65f, "bow definition default max draw from rest");
        Eq(defaultBow.maxDrawFromGrip, .80f, "bow definition default max draw from grip");
        Eq(rig.outOfPlaneWarningDistance, .03f, "out-of-plane warning threshold");
        Eq(anchorLocal.x, .51f, "superseded/provisional bow anchor local x");
        Eq(anchorLocal.y, .265f, "superseded/provisional bow anchor local y");
        Eq(anchorLocal.z, .015f, "superseded/provisional bow anchor local z");
        Check(UnityEngine.Vector3.Distance(anchorLocal, bow.stringRestLocal) <= rig.maxDrawLength, "superseded/provisional anchor within max draw from rest");
        Check(anchorLocal.x <= rig.maxDrawFromGrip, "superseded/provisional anchor within max draw from grip");

        string[] clips = {
            sword.animationClipName, axe.animationClipName, bow.drawReleaseClipName, bow.enterAimClipName,
            bow.nockClipName, bow.drawClipName, bow.holdClipName, bow.releaseClipName, bow.exitAimClipName,
            CombatPresetValues.OtherClips.DashForward, CombatPresetValues.OtherClips.DashBack,
            CombatPresetValues.OtherClips.DashLeft, CombatPresetValues.OtherClips.DashRight,
            CombatPresetValues.OtherClips.HitReaction
        };
        int[] lengths = {
            sword.TotalFrames, axe.TotalFrames,
            bow.AimToFullDrawFrames + bow.releaseFrames + bow.followThroughFrames + bow.exitAimFrames,
            bow.enterAimFrames, bow.nockFrames, bow.fullDrawFrames, CombatPresetValues.Bow.HoldLoop,
            bow.releaseFrames + bow.followThroughFrames, bow.exitAimFrames,
            15, 15, 15, 15, CombatPresetValues.OtherClips.HitReactionFrames
        };
        string notesPath = Path.Combine(root, "art/anim/ANIM_NOTES.md");
        if (File.Exists(notesPath))
        {
            string notes = File.ReadAllText(notesPath);
            for (int i = 0; i < clips.Length; i++)
                Eq(lengths[i], Num(Row(notes, clips[i] + ".fbx")[1]), "delivered clip " + clips[i]);
        }

#if UNITY_EDITOR
        var db = UnityEditor.AssetDatabase.Assets;
        ClankerStudios.DarkPaladin.Combat.Editor.CombatAssetPresets.CreatePipelineTestAssets();
        Check(db.Count == 6, "editor creates six assets");
        string p = ClankerStudios.DarkPaladin.Combat.Editor.CombatAssetPresets.SwordLight1Path;
        AttackDefinition first = UnityEditor.AssetDatabase.LoadAssetAtPath<AttackDefinition>(p);
        first.rootMotionDistance = .5f;
        ClankerStudios.DarkPaladin.Combat.Editor.CombatAssetPresets.CreatePipelineTestAssets();
        AttackDefinition second = UnityEditor.AssetDatabase.LoadAssetAtPath<AttackDefinition>(p);
        Check(db.Count == 6 && UnityEditor.AssetDatabase.Created == 6, "editor rerun creates no duplicates");
        Check(ReferenceEquals(first, second), "editor rerun keeps asset identity");
        Eq(second.rootMotionDistance, .6f, "editor rerun restores values");
        BowDefinition presetBow = (BowDefinition)db[ClankerStudios.DarkPaladin.Combat.Editor.CombatAssetPresets.BowPath];
        Check(presetBow.referenceAnchorCharacter == bow.referenceAnchorCharacter
            && presetBow.referenceMidDrawRightOffset == bow.referenceMidDrawRightOffset, "editor bow asset has superseded/provisional anchor");
        Eq(presetBow.maxDrawLength, .65f, "editor bow asset max draw from rest");
        Eq(presetBow.maxDrawFromGrip, .80f, "editor bow asset max draw from grip");
        presetBow.referenceAnchorCharacter = UnityEngine.Vector3.zero;
        ClankerStudios.DarkPaladin.Combat.Editor.CombatAssetPresets.CreatePipelineTestAssets();
        Check(presetBow.referenceAnchorCharacter == bow.referenceAnchorCharacter, "editor restores superseded/provisional anchor");
#endif

        Console.WriteLine((failures == 0 ? "PASS" : "FAIL") + ": " + checks + " checks, " + failures + " failures");
        return failures == 0 ? 0 : 1;
    }

    static void BowCheck(string clip, int actual, string spec)
    {
        Eq(actual, Num(Row(spec, clip)[1]), clip);
    }
}
