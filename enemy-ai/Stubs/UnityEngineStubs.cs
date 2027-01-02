// LOCAL COMPILE-CHECK STUBS ONLY. Not part of the Unity project. Never copy into Assets.
// Hand-written stand-ins for the UnityEngine / UnityEngine.AI / UnityEngine.Events surface used by
// the enemy AI and by the real combat/, level-systems/ and Engy lock-on files it is compiled with.
// Written by Cortana for Dark Paladin. No Unity code is copied here.
using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        int id;
        static int nextId = 1;
        public int GetInstanceID() { if (id == 0) id = nextId++; return id; }
        public static void Destroy(Object o) { } public static void DestroyImmediate(Object o) { }
        public static T Instantiate<T>(T original) where T : Object { return original; }
        public static T Instantiate<T>(T original, Transform parent) where T : Object { return original; }
        public static T Instantiate<T>(T original, Vector3 pos, Quaternion rot) where T : Object { return original; }
        public static T FindFirstObjectByType<T>() where T : Object { return null; }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode mode) where T : Object { return new T[0]; }
        public static T[] FindObjectsByType<T>(FindObjectsInactive i, FindObjectsSortMode mode) where T : Object { return new T[0]; }
        public static implicit operator bool(Object o) { return !ReferenceEquals(o, null); }
        public static bool operator ==(Object a, Object b)
        {
            bool an = ReferenceEquals(a, null), bn = ReferenceEquals(b, null);
            if (an || bn) return an && bn;
            return ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) { return !(a == b); }
        public override bool Equals(object o) { return ReferenceEquals(this, o); }
        public override int GetHashCode() { return base.GetHashCode(); }
    }
    public enum FindObjectsSortMode { None, InstanceID }
    public enum FindObjectsInactive { Exclude, Include }

    public partial class Component : Object
    {
        public GameObject gameObject;
        public Transform transform { get { return gameObject != null ? gameObject.transform : this as Transform; } set { } }
        public T GetComponent<T>() where T : class { return gameObject != null ? gameObject.GetComponent<T>() : null; }
        public T GetComponentInParent<T>() where T : class { return gameObject != null ? gameObject.GetComponentInParent<T>() : null; }
        public T GetComponentInChildren<T>() where T : class { return gameObject != null ? gameObject.GetComponentInChildren<T>() : null; }
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : class { return gameObject != null ? gameObject.GetComponentsInChildren<T>(includeInactive) : new T[0]; }
        public T[] GetComponentsInParent<T>(bool includeInactive) where T : class { return gameObject != null ? gameObject.GetComponentsInParent<T>(includeInactive) : new T[0]; }
        public T[] GetComponents<T>() where T : class { return gameObject != null ? gameObject.GetComponentsInChildren<T>(true) : new T[0]; }
        public bool CompareTag(string t) { return false; }
    }

    public class Behaviour : Component { public bool enabled = true; public bool isActiveAndEnabled { get { return enabled; } } }

    public class MonoBehaviour : Behaviour { }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject { return (T)Activator.CreateInstance(typeof(T)); }
    }

    public partial class GameObject : Object
    {
        public readonly List<Component> Components = new List<Component>();
        public Transform transform;
        public bool activeInHierarchy = true;
        public int layer; public string tag;
        public UnityEngine.SceneManagement.Scene scene { get; set; }
        public GameObject() { Init(); }
        public GameObject(string n) { Init(); name = n; }
        void Init() { transform = new Transform(); transform.gameObject = this; Components.Add(transform); }
        public T AddComponent<T>() where T : Component
        {
            T c = (T)Activator.CreateInstance(typeof(T)); c.gameObject = this; Components.Add(c); return c;
        }
        public T GetComponent<T>() where T : class { foreach (var c in Components) { T t = c as T; if (t != null) return t; } return null; }
        public T GetComponentInParent<T>() where T : class { return GetComponent<T>(); }
        public T GetComponentInChildren<T>() where T : class { return GetComponent<T>(); }
        public T[] GetComponentsInChildren<T>(bool includeInactive) where T : class
        {
            var list = new List<T>(); foreach (var c in Components) { T t = c as T; if (t != null) list.Add(t); } return list.ToArray();
        }
        public T[] GetComponentsInParent<T>(bool includeInactive) where T : class { return GetComponentsInChildren<T>(includeInactive); }
        public void SetActive(bool v) { activeInHierarchy = v; }
        public bool CompareTag(string t) { return false; }
        public static GameObject CreatePrimitive(PrimitiveType t) { return new GameObject(t.ToString()); }
        public static GameObject FindGameObjectWithTag(string t) { return null; }
    }

    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public partial class Transform : Component, IEnumerable<Transform>
    {
        public Vector3 position;
        public Vector3 localPosition;
        public Quaternion rotation = Quaternion.identity;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 localScale = Vector3.one;
        public Transform parent;
        readonly List<Transform> children = new List<Transform>();
        public Vector3 forward { get { return rotation * Vector3.forward; } set { rotation = Quaternion.LookRotation(value); } }
        public Vector3 right { get { return rotation * Vector3.right; } }
        public Vector3 up { get { return Vector3.up; } }
        public Vector3 eulerAngles { get { return Vector3.zero; } set { } }
        public void SetParent(Transform p, bool worldPositionStays = true) { parent = p; if (p != null) p.children.Add(this); }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; }
        public Vector3 TransformPoint(Vector3 p) { return position + rotation * p; }
        public Vector3 InverseTransformPoint(Vector3 p) { return p - position; }
        public Vector3 InverseTransformDirection(Vector3 d) { return d; }
        public Vector3 TransformVector(Vector3 v) { return rotation * v; }
        public Vector3 InverseTransformVector(Vector3 v) { return v; }
        public bool IsChildOf(Transform t) { return false; }
        public Transform Find(string n) { return null; }
        public IEnumerator<Transform> GetEnumerator() { return children.GetEnumerator(); }
        IEnumerator IEnumerable.GetEnumerator() { return children.GetEnumerator(); }
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return new Vector2(0, 0); } }
        public float sqrMagnitude { get { return x * x + y * y; } }
        public float magnitude { get { return (float)Math.Sqrt(sqrMagnitude); } }
        public void Normalize() { }
        public static Vector2 operator *(Vector2 a, float d) { return new Vector2(a.x * d, a.y * d); }
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero { get { return new Vector3(0, 0, 0); } }
        public static Vector3 one { get { return new Vector3(1, 1, 1); } }
        public static Vector3 up { get { return new Vector3(0, 1, 0); } }
        public static Vector3 forward { get { return new Vector3(0, 0, 1); } }
        public static Vector3 right { get { return new Vector3(1, 0, 0); } }
        public static Vector3 down { get { return new Vector3(0, -1, 0); } }
        public static Vector3 back { get { return new Vector3(0, 0, -1); } }
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { return v; }
        public float sqrMagnitude { get { return x * x + y * y + z * z; } }
        public float magnitude { get { return (float)Math.Sqrt(sqrMagnitude); } }
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3 operator -(Vector3 a) { return new Vector3(-a.x, -a.y, -a.z); }
        public static Vector3 operator *(Vector3 a, float d) { return new Vector3(a.x * d, a.y * d, a.z * d); }
        public static Vector3 operator *(float d, Vector3 a) { return a * d; }
        public static Vector3 operator /(Vector3 a, float d) { return new Vector3(a.x / d, a.y / d, a.z / d); }
        public static bool operator ==(Vector3 a, Vector3 b) { return a.x == b.x && a.y == b.y && a.z == b.z; }
        public static bool operator !=(Vector3 a, Vector3 b) { return !(a == b); }
        public override bool Equals(object o) { return o is Vector3 && (Vector3)o == this; }
        public override int GetHashCode() { return x.GetHashCode() ^ y.GetHashCode() ^ z.GetHashCode(); }
        public static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        public static Vector3 Cross(Vector3 a, Vector3 b) { return new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
        public static float Distance(Vector3 a, Vector3 b) { return (a - b).magnitude; }
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) { return a; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a + (b - a) * t; }
        public static float Angle(Vector3 a, Vector3 b)
        {
            float d = (float)Math.Sqrt(a.sqrMagnitude * b.sqrMagnitude);
            if (d < 1e-15f) return 0f;
            float c = Mathf.Clamp(Dot(a, b) / d, -1f, 1f);
            return (float)Math.Acos(c) * Mathf.Rad2Deg;
        }
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity { get { return new Quaternion { w = 1f }; } }
        public static Quaternion Euler(float x, float y, float z) { return AngleAxis(y, Vector3.up); }
        public static Quaternion Euler(Vector3 e) { return Euler(e.x, e.y, e.z); }
        public static Quaternion LookRotation(Vector3 f, Vector3 up) { return LookRotation(f); }
        public static Quaternion LookRotation(Vector3 f)
        {
            float yaw = (float)Math.Atan2(f.x, f.z);
            return AngleAxis(yaw * Mathf.Rad2Deg, Vector3.up);
        }
        public static Quaternion AngleAxis(float deg, Vector3 axis)
        {
            float h = deg * Mathf.Deg2Rad * 0.5f;
            return new Quaternion { x = 0, y = (float)Math.Sin(h), z = 0, w = (float)Math.Cos(h) };
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return t < 0.5f ? a : b; }
        public static Quaternion operator *(Quaternion a, Quaternion b)
        {
            return new Quaternion
            {
                w = a.w * b.w - a.y * b.y,
                y = a.w * b.y + a.y * b.w,
                x = 0, z = 0
            };
        }
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            float yaw = 2f * (float)Math.Atan2(q.y, q.w);
            float c = (float)Math.Cos(yaw), s = (float)Math.Sin(yaw);
            return new Vector3(c * v.x + s * v.z, v.y, -s * v.x + c * v.z);
        }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return new Color(1, 1, 1); } }
        public static Color black { get { return new Color(0, 0, 0); } }
        public static Color red { get { return new Color(1, 0, 0); } }
        public static Color green { get { return new Color(0, 1, 0); } }
        public static Color yellow { get { return new Color(1, 0.92f, 0.016f); } }
        public static Color cyan { get { return new Color(0, 1, 1); } }
        public static Color magenta { get { return new Color(1, 0, 1); } }
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color operator *(Color c, float f) { return new Color(c.r * f, c.g * f, c.b * f, c.a); }
    }

    public static class Mathf
    {
        public const float PI = (float)Math.PI;
        public const float Deg2Rad = PI / 180f;
        public const float Rad2Deg = 180f / PI;
        public const float Infinity = float.PositiveInfinity;
        public static float Abs(float f) { return Math.Abs(f); }
        public static float Max(float a, float b) { return Math.Max(a, b); }
        public static int Max(int a, int b) { return Math.Max(a, b); }
        public static float Min(float a, float b) { return Math.Min(a, b); }
        public static int Min(int a, int b) { return Math.Min(a, b); }
        public static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
        public static int Clamp(int v, int a, int b) { return v < a ? a : (v > b ? b : v); }
        public static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        public static int CeilToInt(float f) { return (int)Math.Ceiling(f); }
        public static float Sqrt(float f) { return (float)Math.Sqrt(f); }
        public static float Atan2(float y, float x) { return (float)Math.Atan2(y, x); }
        public static float MoveTowards(float a, float b, float d) { return b; }
        public static float Repeat(float t, float l) { return t; }
        public static float Exp(float f) { return (float)Math.Exp(f); }
        public static float LerpAngle(float a, float b, float t) { return a; }
        public static float DeltaAngle(float a, float b) { return b - a; }
        public static float SmoothDampAngle(float a, float b, ref float v, float t) { return b; }
        public static float SmoothDampAngle(float a, float b, ref float v, float t, float maxSpeed, float dt) { return b; }
        public static int RoundToInt(float f) { return (int)Math.Round(f); }
        public static float Sin(float f) { return (float)Math.Sin(f); }
        public static float Cos(float f) { return (float)Math.Cos(f); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float InverseLerp(float a, float b, float v) { return a == b ? 0 : Clamp01((v - a) / (b - a)); }
    }

    public static class Time { public static float unscaledDeltaTime; public static float timeScale = 1f; public static int frameCount; public static float time; public static float deltaTime = 1f / 60f; }
    public static partial class Debug
    {
        public static void Log(object o) { }
        public static void LogWarning(object o) { }
        public static void LogWarning(object o, Object c) { }
        public static void LogError(object o) { }
    }

    public struct LayerMask
    {
        public int value;
        public static int NameToLayer(string n) { return 0; }
        public static implicit operator int(LayerMask m) { return m.value; }
        public static implicit operator LayerMask(int v) { return new LayerMask { value = v }; }
    }

    public struct RaycastHit { public Vector3 normal; public float distance; public Vector3 point; public Collider collider; }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }

    public class Collider : Behaviour
    {
        public bool isTrigger;
        public Vector3 ClosestPoint(Vector3 p) { return p; }
    }
    public class BoxCollider : Collider { public Vector3 center; public Vector3 size = Vector3.one; }
    public class SphereCollider : Collider { public float radius; }
    public partial class CapsuleCollider : Collider { }
    public class CharacterController : Collider { public float radius, slopeLimit, stepOffset, skinWidth, height; public Vector3 center; public bool isGrounded; public void Move(Vector3 m) { } }

    public static partial class Physics
    {
        public static bool Linecast(Vector3 a, Vector3 b, int mask, QueryTriggerInteraction q) { return false; }
        public static int RaycastNonAlloc(Vector3 o, Vector3 d, RaycastHit[] r, float dist, int mask, QueryTriggerInteraction q) { return 0; }
        public static int SphereCastNonAlloc(Vector3 o, float r, Vector3 d, RaycastHit[] h, float dist, int mask, QueryTriggerInteraction q) { return 0; }
        public static int OverlapSphereNonAlloc(Vector3 c, float r, Collider[] res, int mask, QueryTriggerInteraction q) { return 0; }
        public static int OverlapCapsuleNonAlloc(Vector3 a, Vector3 b, float r, Collider[] res, int mask, QueryTriggerInteraction q) { return 0; }
        public static int OverlapBoxNonAlloc(Vector3 c, Vector3 half, Collider[] res, Quaternion rot, int mask, QueryTriggerInteraction q) { return 0; }
    }

    public class Renderer : Component
    {
        public bool enabled = true;
        public Material sharedMaterial;
        public void GetPropertyBlock(MaterialPropertyBlock b) { }
        public void SetPropertyBlock(MaterialPropertyBlock b) { }
    }
    public class MeshRenderer : Renderer { }
    public class LineRenderer : Renderer
    {
        public int positionCount;
        public bool useWorldSpace = true;
        public float startWidth, endWidth, widthMultiplier = 1f;
        public Color startColor, endColor;
        public void SetPosition(int index, Vector3 position) { }
        public Vector3 GetPosition(int index) { return default(Vector3); }
        public void SetPositions(Vector3[] positions) { }
    }
    public class MeshFilter : Component { }

    public partial class Material : Object
    {
        public Color color;
        public Material() { }
        public Material(Shader s) { }
        public void SetColor(string n, Color c) { } public bool HasProperty(string n) { return false; }
    }

    public class MaterialPropertyBlock
    {
        public void SetColor(int id, Color c) { }
        public void Clear() { }
    }

    public class Shader : Object { public static int PropertyToID(string n) { return n.GetHashCode(); } public static Shader Find(string n) { return new Shader(); } }

    public class Camera : Behaviour
    {
        public static Camera main;
        public Vector3 WorldToViewportPoint(Vector3 p) { return new Vector3(0.5f, 0.5f, p.z); }
    }

    public partial class Animator : Behaviour
    {
        public float speed = 1f;
        public static int StringToHash(string n) { return n.GetHashCode(); }
        public void SetInteger(int id, int v) { }
        public void SetFloat(int id, float v) { }
        public void SetBool(int id, bool v) { }
        public void SetTrigger(int id) { }
        public void ResetTrigger(int id) { }
        public void SetFloat(int id, float v, float damp, float dt) { }
        public void SetFloat(string n, float v, float damp, float dt) { }
        public object runtimeAnimatorController; public AnimatorControllerParameter[] parameters { get { return new AnimatorControllerParameter[0]; } }
        public void SetTrigger(string n) { }
    }

    public struct Matrix4x4 { public static Matrix4x4 TRS(Vector3 p, Quaternion r, Vector3 s) { return new Matrix4x4(); } }

    public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public class MinAttribute : Attribute { public MinAttribute(float a) { } }
    public class SerializeField : Attribute { }
    public class HideInInspector : Attribute { }
    public class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; public int order; }
    public class DisallowMultipleComponent : Attribute { }
    public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    public class AddComponentMenu : Attribute { public AddComponentMenu(string s) { } }
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) { } }
    public class ContextMenu : Attribute { public ContextMenu(string s) { } }

    public static class Gizmos
    {
        public static Color color;
        public static Matrix4x4 matrix;
        public static void DrawWireSphere(Vector3 c, float r) { }
        public static void DrawWireCube(Vector3 c, Vector3 s) { }
        public static void DrawLine(Vector3 a, Vector3 b) { }
        public static void DrawSphere(Vector3 c, float r) { }
    }
}

