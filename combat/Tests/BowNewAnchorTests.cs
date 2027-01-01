using System;
using ClankerStudios.DarkPaladin.Combat;

public static partial class BowLimbSolverTests
{
    // Superseded/provisional regression samples from Epsilon's art commit fd7b00b (combat b171b9f).
    // Provisional — pending Jesse approval of side-on poses.
    static BowPoint NewAnchorPath(float t)
    {
        // Unity character space; character +X (right) is bow-local +Y, character +Y is bow-local +Z,
        // and character -Z is bow-local +X.
        float cx = -0.03f + (0.235f - (-0.03f)) * t + 0.035f * 4f * t * (1f - t);
        float cy = 1.55f + (1.565f - 1.55f) * t;
        float cz = 0.45f + (0.11f - 0.45f) * t;
        return new BowPoint(0.62f - cz, cx - (-0.03f), cy - 1.55f);
    }

    static void NewAnchorTests()
    {
        BowLimbGeometry root = BowLimbGeometry.CreateDefault();
        float maxFlex = 68.8f * (float)Math.PI / 180f;
        float[] expected = { 0f, 0.943f, 3.064f, 5.729f, 8.614f, 11.550f, 14.442f, 17.239f, 19.914f };
        BowPoint full = new BowPoint(0.51f, 0.265f, 0.015f);
        Check(Len(NewAnchorPath(1f), full) < 1e-6f, "superseded/provisional anchor converts to bow-local nock");
        Check(Len(NewAnchorPath(0f), root.nockRest) < 1e-6f, "superseded/provisional draw path starts at rest");
        Check(Math.Abs(NewAnchorPath(0.5f).y - Lerp(root.nockRest, full, 0.5f).y - 0.035f) < 1e-6f, "superseded/provisional draw path bows 3.5 cm at mid-draw");

        for (int mode = 0; mode < 2; mode++)
        {
            BowLimbGeometry g;
            BowFrame f = BowFrame.Capture(root, mode == 0, false, out g);
            string label = mode == 0 ? "superseded/provisional curved draw [rigged]" : "superseded/provisional curved draw [fallback]";
            float worst = 0f, maxFromRest = 0f, prev = -1f;
            for (int k = 0; k <= 96; k++)
            {
                BowPoint hand = NewAnchorPath(k / 96f);
                BowSolveResult r = BowLimbSolver.SolveDraw(g, f.ToLocal(hand), 0.65f, 0.80f, maxFlex);
                BowSolveResult rr = f.FromLocal(r);
                float err = Math.Abs(Len(rr.topTip, rr.nock) + Len(rr.nock, rr.bottomTip) - 1.44f);
                worst = Math.Max(worst, err);
                maxFromRest = Math.Max(maxFromRest, Len(hand, root.nockRest));
                Check(err <= 1e-4f, label + " sample " + k + " conserves length, error " + err);
                Check(!r.clamped && r.gap < 1e-6f && Len(rr.nock, hand) < 1e-6f, label + " sample " + k + " unclamped with no hand gap");
                Check(Len(hand, root.nockRest) <= 0.65f && hand.x <= 0.80f, label + " sample " + k + " within draw limits");
                Check(r.flex >= prev - 1e-6f, label + " sample " + k + " flex monotonic");
                prev = r.flex;
                if (k % 12 == 0)
                    Check(Math.Abs(r.flex * 180f / (float)Math.PI - expected[k / 12]) < 0.01f,
                        label + " frame " + k / 2 + " bend " + (r.flex * 180f / (float)Math.PI) + " vs " + expected[k / 12]);
            }

            // Hold breathing moves the bow hand by +/-3 mm vertically.
            for (int sign = -1; sign <= 1; sign += 2)
            {
                BowPoint h = full + new BowPoint(0f, 0f, sign * 0.003f);
                BowSolveResult r = BowLimbSolver.SolveDraw(g, f.ToLocal(h), 0.65f, 0.80f, maxFlex);
                Check(!r.clamped && r.gap < 1e-6f && Math.Abs(r.stringLength - 1.44f) <= 1e-4f, label + " hold breathing " + sign);
            }

            BowSolveResult start = BowLimbSolver.SolveDraw(g, f.ToLocal(full), 0.65f, 0.80f, maxFlex);
            for (int k = 0; k <= 28; k++)
            {
                for (int table = 0; table < 2; table++)
                {
                    BowSolveResult r = BowLimbSolver.SolveReleaseAtTime(g, start.nock, start.flex, k / 120f, maxFlex,
                        BowLimbSolver.DefaultSpringFrequencyHz, BowLimbSolver.DefaultSpringDampingRatio,
                        BowLimbSolver.DefaultReboundSpeedRatio, table == 1);
                    Check(Math.Abs(r.stringLength - 1.44f) <= 1e-4f, label + " release sample " + k + " conserves length");
                }
            }
            Console.WriteLine(label + ": worst length error " + worst.ToString("E2") + " m, max draw from rest " + maxFromRest.ToString("F4")
                + " m, full-draw flex " + (start.flex * 180f / (float)Math.PI).ToString("F3") + " deg, gap " + start.gap.ToString("E2"));
        }
    }
}
