using System;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>
    /// Bow frame captured once at brace, expressed in bow-root space.
    /// Solver coordinates: X = archerAxis, Y = sideAxis, Z = limbAxis, origin = grip.
    /// </summary>
    public struct BowFrame
    {
        public BowPoint origin;
        public BowPoint archerAxis;
        public BowPoint sideAxis;
        public BowPoint limbAxis;
        /// <summary>Positive rotation about this axis bends the top limb toward the archer.</summary>
        public BowPoint bendAxis;
        public float topSign;
        public float bottomSign;
        public bool isDerived;
        public string warning;

        public static BowFrame RootConvention(string warning)
        {
            BowFrame f = new BowFrame();
            f.origin = new BowPoint(0f, 0f, 0f);
            f.archerAxis = new BowPoint(1f, 0f, 0f);
            f.sideAxis = new BowPoint(0f, 1f, 0f);
            f.limbAxis = new BowPoint(0f, 0f, 1f);
            f.bendAxis = new BowPoint(0f, 1f, 0f);
            f.topSign = 1f;
            f.bottomSign = -1f;
            f.isDerived = false;
            f.warning = warning;
            return f;
        }

        static float Length(BowPoint v) { return (float)Math.Sqrt(BowPoint.Dot(v, v)); }

        static bool Finite(BowPoint v)
        {
            return !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z)
                && !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
        }

        public static BowPoint Rotate(BowPoint v, BowPoint axis, float radians)
        {
            float c = (float)Math.Cos(radians), s = (float)Math.Sin(radians);
            return v * c + BowPoint.Cross(axis, v) * s + axis * (BowPoint.Dot(axis, v) * (1f - c));
        }

        float TowardArcher(BowPoint fromGrip, BowPoint axis)
        {
            const float probe = 0.001f;
            return BowPoint.Dot(Rotate(fromGrip, axis, probe) - fromGrip, archerAxis);
        }

        public static BowFrame Derive(BowPoint grip, BowPoint nock, BowPoint topTip, BowPoint bottomTip)
        {
            if (!Finite(grip) || !Finite(nock) || !Finite(topTip) || !Finite(bottomTip))
                return RootConvention("non-finite bow bone positions");

            BowPoint limb = topTip - grip;
            if (Length(limb) < 1e-5f)
                limb = topTip - bottomTip; // direction between the tips, from bottom to top
            if (Length(limb) < 1e-5f)
                return RootConvention("the limb tips do not define a limb direction");
            limb = limb * (1f / Length(limb));

            BowPoint toNock = nock - grip;
            BowPoint archer = toNock - limb * BowPoint.Dot(toNock, limb);
            if (Length(archer) < 1e-5f || Length(archer) < 1e-3f * Length(toNock))
                return RootConvention("the resting nock lies on the limb line or on the grip");
            archer = archer * (1f / Length(archer));

            BowFrame f = new BowFrame();
            f.origin = grip;
            f.limbAxis = limb;
            f.archerAxis = archer;
            f.sideAxis = BowPoint.Cross(limb, archer);
            f.bendAxis = f.sideAxis;
            f.topSign = 1f;

            // Use the actual top tip; if it coincides with the grip, use the limb direction.
            BowPoint topProbe = Length(topTip - grip) >= 1e-5f ? topTip - grip : limb;
            if (f.TowardArcher(topProbe, f.bendAxis) < 0f)
                f.bendAxis = f.bendAxis * -1f;

            BowPoint bottomProbe = Length(bottomTip - grip) >= 1e-5f ? bottomTip - grip : limb * -1f;
            f.bottomSign = -1f;
            if (f.TowardArcher(bottomProbe, f.bendAxis * f.bottomSign) < 0f)
                f.bottomSign = -f.bottomSign;

            f.isDerived = true;
            return f;
        }

        public BowPoint ToLocalVector(BowPoint v)
        {
            return new BowPoint(BowPoint.Dot(v, archerAxis), BowPoint.Dot(v, sideAxis), BowPoint.Dot(v, limbAxis));
        }

        public BowPoint ToLocal(BowPoint p) { return ToLocalVector(p - origin); }

        public BowPoint FromLocalVector(BowPoint v)
        {
            return archerAxis * v.x + sideAxis * v.y + limbAxis * v.z;
        }

        public BowPoint FromLocal(BowPoint p) { return origin + FromLocalVector(p); }

        public BowSolveResult FromLocal(BowSolveResult r)
        {
            r.nock = FromLocal(r.nock);
            r.topTip = FromLocal(r.topTip);
            r.bottomTip = FromLocal(r.bottomTip);
            r.topMid = FromLocal(r.topMid);
            r.bottomMid = FromLocal(r.bottomMid);
            return r;
        }

        /// <summary>
        /// Captures brace geometry from bow-root positions and projects it into the derived frame.
        /// missingBones: some of the transforms needed to define the frame are absent.
        /// </summary>
        public static BowFrame Capture(BowLimbGeometry root, bool rigged, bool missingBones, out BowLimbGeometry geometry)
        {
            BowFrame f = missingBones
                ? RootConvention("bow frame bones are missing (Bow_Grip, Bow_Nock, Bow_Tip_Top, Bow_Tip_Bottom)")
                : Derive(root.grip, root.nockRest, root.topTip, root.bottomTip);

            if (rigged)
            {
                geometry = root;
                geometry.grip = f.ToLocal(root.grip);
                geometry.nockRest = f.ToLocal(root.nockRest);
                geometry.topBase = f.ToLocal(root.topBase);
                geometry.topMid = f.ToLocal(root.topMid);
                geometry.topTip = f.ToLocal(root.topTip);
                geometry.bottomBase = f.ToLocal(root.bottomBase);
                geometry.bottomMid = f.ToLocal(root.bottomMid);
                geometry.bottomTip = f.ToLocal(root.bottomTip);
                geometry.RecalculateStringLength();
            }
            else if (!f.isDerived)
            {
                geometry = BowLimbGeometry.CreateVirtualRoot(root.grip, root.nockRest, root.topTip, root.bottomTip, root.innerWeight);
            }
            else
            {
                geometry = BowLimbGeometry.CreateVirtual(f.ToLocal(root.grip), f.ToLocal(root.nockRest),
                    f.ToLocal(root.topTip), f.ToLocal(root.bottomTip), root.innerWeight);
            }

            geometry.drawAxis = new BowPoint(1f, 0f, 0f);
            if (f.isDerived)
            {
                BowPoint d = geometry.nockRest - geometry.grip;
                float len = Length(d);
                if (len > 1e-5f) geometry.drawAxis = d * (1f / len);
            }
            else
            {
                // Still verify the signs for the root-axis fallback when the tips give a direction.
                if (Finite(root.topTip) && Finite(root.grip) && f.TowardArcher(root.topTip - root.grip, f.bendAxis) < 0f)
                    f.topSign = -1f;
                if (Finite(root.bottomTip) && Finite(root.grip) && f.TowardArcher(root.bottomTip - root.grip, f.bendAxis * f.bottomSign) < 0f)
                    f.bottomSign = -f.bottomSign;
            }
            return f;
        }
    }
}