namespace UnityEngine.AI
{
    public enum NavMeshPathStatus { PathComplete, PathPartial, PathInvalid }
    public partial class NavMeshAgent : Behaviour
    {
        public float speed, acceleration, angularSpeed, stoppingDistance, radius = 0.5f;
        public bool isStopped, updateRotation = true;
        public bool isOnNavMesh = true;
        public Vector3 destination;
        public float remainingDistance;
        public bool pathPending;
        public NavMeshPathStatus pathStatus;
        public bool SetDestination(Vector3 d) { destination = d; return true; }
        public bool Warp(Vector3 p) { transform.position = p; return true; }
        public void ResetPath() { }
    }
}

namespace UnityEngine.Events
{
    public class UnityEvent { public void Invoke() { } }
    public class UnityEvent<T0> { public void Invoke(T0 a) { } }
}

namespace UnityEngine
{
    public enum CursorLockMode { None, Locked, Confined }
    public static class Cursor { public static CursorLockMode lockState; public static bool visible; }
    public enum LightType { Spot, Directional, Point, Area }
    public class Light : Behaviour { public LightType type; public Color color; public float intensity; public float range; }
    public class AudioListener : Behaviour { }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute() { } public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    public class AnimatorControllerParameter { public string name; public int nameHash; }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene
    {
        public int handle;
        public string path;
        public string name;
        public bool isLoaded;
        public bool IsValid() { return true; }
        public UnityEngine.GameObject[] GetRootGameObjects() { return new UnityEngine.GameObject[0]; }
        public static bool operator ==(Scene a, Scene b) { return a.handle == b.handle; }
        public static bool operator !=(Scene a, Scene b) { return a.handle != b.handle; }
        public override bool Equals(object o) { return o is Scene && ((Scene)o).handle == handle; }
        public override int GetHashCode() { return handle; }
    }
}

namespace UnityEngine
{
    public enum KeyCode { None = 0, Mouse0 = 323, Mouse1 = 324, F = 102, A = 97, D = 100, S = 115, W = 119,
        Alpha1 = 49, Alpha2 = 50, F1 = 282, F2 = 283, F3 = 284 }
}

namespace UnityEngine
{}

namespace UnityEngine
{
    public partial class CapsuleCollider
    {
        public Vector3 center { get; set; }
        public float height { get; set; }
        public float radius { get; set; }
    }
}
