// Minimal UnityEngine stubs for compile-checking combat scripts with mcs. NOT shipped, NOT for Assets/.
// Only signatures used by combat/Scripts are stubbed; behaviour is not simulated.
using System;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public static void Destroy(Object o) { }
        public static T Instantiate<T>(T original, Transform parent) where T : Object => original;
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a, b);
        public static bool operator !=(Object a, Object b) => !ReferenceEquals(a, b);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => base.GetHashCode();
        public static implicit operator bool(Object o) => !ReferenceEquals(o, null);
    }

    public class GameObject : Object
    {
        public Transform transform { get; set; }
        public bool activeInHierarchy => true;
        public T GetComponent<T>() => default(T);
        public T GetComponentInParent<T>() => default(T);
        public T GetComponentInChildren<T>() => default(T);
        public void SetActive(bool v) { }
    }

    public class Component : Object
    {
        public Transform transform { get; set; }
        public GameObject gameObject { get; set; }
        public T GetComponent<T>() => default(T);
        public T GetComponentInParent<T>() => default(T);
        public T GetComponentInChildren<T>() => default(T);
        public T[] GetComponentsInParent<T>(bool includeInactive) => new T[0];
    }

    public class Behaviour : Component { public bool enabled { get; set; } }
    public class MonoBehaviour : Behaviour { }
    public class ScriptableObject : Object { }

    public class Transform : Component
    {
        public Vector3 position { get; set; }
        public Quaternion rotation { get; set; }
        public Vector3 forward => Vector3.forward;
        public Vector3 right => Vector3.right;
        public Vector3 TransformPoint(Vector3 p) => p;
        public Vector3 InverseTransformDirection(Vector3 d) => d;
        public bool IsChildOf(Transform t) => false;
    }

    public class Collider : Component
    {
        public Vector3 ClosestPoint(Vector3 p) => p;
    }

    public struct RaycastHit
    {
        public float distance;
        public Vector3 point;
        public Collider collider;
    }

    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }

    public static class Physics
    {
        public static int OverlapSphereNonAlloc(Vector3 p, float r, Collider[] b, int m, QueryTriggerInteraction q) => 0;
        public static int OverlapBoxNonAlloc(Vector3 c, Vector3 half, Collider[] b, Quaternion o, int m, QueryTriggerInteraction q) => 0;
        public static int OverlapCapsuleNonAlloc(Vector3 a, Vector3 b2, float r, Collider[] b, int m, QueryTriggerInteraction q) => 0;
        public static int RaycastNonAlloc(Vector3 o, Vector3 d, RaycastHit[] r, float dist, int m, QueryTriggerInteraction q) => 0;
        public static bool Linecast(Vector3 a, Vector3 b, int m, QueryTriggerInteraction q) => false;
    }

    public struct LayerMask
    {
        public int value;
        public static implicit operator int(LayerMask m) => m.value;
        public static implicit operator LayerMask(int v) => new LayerMask { value = v };
    }

    public class Animator : Behaviour
    {
        public static int StringToHash(string s) => s.GetHashCode();
        public void SetInteger(int id, int v) { }
        public void SetFloat(int id, float v) { }
        public void SetBool(int id, bool v) { }
        public void SetTrigger(int id) { }
        public void SetTrigger(string n) { }
    }

    public static class Time { public static float deltaTime => 0.016f; }

    public static class Debug
    {
        public static void LogWarning(object m, Object c = null) { }
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float sqrMagnitude => x * x + y * y;
        public static Vector2 zero => new Vector2(0, 0);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => (float)Math.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 0 ? this / m : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator *(float d, Vector3 a) => a * d;
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static float Angle(Vector3 a, Vector3 b)
        {
            float d = a.magnitude * b.magnitude;
            if (d < 1e-9f) return 0f;
            return (float)(Math.Acos(Math.Max(-1f, Math.Min(1f, Dot(a, b) / d))) * 180.0 / Math.PI);
        }
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) => a;
    }

    public struct Quaternion
    {
        public static Quaternion LookRotation(Vector3 f) => new Quaternion();
    }

    public struct Matrix4x4
    {
        public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) => new Matrix4x4();
    }

    public struct Color
    {
        public static Color red => new Color();
        public static Color yellow => new Color();
    }

    public static class Gizmos
    {
        public static Color color { get; set; }
        public static Matrix4x4 matrix { get; set; }
        public static void DrawWireSphere(Vector3 c, float r) { }
        public static void DrawWireCube(Vector3 c, Vector3 s) { }
    }

    public static class Mathf
    {
        public static float Clamp01(float v) => v < 0 ? 0 : v > 1 ? 1 : v;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Min(float a, float b) => Math.Min(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Abs(float a) => Math.Abs(a);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a));
    }

    [AttributeUsage(AttributeTargets.Field)] public class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Field)] public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.Field)] public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    [AttributeUsage(AttributeTargets.Field)] public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    [AttributeUsage(AttributeTargets.Field)] public class MinAttribute : Attribute { public MinAttribute(float a) { } }
    [AttributeUsage(AttributeTargets.Class)] public class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public class CreateAssetMenuAttribute : Attribute { public string menuName; public string fileName; }
}
