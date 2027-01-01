using System;
using ClankerStudios.DarkPaladin.Combat;

public static partial class BowLimbSolverTests
{
    struct Q
    {
        public double x, y, z, w;
        public Q(double x, double y, double z, double w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Q Identity { get { return new Q(0, 0, 0, 1); } }
        public static Q Axis(double x, double y, double z, double degrees)
        {
            double n = Math.Sqrt(x * x + y * y + z * z), h = degrees * Math.PI / 360.0;
            return new Q(x / n * Math.Sin(h), y / n * Math.Sin(h), z / n * Math.Sin(h), Math.Cos(h));
        }
        public static Q operator *(Q a, Q b)
        {
            return new Q(
                a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
                a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
                a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w,
                a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        }
        public Q Inv { get { return new Q(-x, -y, -z, w); } }
        public BowPoint Apply(BowPoint p)
        {
            Q r = this * new Q(p.x, p.y, p.z, 0) * Inv;
            return new BowPoint((float)r.x, (float)r.y, (float)r.z);
        }
    }

    // Simulates Unity's transform hierarchy beneath the bow root.
    class Hierarchy
    {
        public int[] parent = { -1, 0, 1, 2, 0, 4, 5, 0 };
        public BowPoint[] localPos = new BowPoint[8];
        public Q[] localRot = new Q[8];
        public Q[] restLocalRot = new Q[8];
        public BowPoint[] worldPos = new BowPoint[8];
        public Q[] worldRot = new Q[8];
        public Q rootRot;
        public BowPoint rootPos;
        public const int Grip = 0, T1 = 1, T2 = 2, TT = 3, B1 = 4, B2 = 5, BT = 6, Nock = 7;

        public Hierarchy(BowLimbGeometry g, Q imported, bool rolls, Q rootRotation, BowPoint rootPosition)
        {
            rootRot = rootRotation; rootPos = rootPosition;
            BowPoint[] pts = { g.grip, g.topBase, g.topMid, g.topTip, g.bottomBase, g.bottomMid, g.bottomTip, g.nockRest };
            Q[] wr = new Q[8];
            BowPoint[] wp = new BowPoint[8];
            for (int i = 0; i < 8; i++)
            {
                Q roll = rolls ? Q.Axis(1 + i, 2 - i * .3, 3 + i * .7, 17 + 31 * i) : Q.Identity;
                wr[i] = imported * roll;
                wp[i] = imported.Apply(pts[i]);
                int p = parent[i];
                if (p < 0) { localPos[i] = wp[i]; localRot[i] = wr[i]; }
                else
                {
                    localPos[i] = wr[p].Inv.Apply(wp[i] - wp[p]);
                    localRot[i] = wr[p].Inv * wr[i];
                }
                restLocalRot[i] = localRot[i];
            }
            Update();
        }

        public void Update()
        {
            for (int i = 0; i < 8; i++)
            {
                int p = parent[i];
                Q pr = p < 0 ? rootRot : worldRot[p];
                BowPoint pp = p < 0 ? rootPos : worldPos[p];
                worldPos[i] = pp + pr.Apply(localPos[i]);
                worldRot[i] = pr * localRot[i];
            }
        }

        public BowPoint Root(BowPoint world) { return rootRot.Inv.Apply(world - rootPos); }
        public BowPoint World(BowPoint root) { return rootPos + rootRot.Apply(root); }

        public BowLimbGeometry Read()
        {
            BowLimbGeometry g = new BowLimbGeometry();
            g.grip = Root(worldPos[Grip]);
            g.nockRest = Root(worldPos[Nock]);
            g.topBase = Root(worldPos[T1]); g.topMid = Root(worldPos[T2]); g.topTip = Root(worldPos[TT]);
            g.bottomBase = Root(worldPos[B1]); g.bottomMid = Root(worldPos[B2]); g.bottomTip = Root(worldPos[BT]);
            g.innerWeight = BowLimbSolver.DefaultInnerWeight;
            return g;
        }

        public void Pose(BowFrame f, float theta)
        {
            for (int i = 0; i < 8; i++) localRot[i] = restLocalRot[i];
            Update();
            BowPoint axis = rootRot.Apply(f.bendAxis);
            axis = axis * (1f / (float)Math.Sqrt(BowPoint.Dot(axis, axis)));
            int[] ids = { T1, T2, B1, B2 };
            float[] angles = {
                theta * BowLimbSolver.DefaultInnerWeight * f.topSign, theta * f.topSign,
                theta * BowLimbSolver.DefaultInnerWeight * f.bottomSign, theta * f.bottomSign
            };
            Q[] before = new Q[4];
            for (int k = 0; k < 4; k++) before[k] = worldRot[ids[k]];
            for (int k = 0; k < 4; k++)
            {
                int i = ids[k], p = parent[i];
                Q desired = Q.Axis(axis.x, axis.y, axis.z, angles[k] * 180.0 / Math.PI) * before[k];
                localRot[i] = worldRot[p].Inv * desired;
                Update();
            }
        }
    }

    static void RunRotated(string label, Q imported, bool rolls, Q rootRotation, bool rigged)
    {
        BowLimbGeometry def = BowLimbGeometry.CreateDefault();
        Hierarchy h = new Hierarchy(def, imported, rolls, rootRotation, new BowPoint(3f, -2f, 5f));
        BowLimbGeometry root = h.Read();
        BowLimbGeometry g;
        BowFrame f = BowFrame.Capture(root, rigged, false, out g);
        Check(f.isDerived && string.IsNullOrEmpty(f.warning), label + " frame derived");
        Check(Math.Abs(g.stringLength - def.stringLength) < 1e-5f, label + " rest length");

        BowPoint archer = root.nockRest - root.grip;
        archer = archer * (1f / (float)Math.Sqrt(BowPoint.Dot(archer, archer)));
        BowPoint up = root.topTip - root.bottomTip;
        up = up * (1f / (float)Math.Sqrt(BowPoint.Dot(up, up)));

        // Several live hand positions, none tied to the animation anchor.
        BowPoint[] hands = {
            new BowPoint(0.17f, 0f, 0f),
            new BowPoint(0.30f, 0.02f, -0.01f),
            new BowPoint(0.48f, -0.10f, 0.03f),
            new BowPoint(0.64f, 0.08f, 0f),
            new BowPoint(0.95f, 0.05f, 0.02f)
        };
        foreach (BowPoint hand0 in hands)
        {
            BowSolveResult expected = BowLimbSolver.SolveDraw(def, hand0, 0.55f, 0.72f, 1.2f);
            BowSolveResult r = BowLimbSolver.SolveDraw(g, f.ToLocal(imported.Apply(hand0)), 0.55f, 0.72f, 1.2f);
            Check(Math.Abs(r.flex - expected.flex) < 0.0001f, label + " same flex as reference: " + r.flex + " vs " + expected.flex);
            Check(Math.Abs(r.gap - expected.gap) < 0.0001f && r.clamped == expected.clamped, label + " same clamp and gap");
            BowSolveResult rr = f.FromLocal(r);

            BowPoint top = rr.topTip, bottom = rr.bottomTip;
            if (rigged)
            {
                h.Pose(f, r.flex);
                Check(Len(h.Root(h.worldPos[Hierarchy.TT]), rr.topTip) < 0.0001f, label + " top bone matches solver");
                Check(Len(h.Root(h.worldPos[Hierarchy.BT]), rr.bottomTip) < 0.0001f, label + " bottom bone matches solver");
                Check(Len(h.Root(h.worldPos[Hierarchy.T2]), rr.topMid) < 0.0001f, label + " top middle bone matches solver");
                Check(Len(h.Root(h.worldPos[Hierarchy.B2]), rr.bottomMid) < 0.0001f, label + " bottom middle bone matches solver");
                top = h.Root(h.worldPos[Hierarchy.TT]);
                bottom = h.Root(h.worldPos[Hierarchy.BT]);

                // Applying the same pose twice must not accumulate rotation.
                h.Pose(f, r.flex);
                Check(Len(h.Root(h.worldPos[Hierarchy.TT]), rr.topTip) < 0.0001f, label + " repeated pose does not accumulate");
            }

            Check(Len(imported.Inv.Apply(top), expected.topTip) < 0.0001f, label + " same top tip as reference");
            Check(Len(imported.Inv.Apply(bottom), expected.bottomTip) < 0.0001f, label + " same bottom tip as reference");
            Check(Math.Abs(Len(top, rr.nock) + Len(rr.nock, bottom) - def.stringLength) < 1e-4f, label + " length conserved");

            if (r.flex > 0.001f)
            {
                Check(BowPoint.Dot(top - root.topTip, archer) > 0f, label + " top tip moves toward archer");
                Check(BowPoint.Dot(bottom - root.bottomTip, archer) > 0f, label + " bottom tip moves toward archer");
            }
            BowPoint t = top - root.grip, b = bottom - root.grip;
            Check(Math.Abs(BowPoint.Dot(t - b, archer)) < 0.0001f, label + " symmetric toward archer");
            Check(Math.Abs(BowPoint.Dot(t, up) + BowPoint.Dot(b, up)) < 0.0001f, label + " symmetric along limbs");
        }

        // Release in the derived frame.
        BowPoint release = f.ToLocal(imported.Apply(hands[3]));
        BowSolveResult start = BowLimbSolver.SolveDraw(g, release, 0.55f, 0.72f, 1.2f);
        for (int k = 0; k <= 28; k++)
        {
            float time = k / 120f;
            BowSolveResult r = BowLimbSolver.SolveReleaseAtTime(g, start.nock, start.flex, time, 1.2f,
                BowLimbSolver.DefaultSpringFrequencyHz, BowLimbSolver.DefaultSpringDampingRatio,
                BowLimbSolver.DefaultReboundSpeedRatio, false);
            BowSolveResult e = BowLimbSolver.SolveReleaseAtTime(def, hands[3], start.flex, time, 1.2f,
                BowLimbSolver.DefaultSpringFrequencyHz, BowLimbSolver.DefaultSpringDampingRatio,
                BowLimbSolver.DefaultReboundSpeedRatio, false);
            BowSolveResult rr = f.FromLocal(r);
            Check(Math.Abs(Len(rr.topTip, rr.nock) + Len(rr.nock, rr.bottomTip) - def.stringLength) <= 1e-4f, label + " release length conserved");
            Check(Len(imported.Inv.Apply(rr.nock), e.nock) < 0.0002f, label + " release same nock");
            if (rigged)
            {
                h.Pose(f, r.flex);
                Check(Len(h.Root(h.worldPos[Hierarchy.BT]), rr.bottomTip) < 0.0001f, label + " release bottom bone matches");
            }
        }
        if (rigged)
        {
            h.Pose(f, 0f);
            Check(Len(h.Root(h.worldPos[Hierarchy.TT]), root.topTip) < 0.00001f, label + " returns to brace");
        }
    }

    static void FrameTests()
    {
        Q blender = Q.Axis(1, 0, 0, -90);
        Q arbitrary = Q.Axis(0, 0, 1, 73) * Q.Axis(0, 1, 0, -41) * Q.Axis(1, 0, 0, 118);
        Q movingRoot = Q.Axis(0, 1, 0, 35) * Q.Axis(1, 0, 0, 20);
        foreach (bool rigged in new bool[] { true, false })
        {
            string mode = rigged ? " [rigged] " : " [fallback] ";
            RunRotated("identity" + mode, Q.Identity, false, Q.Identity, rigged);
            RunRotated("-90 X" + mode, blender, false, Q.Identity, rigged);
            RunRotated("-90 X rolls" + mode, blender, true, movingRoot, rigged);
            RunRotated("3-axis" + mode, arbitrary, false, Q.Identity, rigged);
            RunRotated("3-axis rolls" + mode, arbitrary, true, movingRoot, rigged);
            RunRotated("identity rolls" + mode, Q.Identity, true, movingRoot, rigged);
        }

        BowLimbGeometry d = BowLimbGeometry.CreateDefault();
        BowLimbGeometry g;
        BowFrame placeholder = BowFrame.Capture(d, false, false, out g);
        Check(placeholder.isDerived, "boneless placeholder derives frame from default geometry");
        Check(Len(g.topBase, placeholder.ToLocal(d.topBase)) < 1e-5f && Len(g.bottomMid, placeholder.ToLocal(d.bottomMid)) < 1e-5f,
            "boneless placeholder keeps default virtual joints");

        BowLimbGeometry degenerate = d;
        degenerate.nockRest = d.topTip * 0.2f;
        BowFrame bad = BowFrame.Capture(degenerate, true, false, out g);
        Check(!bad.isDerived && !string.IsNullOrEmpty(bad.warning), "nock on limb line falls back with warning");
        Check(Len(bad.bendAxis, new BowPoint(0, 1, 0)) < 1e-6f && Len(g.topTip, d.topTip) < 1e-6f, "degenerate fallback uses root axes");

        degenerate.nockRest = degenerate.grip;
        bad = BowFrame.Capture(degenerate, true, false, out g);
        Check(!bad.isDerived && !string.IsNullOrEmpty(bad.warning), "nock on grip falls back with warning");

        bad = BowFrame.Capture(d, false, true, out g);
        Check(!bad.isDerived && !string.IsNullOrEmpty(bad.warning), "missing bones fall back with warning");

        BowFrame line = BowFrame.Derive(d.grip, d.nockRest, d.grip, d.bottomTip);
        Check(line.isDerived && BowPoint.Dot(line.limbAxis, new BowPoint(0, 0, 1)) > 0.9f, "coincident top tip uses direction between tips");
        BowFrame none = BowFrame.Derive(d.grip, d.nockRest, d.grip, d.grip);
        Check(!none.isDerived && !string.IsNullOrEmpty(none.warning), "no limb direction falls back");

        // Epsilon's release keys are at 60 fps.
        float flex = BowLimbSolver.SolveDraw(d, new BowPoint(0.73f, 0f, 0f), 0.65f, 0.80f, 1.2f).flex;
        // ^ provisional in-plane sample — pending Jesse approval of side-on poses; runtime solves from the live hand position.
        float[] table = { 0, 0, 0, 4f, 2.5f, 0f, 2f, 1.1f, 0f, 0.9f, 0.4f, 0f, 0.2f, 0f, 0f };
        BowPoint released = new BowPoint(0.73f, 0f, 0f); // provisional in-plane regression sample — pending Jesse approval of side-on poses
        float maxErr = 0f;
        for (int k = 2; k <= 14; k++)
        {
            float spring = BowLimbSolver.ReboundAngle(flex, k / 60f, BowLimbSolver.DefaultSpringFrequencyHz,
                BowLimbSolver.DefaultSpringDampingRatio, BowLimbSolver.DefaultReboundSpeedRatio, false) * 180f / (float)Math.PI;
            float played = BowLimbSolver.ReboundAngle(flex, k / 60f, BowLimbSolver.DefaultSpringFrequencyHz,
                BowLimbSolver.DefaultSpringDampingRatio, BowLimbSolver.DefaultReboundSpeedRatio, true) * 180f / (float)Math.PI;
            maxErr = Math.Max(maxErr, Math.Abs(spring - table[k]));
            Check(spring >= 0f && Math.Abs(spring - table[k]) <= 0.4f, "release spring frame " + k + ": " + spring + " vs Epsilon " + table[k]);
            Check(Math.Abs(played - table[k]) < 0.02f, "release table frame " + k + ": " + played + " vs " + table[k]);
        }
        Console.WriteLine("release fit: worst error " + maxErr.ToString("F3") + " deg at 60 fps");

        BowSolveResult r0 = BowLimbSolver.SolveReleaseAtTime(d, released, flex, 0f, 1.2f, 10.6f, 0.26f, BowLimbSolver.DefaultReboundSpeedRatio, false);
        BowSolveResult r1 = BowLimbSolver.SolveReleaseAtTime(d, released, flex, 1f / 60f, 1.2f, 10.6f, 0.26f, BowLimbSolver.DefaultReboundSpeedRatio, false);
        BowSolveResult r2 = BowLimbSolver.SolveReleaseAtTime(d, released, flex, 2f / 60f, 1.2f, 10.6f, 0.26f, BowLimbSolver.DefaultReboundSpeedRatio, false);
        BowSolveResult r3 = BowLimbSolver.SolveReleaseAtTime(d, released, flex, 3f / 60f, 1.2f, 10.6f, 0.26f, BowLimbSolver.DefaultReboundSpeedRatio, false);
        Check(Len(r0.nock, released) < 1e-6f && Math.Abs(r0.flex - flex) < 1e-5f, "release frame 0 holds release pose");
        Check(Len(r1.nock, Lerp(released, d.nockRest, 0.5f)) < 1e-6f, "release frame 1 nock halfway back");
        Check(Len(r2.nock, d.nockRest) < 1e-6f && r2.flex == 0f, "release frame 2 at brace");
        Check(Math.Abs(r3.nock.y) < 1e-6f && Math.Abs(r3.nock.z) < 1e-6f && r3.nock.x > d.nockRest.x, "rebound nock straight behind brace");
    }
}
