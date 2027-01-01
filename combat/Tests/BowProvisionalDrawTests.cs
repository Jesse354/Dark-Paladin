using System;
using ClankerStudios.DarkPaladin.Combat;

public static partial class BowLimbSolverTests
{
    // Provisional — pending Jesse approval of side-on poses.
    // Generic in-plane full-draw sample, about 0.73 m from the grip. Not an approved anchor.
    static void ProvisionalDrawTests()
    {
        BowLimbGeometry root = BowLimbGeometry.CreateDefault();
        BowPoint full = new BowPoint(0.73f, 0f, 0f);
        float maxFlex = 68.8f * (float)Math.PI / 180f;
        BowPoint[] samples = {
            full,
            new BowPoint(0.76f, 0f, 0f),       // +3 cm toward the archer
            new BowPoint(0.73f, 0.03f, 0f),    // +3 cm lateral
            new BowPoint(0.73f, -0.03f, 0f),
            new BowPoint(0.73f, 0f, 0.03f),
            new BowPoint(0.73f, 0f, -0.03f)
        };

        for (int mode = 0; mode < 2; mode++)
        {
            BowLimbGeometry g;
            BowFrame f = BowFrame.Capture(root, mode == 0, false, out g);
            string label = mode == 0 ? "provisional in-plane draw [rigged]" : "provisional in-plane draw [fallback]";

            for (int k = 0; k <= 48; k++)
            {
                BowPoint hand = Lerp(root.nockRest, full, k / 48f);
                BowSolveResult r = BowLimbSolver.SolveDraw(g, f.ToLocal(hand), 0.65f, 0.80f, maxFlex);
                Check(!r.clamped && Len(f.FromLocal(r.nock), hand) < 1e-6f && r.gap < 1e-6f, label + " draw " + k + " unclamped, no gap");
                Check(Math.Abs(r.stringLength - 1.44f) <= 1e-4f, label + " draw " + k + " conserves length");
            }

            for (int i = 0; i < samples.Length; i++)
            {
                BowPoint h = samples[i];
                BowSolveResult r = BowLimbSolver.SolveDraw(g, f.ToLocal(h), 0.65f, 0.80f, maxFlex);
                BowSolveResult rr = f.FromLocal(r);
                Check(!r.clamped && r.gap < 1e-6f && Len(rr.nock, h) < 1e-6f, label + " sample " + i + " unclamped, no gap");
                Check(Math.Abs(Len(rr.topTip, rr.nock) + Len(rr.nock, rr.bottomTip) - 1.44f) <= 1e-4f, label + " sample " + i + " conserves length");
                Check(Len(h, root.nockRest) <= 0.65f && h.x <= 0.80f, label + " sample " + i + " within limits");
                if (mode == 0)
                    Console.WriteLine(label + ": nock " + h + ", from rest " + Len(h, root.nockRest).ToString("F4")
                        + " m, bend " + (r.flex * 180f / (float)Math.PI).ToString("F3") + " deg, length " + r.stringLength.ToString("F5")
                        + " m, gap " + r.gap.ToString("F5"));
            }

            BowSolveResult start = BowLimbSolver.SolveDraw(g, f.ToLocal(full), 0.65f, 0.80f, maxFlex);
            Check(Math.Abs(start.flex * 180f / (float)Math.PI - 24.593f) < 0.01f, label + " full-draw bend");

            float[] table = { 0, 0, 0, 4f, 2.5f, 0f, 2f, 1.1f, 0f, 0.9f, 0.4f, 0f, 0.2f, 0f, 0f };
            float worst = 0f;
            for (int k = 0; k <= 28; k++)
            {
                for (int modeRelease = 0; modeRelease < 2; modeRelease++)
                {
                    BowSolveResult r = BowLimbSolver.SolveReleaseAtTime(g, start.nock, start.flex, k / 120f, maxFlex,
                        BowLimbSolver.DefaultSpringFrequencyHz, BowLimbSolver.DefaultSpringDampingRatio,
                        BowLimbSolver.DefaultReboundSpeedRatio, modeRelease == 1);
                    Check(Math.Abs(r.stringLength - 1.44f) <= 1e-4f, label + " release " + k + " conserves length");
                    if (k % 2 == 0 && k >= 4)
                    {
                        float d = r.flex * 180f / (float)Math.PI;
                        float err = Math.Abs(d - table[k / 2]);
                        if (modeRelease == 0) worst = Math.Max(worst, err);
                        Check(err <= (modeRelease == 0 ? 0.4f : 0.02f), label + " release frame " + k / 2 + ": " + d + " vs " + table[k / 2]);
                    }
                }
            }
            if (mode == 0)
            {
                float first = BowLimbSolver.ReboundAngle(start.flex, 3f / 60f, BowLimbSolver.DefaultSpringFrequencyHz,
                    BowLimbSolver.DefaultSpringDampingRatio, BowLimbSolver.DefaultReboundSpeedRatio, false) * 180f / (float)Math.PI;
                Console.WriteLine("provisional release: frame 3 " + first.ToString("F3") + " deg, worst error " + worst.ToString("F3") + " deg");
            }

            BowPoint inPlane = f.ToLocal(full);
            BowPoint left = f.ToLocal(full + new BowPoint(0f, -0.031f, 0f));
            BowPoint right = f.ToLocal(full + new BowPoint(0f, 0.031f, 0f));
            Check(Math.Abs(BowLimbSolver.OutOfPlane(g, inPlane)) < 1e-5f, label + " in-plane nock has no out-of-plane offset");
            Check(BowLimbSolver.OutOfPlane(g, left) < -BowLimbSolver.DefaultOutOfPlaneWarning, label + " detects negative out-of-plane offset");
            Check(BowLimbSolver.OutOfPlane(g, right) > BowLimbSolver.DefaultOutOfPlaneWarning, label + " detects positive out-of-plane offset");
        }
    }
}
