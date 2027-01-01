using System;
using ClankerStudios.DarkPaladin.Combat;

// Standalone solver test for the constant-length bowstring (Jesse's limb-bend rule, Jan 1, 2027).
public static partial class BowLimbSolverTests
{
    static int checks, failures;

    static void Check(bool ok, string what)
    {
        checks++;
        if (!ok) { failures++; Console.Error.WriteLine("FAIL: " + what); }
    }

    static BowPoint Lerp(BowPoint a, BowPoint b, float t)
    {
        return new BowPoint(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
    }

    static float Len(BowPoint a, BowPoint b) { return BowPoint.Distance(a, b); }

    static void Run(string label, BowLimbGeometry g, BowPoint full)
    {
        float L = g.stringLength;
        float maxFlex = 68.8f * (float)Math.PI / 180f;
        float maxFromRest = 0.55f, maxFromGrip = 0.72f;
        float prevFlex = -1f, prevTipX = -999f, prevTipZ = 999f;
        float worst = 0f;
        for (int i = 0; i <= 100; i++)
        {
            float f = i / 100f;
            BowPoint hand = Lerp(g.nockRest, full, f);
            BowSolveResult r = BowLimbSolver.SolveDraw(g, hand, maxFromRest, maxFromGrip, maxFlex);
            float err = Math.Abs(r.stringLength - L);
            worst = Math.Max(worst, err);
            Check(err <= 1e-4f, label + " draw " + f + " conserves length, error " + err);
            Check(Math.Abs(Len(r.topTip, r.nock) + Len(r.nock, r.bottomTip) - L) <= 1e-4f, label + " draw " + f + " measured length");
            Check(r.flex >= prevFlex - 1e-6f, label + " draw " + f + " flex monotonic (" + r.flex + " after " + prevFlex + ")");
            Check(r.topTip.x >= prevTipX - 1e-6f, label + " draw " + f + " top tip moves toward +X");
            Check(!r.clamped, label + " draw " + f + " not clamped");
            Check(Len(r.nock, hand) < 1e-6f, label + " draw " + f + " nock on the hand");
            Check(Math.Abs(r.topTip.x - r.bottomTip.x) < 1e-6f && Math.Abs(r.topTip.z + r.bottomTip.z) < 1e-6f && Math.Abs(r.topTip.y - r.bottomTip.y) < 1e-6f,
                label + " draw " + f + " symmetric tips");
            Check(Math.Abs(r.topMid.x - r.bottomMid.x) < 1e-6f && Math.Abs(r.topMid.z + r.bottomMid.z) < 1e-6f, label + " draw " + f + " symmetric mids");
            if (i > 0) Check(r.topTip.x > prevTipX || f < 0.05f, label + " draw " + f + " tip x increases");
            Check(r.topTip.z <= prevTipZ + 1e-6f, label + " draw " + f + " tip moves inward");
            prevFlex = r.flex; prevTipX = r.topTip.x; prevTipZ = r.topTip.z;
        }
        Console.WriteLine(label + ": worst draw length error " + worst.ToString("E2") + " m, full-draw flex " + (prevFlex * 180f / (float)Math.PI).ToString("F3") + " deg");

        BowSolveResult rest = BowLimbSolver.SolveDraw(g, g.nockRest, maxFromRest, maxFromGrip, maxFlex);
        Check(rest.flex == 0f, label + " rest flex is 0");
        Check(Len(rest.nock, g.nockRest) < 1e-6f, label + " rest nock at brace");
        Check(Len(rest.topTip, g.topTip) < 1e-6f && Len(rest.bottomTip, g.bottomTip) < 1e-6f, label + " rest tips at brace");

        // Past max draw: clamp along the line and report the gap.
        BowPoint far = Lerp(g.nockRest, full, 2.5f);
        BowSolveResult c = BowLimbSolver.SolveDraw(g, far, maxFromRest, maxFromGrip, maxFlex);
        Check(c.clamped && c.gap > 0.01f, label + " far hand is clamped with a gap");
        Check(Math.Abs(c.stringLength - L) <= 1e-4f, label + " clamped solve conserves length");
        Check(Len(c.nock, g.nockRest) <= maxFromRest + 1e-4f, label + " clamped nock within max draw");
        BowPoint dir = far - g.nockRest;
        BowPoint moved = c.nock - g.nockRest;
        float cross = Math.Abs(dir.x * moved.y - dir.y * moved.x) + Math.Abs(dir.x * moved.z - dir.z * moved.x);
        Check(cross < 1e-5f, label + " clamped nock stays on the line to the hand");

        // Release: spring drives the bend, nock rides the taut string back to brace.
        BowSolveResult fullDraw = BowLimbSolver.SolveDraw(g, full, maxFromRest, maxFromGrip, maxFlex);
        BowPoint relDir = fullDraw.nock - g.nockRest;
        float worstRel = 0f;
        bool sawRebound = false, wasRest = false;
        for (int i = 0; i <= 60; i++)
        {
            float time = i / 120f;
            float x = BowLimbSolver.Spring(fullDraw.flex, 0f, time, 18f, 0.35f);
            float flex = Math.Abs(x);
            if (x < 0f) sawRebound = true;
            BowSolveResult r = BowLimbSolver.SolveRelease(g, flex, relDir, 1.5f);
            float err = Math.Abs(r.stringLength - L);
            worstRel = Math.Max(worstRel, err);
            Check(err <= 1e-4f, label + " release t=" + time + " conserves length, error " + err);
            Check(r.flex >= 0f, label + " release flex never past brace");
            float nd = Len(r.nock, g.nockRest);
            if (flex < 1e-6f) { Check(nd < 1e-5f, label + " release at zero flex returns nock to brace"); wasRest = true; }
            Check(r.nock.x >= g.nockRest.x - 1e-6f, label + " release nock stays on archer side");
        }
        Check(sawRebound, label + " underdamped spring rebounds");
        Check(wasRest, label + " release passes through brace");
        BowSolveResult end = BowLimbSolver.SolveRelease(g, 0f, relDir, 1.5f);
        Check(Len(end.nock, g.nockRest) < 1e-6f && Len(end.topTip, g.topTip) < 1e-6f, label + " release ends at brace");
        Console.WriteLine(label + ": worst release length error " + worstRel.ToString("E2") + " m");
    }

    static int Main()
    {
        BowLimbGeometry g = BowLimbGeometry.CreateDefault();
        Check(Math.Abs(g.stringLength - 1.44f) < 1e-6f, "default rest string length 1.44 m");
        Check(Math.Abs(g.nockRest.x - 0.17f) < 1e-6f, "brace height 0.17 m");
        BowPoint full = new BowPoint(0.59f, 0.145f, 0.015f); // Legacy regression sample: superseded anchor (+0.115, 1.565, +0.03). Current anchor is tested in NewAnchorTests.
        Run("rigged", g, full);

        // Fallback: virtual tips from tip helpers at the default positions must match the rigged chain.
        BowLimbGeometry v = BowLimbGeometry.CreateVirtual(new BowPoint(0, 0, 0), new BowPoint(0.17f, 0, 0),
            new BowPoint(0.17f, 0, 0.72f), new BowPoint(0.17f, 0, -0.72f), BowLimbSolver.DefaultInnerWeight);
        Check(Len(v.topBase, g.topBase) < 1e-6f && Len(v.topMid, g.topMid) < 1e-6f && Len(v.bottomMid, g.bottomMid) < 1e-6f && Len(v.bottomBase, g.bottomBase) < 1e-6f,
            "fallback virtual chain matches Epsilon's limb joints");
        Run("fallback", v, full);

        // Straight-back draw along +X up to 0.72 m from the grip.
        Run("straight", g, new BowPoint(0.72f, 0f, 0f));

        // Legacy regression only: Epsilon's published solve samples for the superseded anchor (outer bend in degrees).
        float[] expected = { 0f, 0.674f, 2.248f, 4.339f, 6.767f, 9.437f, 12.300f, 15.329f, 18.514f };
        for (int i = 0; i <= 8; i++)
        {
            BowPoint n = Lerp(g.nockRest, full, i / 8f);
            BowSolveResult r = BowLimbSolver.SolveDraw(g, n, 0.55f, 0.72f, 1.2f);
            float deg = r.flex * 180f / (float)Math.PI;
            Check(Math.Abs(deg - expected[i]) < 0.01f, "legacy anchor: matches old bow_rig.py sample " + i + "/8: " + deg + " vs " + expected[i]);
        }

        // Spring limits.
        Check(Math.Abs(BowLimbSolver.Spring(0.3f, 0f, 0f, 18f, 0.35f) - 0.3f) < 1e-6f, "spring starts at release bend");
        Check(Math.Abs(BowLimbSolver.Spring(0.3f, 0f, 2f, 18f, 0.35f)) < 1e-4f, "spring settles");
        Check(Math.Abs(BowLimbSolver.Spring(0.3f, 0f, 0.5f, 18f, 1f)) < 0.3f && BowLimbSolver.Spring(0.3f, 0f, 0.5f, 18f, 1f) > 0f, "critical spring decays without crossing");

        FrameTests();
        NewAnchorTests();
        ProvisionalDrawTests();

        Console.WriteLine((failures == 0 ? "PASS" : "FAIL") + ": " + checks + " checks, " + failures + " failures");
        return failures == 0 ? 0 : 1;
    }
}
