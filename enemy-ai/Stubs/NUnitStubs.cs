// LOCAL TEST STUB ONLY. Minimal NUnit.Framework attribute/assert surface so the EditMode tests
// compile and run under mono without downloading NUnit. Never copy into Assets.
using System;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Class)] public class TestFixtureAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class TestAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class SetUpAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Method)] public class TearDownAttribute : Attribute { }

    public class AssertionException : Exception { public AssertionException(string m) : base(m) { } }

    public static class Assert
    {
        static string Fmt(string m, string d) { return m == null ? d : m + " -- " + d; }
        public static void IsTrue(bool c, string m = null) { if (!c) throw new AssertionException(Fmt(m, "Expected true")); }
        public static void IsFalse(bool c, string m = null) { if (c) throw new AssertionException(Fmt(m, "Expected false")); }
        public static void IsNull(object o, string m = null) { if (o != null) throw new AssertionException(Fmt(m, "Expected null")); }
        public static void IsNotNull(object o, string m = null) { if (o == null) throw new AssertionException(Fmt(m, "Expected non-null")); }
        public static void AreEqual(object e, object a, string m = null) { if (!Equals(e, a)) throw new AssertionException(Fmt(m, "Expected " + e + " but was " + a)); }
        public static void AreEqual(double e, double a, double tol, string m = null) { if (Math.Abs(e - a) > tol) throw new AssertionException(Fmt(m, "Expected " + e + " +/-" + tol + " but was " + a)); }
        public static void AreNotEqual(object e, object a, string m = null) { if (Equals(e, a)) throw new AssertionException(Fmt(m, "Did not expect " + e)); }
        public static void Greater(double a, double b, string m = null) { if (!(a > b)) throw new AssertionException(Fmt(m, a + " not > " + b)); }
        public static void GreaterOrEqual(double a, double b, string m = null) { if (!(a >= b)) throw new AssertionException(Fmt(m, a + " not >= " + b)); }
        public static void Less(double a, double b, string m = null) { if (!(a < b)) throw new AssertionException(Fmt(m, a + " not < " + b)); }
        public static void LessOrEqual(double a, double b, string m = null) { if (!(a <= b)) throw new AssertionException(Fmt(m, a + " not <= " + b)); }
        public static void Fail(string m) { throw new AssertionException(m); }
    }
}
