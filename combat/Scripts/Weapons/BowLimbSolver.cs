using System;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>Engine-independent 3-component point used by <see cref="BowLimbSolver"/>.</summary>
    public struct BowPoint
    {
        public float x, y, z;
        public BowPoint(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static BowPoint operator +(BowPoint a, BowPoint b) { return new BowPoint(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static BowPoint operator -(BowPoint a, BowPoint b) { return new BowPoint(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static BowPoint operator *(BowPoint a, float s) { return new BowPoint(a.x * s, a.y * s, a.z * s); }
        public static float Distance(BowPoint a, BowPoint b)
        {
            float dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
        public override string ToString() { return "(" + x + ", " + y + ", " + z + ")"; }
    }

    /// <summary>
    /// Rest geometry of a bow in bow-local metres: +X toward the archer, +Z toward the upper limb,
    /// -Y the arrow side. The bow plane is local X/Z, so limbs bend about local Y.
    /// Matches Epsilon's art/anim/bow_rig.py placeholder rig.
    /// </summary>
    public struct BowLimbGeometry
    {
        public BowPoint grip;
        public BowPoint nockRest;
        public BowPoint topBase, topMid, topTip;
        public BowPoint bottomBase, bottomMid, bottomTip;
        /// <summary>Fraction of the outer-segment bend applied at Limb_01 (Epsilon: 0.55).</summary>
        public float innerWeight;
        /// <summary>Rest string length: |topTip - nockRest| + |nockRest - bottomTip|.</summary>
        public float stringLength;

        public static BowLimbGeometry CreateDefault()
        {
            BowLimbGeometry g = new BowLimbGeometry();
            g.grip = new BowPoint(0f, 0f, 0f);
            g.nockRest = new BowPoint(BowLimbSolver.BraceHeight, 0f, 0f);
            g.topBase = new BowPoint(0f, 0f, BowLimbSolver.DefaultBaseZ);
            g.topMid = new BowPoint(BowLimbSolver.LimbCurveX(BowLimbSolver.DefaultMidZ), 0f, BowLimbSolver.DefaultMidZ);
            g.topTip = new BowPoint(BowLimbSolver.BraceHeight, 0f, BowLimbSolver.DefaultTipZ);
            g.bottomBase = new BowPoint(0f, 0f, -BowLimbSolver.DefaultBaseZ);
            g.bottomMid = new BowPoint(BowLimbSolver.LimbCurveX(BowLimbSolver.DefaultMidZ), 0f, -BowLimbSolver.DefaultMidZ);
            g.bottomTip = new BowPoint(BowLimbSolver.BraceHeight, 0f, -BowLimbSolver.DefaultTipZ);
            g.innerWeight = BowLimbSolver.DefaultInnerWeight;
            g.RecalculateStringLength();
            return g;
        }

        /// <summary>
        /// Virtual chain for a bow without limb bones. Tips come from the tip helpers (or defaults);
        /// the base and middle joints keep Epsilon's proportions along the limb.
        /// </summary>
        public static BowLimbGeometry CreateVirtual(BowPoint grip, BowPoint nockRest, BowPoint topTip, BowPoint bottomTip, float innerWeight)
        {
            BowLimbGeometry g = CreateDefault();
            g.grip = grip;
            g.nockRest = nockRest;
            g.innerWeight = innerWeight;
            float topLen = Math.Abs(topTip.z - grip.z);
            float botLen = Math.Abs(bottomTip.z - grip.z);
            float st = topLen > 1e-4f ? topLen / BowLimbSolver.DefaultTipZ : 1f;
            float sb = botLen > 1e-4f ? botLen / BowLimbSolver.DefaultTipZ : 1f;
            g.topTip = topTip;
            g.bottomTip = bottomTip;
            g.topBase = grip + new BowPoint(0f, 0f, BowLimbSolver.DefaultBaseZ * st);
            g.bottomBase = grip + new BowPoint(0f, 0f, -BowLimbSolver.DefaultBaseZ * sb);
            float midRatio = BowLimbSolver.DefaultMidZ / BowLimbSolver.DefaultTipZ;
            g.topMid = new BowPoint(grip.x + (topTip.x - grip.x) * BowLimbSolver.LimbCurveX(BowLimbSolver.DefaultMidZ) / BowLimbSolver.BraceHeight,
                grip.y + (topTip.y - grip.y) * midRatio, grip.z + (topTip.z - grip.z) * midRatio);
            g.bottomMid = new BowPoint(grip.x + (bottomTip.x - grip.x) * BowLimbSolver.LimbCurveX(BowLimbSolver.DefaultMidZ) / BowLimbSolver.BraceHeight,
                grip.y + (bottomTip.y - grip.y) * midRatio, grip.z + (bottomTip.z - grip.z) * midRatio);
            // Default tips sit at x = brace; the ratio above assumes that. If a helper tip is elsewhere in x, scale by its own x.
            if (Math.Abs(topTip.x - grip.x) < 1e-4f) g.topMid.x = grip.x;
            if (Math.Abs(bottomTip.x - grip.x) < 1e-4f) g.bottomMid.x = grip.x;
            g.RecalculateStringLength();
            return g;
        }

        public void RecalculateStringLength()
        {
            stringLength = BowPoint.Distance(topTip, nockRest) + BowPoint.Distance(nockRest, bottomTip);
        }
    }

    /// <summary>Result of placing the nock for one frame.</summary>
    public struct BowSolveResult
    {
        /// <summary>Outer-segment limb bend in radians. 0 = braced.</summary>
        public float flex;
        public BowPoint nock;
        public BowPoint topTip, bottomTip;
        public BowPoint topMid, bottomMid;
        /// <summary>Distance from the placed nock to the requested draw point.</summary>
        public float gap;
        /// <summary>True when the nock could not follow the requested point.</summary>
        public bool clamped;
        /// <summary>String length |topTip - nock| + |nock - bottomTip| after the solve.</summary>
        public float stringLength;
    }

    /// <summary>
    /// Constant-length bowstring solve. Jesse's rule (Jan 1, 2027): the string length never changes;
    /// the limbs bend instead. Pure and allocation-free, so it can be tested outside Unity.
    ///
    /// Forward model (same as Epsilon's bow_rig.py): for bend theta, Limb_01 rotates by innerWeight * theta
    /// and the outer segment (Limb_02 and the tip) rotates by theta in total, both in the bow plane.
    /// Positive theta swings the tips toward +X (the archer) and inward.
    /// </summary>
    public static class BowLimbSolver
    {
        public const float BraceHeight = 0.17f;
        public const float DefaultBaseZ = 0.08f;
        public const float DefaultMidZ = 0.40f;
        public const float DefaultTipZ = 0.72f;
        public const float DefaultInnerWeight = 0.55f;
        public const int MaxIterations = 16;
        public const float LengthTolerance = 0.0001f;

        /// <summary>Rest limb curve of the proxy bow: x(z) = 0.17 * ((|z| - 0.08) / 0.64) ^ 1.65.</summary>
        public static float LimbCurveX(float z)
        {
            float az = Math.Abs(z);
            if (az <= DefaultBaseZ) return 0f;
            return BraceHeight * (float)Math.Pow((az - DefaultBaseZ) / (DefaultTipZ - DefaultBaseZ), 1.65);
        }

        static BowPoint Bend(BowPoint v, float a, float side)
        {
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return new BowPoint(c * v.x + side * s * v.z, v.y, -side * s * v.x + c * v.z);
        }

        /// <summary>Poses one limb. side = +1 for the top limb, -1 for the bottom limb.</summary>
        public static void PoseLimb(BowPoint p0, BowPoint p1, BowPoint p2, float theta, float side, float innerWeight,
            out BowPoint mid, out BowPoint tip)
        {
            mid = p0 + Bend(p1 - p0, innerWeight * theta, side);
            tip = mid + Bend(p2 - p1, theta, side);
        }

        public static void Pose(in BowLimbGeometry g, float theta,
            out BowPoint topMid, out BowPoint topTip, out BowPoint bottomMid, out BowPoint bottomTip)
        {
            PoseLimb(g.topBase, g.topMid, g.topTip, theta, 1f, g.innerWeight, out topMid, out topTip);
            PoseLimb(g.bottomBase, g.bottomMid, g.bottomTip, theta, -1f, g.innerWeight, out bottomMid, out bottomTip);
        }

        public static float StringLength(in BowLimbGeometry g, float theta, BowPoint nock)
        {
            BowPoint tm, tt, bm, bt;
            Pose(g, theta, out tm, out tt, out bm, out bt);
            return BowPoint.Distance(tt, nock) + BowPoint.Distance(nock, bt);
        }

        /// <summary>
        /// Finds the bend in [0, maxFlex] for which the string through <paramref name="nock"/> has the rest length.
        /// Returns false if no such bend exists (nock unreachable); flex is then the closest end of the range.
        /// </summary>
        public static bool SolveFlex(in BowLimbGeometry g, BowPoint nock, float maxFlex, out float flex)
        {
            float target = g.stringLength;
            float lo = 0f, hi = Math.Max(0f, maxFlex);
            float flo = StringLength(g, lo, nock) - target;
            if (flo <= 1e-7f) { flex = 0f; return flo >= -LengthTolerance; }
            float fhi = StringLength(g, hi, nock) - target;
            if (fhi > 0f) { flex = hi; return false; }
            for (int i = 0; i < MaxIterations; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (StringLength(g, mid, nock) > target) lo = mid; else hi = mid;
            }
            flex = 0.5f * (lo + hi);
            return true;
        }

        /// <summary>
        /// Places the nock on the ray rest + s * direction (s &gt;= 0) so the string through it has the rest
        /// length at the given bend. Used on release, when the limbs (not the hand) drive the string.
        /// </summary>
        public static bool SolveNockOnRay(in BowLimbGeometry g, float theta, BowPoint direction, float maxDistance, out BowPoint nock)
        {
            float dl = (float)Math.Sqrt(direction.x * direction.x + direction.y * direction.y + direction.z * direction.z);
            BowPoint d = dl > 1e-6f ? direction * (1f / dl) : new BowPoint(1f, 0f, 0f);
            BowPoint rest = g.nockRest;
            if (theta <= 1e-6f || StringLength(g, theta, rest) >= g.stringLength - 1e-7f)
            {
                nock = rest;
                return theta <= 1e-6f;
            }
            const int samples = 32;
            float prev = 0f;
            for (int i = 1; i <= samples; i++)
            {
                float s = maxDistance * i / samples;
                if (StringLength(g, theta, rest + d * s) >= g.stringLength)
                {
                    float lo = prev, hi = s;
                    for (int k = 0; k < MaxIterations; k++)
                    {
                        float mid = 0.5f * (lo + hi);
                        if (StringLength(g, theta, rest + d * mid) < g.stringLength) lo = mid; else hi = mid;
                    }
                    nock = rest + d * (0.5f * (lo + hi));
                    return true;
                }
                prev = s;
            }
            nock = rest + d * maxDistance;
            return false;
        }

        /// <summary>
        /// Clamps a requested nock: no farther than maxFromRest from the rest point, and no farther
        /// toward the archer than maxFromGrip along +X from the grip. Clamping moves it back along
        /// the line from rest to the request.
        /// </summary>
        public static BowPoint ClampDraw(in BowLimbGeometry g, BowPoint requested, float maxFromRest, float maxFromGrip, out bool clamped)
        {
            clamped = false;
            BowPoint rest = g.nockRest;
            BowPoint off = requested - rest;
            float len = (float)Math.Sqrt(off.x * off.x + off.y * off.y + off.z * off.z);
            float t = 1f;
            if (len > maxFromRest && len > 0f) t = Math.Max(0f, maxFromRest) / len;
            float limitX = g.grip.x + maxFromGrip;
            if (off.x > 0f && rest.x + off.x * t > limitX)
                t = Math.Max(0f, (limitX - rest.x) / off.x);
            if (t < 1f) clamped = true;
            return rest + off * t;
        }

        static bool Reachable(in BowLimbGeometry g, BowPoint nock, float maxFlex)
        {
            float target = g.stringLength;
            return StringLength(g, 0f, nock) >= target - LengthTolerance && StringLength(g, maxFlex, nock) <= target + LengthTolerance;
        }

        /// <summary>
        /// Draw/hold: the nock follows the (clamped) hand and the limbs bend to keep the string length.
        /// If the hand is out of reach, the nock is pulled back along the line from rest and the gap is reported.
        /// </summary>
        public static BowSolveResult SolveDraw(in BowLimbGeometry g, BowPoint hand, float maxFromRest, float maxFromGrip, float maxFlex)
        {
            BowSolveResult r = new BowSolveResult();
            bool clamped;
            BowPoint target = ClampDraw(g, hand, maxFromRest, maxFromGrip, out clamped);
            if (!Reachable(g, target, maxFlex))
            {
                clamped = true;
                float lo = 0f, hi = 1f;
                BowPoint off = target - g.nockRest;
                for (int i = 0; i < MaxIterations; i++)
                {
                    float mid = 0.5f * (lo + hi);
                    if (Reachable(g, g.nockRest + off * mid, maxFlex)) lo = mid; else hi = mid;
                }
                target = g.nockRest + off * lo;
            }
            float flex;
            SolveFlex(g, target, maxFlex, out flex);
            Fill(g, ref r, flex, target);
            r.gap = BowPoint.Distance(target, hand);
            r.clamped = clamped || r.gap > 0.0005f;
            return r;
        }

        /// <summary>Release: the bend is given (spring), and the nock rides the taut string along the release line.</summary>
        public static BowSolveResult SolveRelease(in BowLimbGeometry g, float flex, BowPoint direction, float maxDistance)
        {
            BowSolveResult r = new BowSolveResult();
            BowPoint nock;
            bool ok = SolveNockOnRay(g, flex, direction, maxDistance, out nock);
            Fill(g, ref r, flex, nock);
            r.clamped = !ok;
            return r;
        }

        static void Fill(in BowLimbGeometry g, ref BowSolveResult r, float flex, BowPoint nock)
        {
            BowPoint tm, tt, bm, bt;
            Pose(g, flex, out tm, out tt, out bm, out bt);
            r.flex = flex;
            r.nock = nock;
            r.topMid = tm; r.topTip = tt; r.bottomMid = bm; r.bottomTip = bt;
            r.stringLength = BowPoint.Distance(tt, nock) + BowPoint.Distance(nock, bt);
        }

        /// <summary>
        /// Damped spring x(t) for x(0) = x0, v(0) = v0, toward 0. Underdamped, critically damped or overdamped.
        /// </summary>
        public static float Spring(float x0, float v0, float t, float frequencyHz, float dampingRatio)
        {
            if (t <= 0f) return x0;
            float w = 2f * (float)Math.PI * Math.Max(0.01f, frequencyHz);
            float z = Math.Max(0f, dampingRatio);
            if (z < 1f - 1e-4f)
            {
                float wd = w * (float)Math.Sqrt(1f - z * z);
                float decay = (float)Math.Exp(-z * w * t);
                return decay * (x0 * (float)Math.Cos(wd * t) + (v0 + z * w * x0) / wd * (float)Math.Sin(wd * t));
            }
            if (z <= 1f + 1e-4f)
            {
                float decay = (float)Math.Exp(-w * t);
                return decay * (x0 + (v0 + w * x0) * t);
            }
            float root = (float)Math.Sqrt(z * z - 1f);
            float r1 = -w * (z - root), r2 = -w * (z + root);
            float c2 = (v0 - r1 * x0) / (r2 - r1);
            float c1 = x0 - c2;
            return c1 * (float)Math.Exp(r1 * t) + c2 * (float)Math.Exp(r2 * t);
        }
    }
}
