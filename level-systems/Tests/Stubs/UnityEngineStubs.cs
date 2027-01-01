// Minimal UnityEngine stand-ins so the level-systems scripts compile and run
// logic tests with mcs/mono, without a Unity install. NOT for use inside Unity.
// Only the API surface the level-systems scripts actually use is modelled.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name = "";
        public static void Destroy(Object o)
        {
            GameObject go = o as GameObject;
            if (go != null) { DestroyTree(go); if (go.transform.parent != null) go.transform.SetParent(null); return; }
            Component c = o as Component;
            if (c != null) { c.ComponentDestroyed = true; c.gameObject.RemoveComponent(c); }
        }
        static void DestroyTree(GameObject go)
        {
            go.Destroyed = true;
            foreach (Transform c in new List<Transform>(go.transform.Children)) DestroyTree(c.gameObject);
        }
        public static void DestroyImmediate(Object o) { Destroy(o); }
        public static void DontDestroyOnLoad(Object o) { }
        public static T FindFirstObjectByType<T>() where T : Object
        {
            foreach (GameObject go in GameObject.AllLive())
            {
                T c = go.GetComponent<T>();
                if (c != null) return c;
            }
            return null;
        }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode mode) where T : Object
        {
            List<T> found = new List<T>();
            foreach (GameObject go in GameObject.AllLive())
                foreach (Component c in go.Components)
                    if (c is T && !found.Contains((T)(object)c)) found.Add((T)(object)c);
            return found.ToArray();
        }
        public static T[] FindObjectsByType<T>(FindObjectsInactive inactive, FindObjectsSortMode mode) where T : Object
        {
            // The stub keeps all live objects; both modes are equivalent for these tests.
            return FindObjectsByType<T>(mode);
        }
        public static implicit operator bool(Object o) { return o != null && !o.IsDestroyed; }
        public static bool operator ==(Object a, Object b)
        {
            bool an = ReferenceEquals(a, null) || a.IsDestroyed;
            bool bn = ReferenceEquals(b, null) || b.IsDestroyed;
            if (an || bn) return an && bn;
            return ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) { return !(a == b); }
        public override bool Equals(object o) { return ReferenceEquals(this, o); }
        public override int GetHashCode() { return base.GetHashCode(); }
        internal virtual bool IsDestroyed { get { return false; } }
    }

    public struct LayerMask
    {
        public static readonly Dictionary<string, int> Layers = new Dictionary<string, int> { { "Default", 0 }, { "Walkable", 6 } };
        public static int NameToLayer(string name)
        {
            int i;
            return Layers.TryGetValue(name, out i) ? i : -1;
        }
    }

    public enum FindObjectsInactive { Exclude, Include }
    public enum FindObjectsSortMode { None, InstanceID }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public enum Space { World, Self }

    public class GameObject : Object
    {
        static readonly List<GameObject> all = new List<GameObject>();
        internal readonly List<Component> Components = new List<Component>();
        internal bool Destroyed;
        bool active = true;
        public string tag = "Untagged";
        public int layer;
        public Transform transform { get; private set; }

        public GameObject() : this("GameObject") { }
        public GameObject(string name)
        {
            this.name = name;
            transform = new Transform();
            transform.gameObject = this;
            Components.Add(transform);
            all.Add(this);
        }

        internal override bool IsDestroyed { get { return Destroyed; } }
        public bool activeSelf { get { return active; } }
        public void SetActive(bool v) { active = v; }
        public bool CompareTag(string t) { return tag == t; }

        internal void RemoveComponent(Component c) { Components.Remove(c); }

        public T AddComponent<T>() where T : Component, new()
        {
            T c = new T();
            c.gameObject = this;
            Components.Add(c);
            c.InternalAwake();
            return c;
        }

        public T GetComponent<T>()
        {
            foreach (Component c in Components) if (c is T) return (T)(object)c;
            return default(T);
        }

        public T GetComponentInParent<T>()
        {
            Transform t = transform;
            while (t != null)
            {
                T c = t.gameObject.GetComponent<T>();
                if (c != null) return c;
                t = t.parent;
            }
            return default(T);
        }

        public T[] GetComponentsInChildren<T>(bool includeInactive)
        {
            List<T> list = new List<T>();
            Collect(transform, list, includeInactive);
            return list.ToArray();
        }

        static void Collect<T>(Transform t, List<T> list, bool includeInactive)
        {
            if (!includeInactive && !t.gameObject.activeSelf) return;
            foreach (Component c in t.gameObject.Components) if (c is T) list.Add((T)(object)c);
            foreach (Transform ch in t.Children) Collect(ch, list, includeInactive);
        }

        public static GameObject CreatePrimitive(PrimitiveType type)
        {
            GameObject go = new GameObject(type.ToString());
            go.AddComponent<MeshRenderer>();
            if (type == PrimitiveType.Cylinder || type == PrimitiveType.Capsule) go.AddComponent<CapsuleCollider>();
            else go.AddComponent<BoxCollider>();
            PrimitiveMarker m = go.AddComponent<PrimitiveMarker>();
            m.Type = type;
            return go;
        }

        public static GameObject FindGameObjectWithTag(string tag)
        {
            foreach (GameObject go in AllLive()) if (go.tag == tag) return go;
            return null;
        }

        public static GameObject Find(string name)
        {
            foreach (GameObject go in AllLive()) if (go.name == name) return go;
            return null;
        }

        internal static List<GameObject> AllLive()
        {
            List<GameObject> live = new List<GameObject>();
            foreach (GameObject go in all) if (!go.Destroyed) live.Add(go);
            return live;
        }

        /// <summary>Test helper: wipe the fake scene.</summary>
        public static void ResetScene() { foreach (GameObject go in all) go.Destroyed = true; all.Clear(); }
    }

    /// <summary>Test helper recording which primitive a GameObject was made from.</summary>
    public class PrimitiveMarker : Component { public PrimitiveType Type; }

    public class Component : Object
    {
        public GameObject gameObject;
        internal bool ComponentDestroyed;
        internal override bool IsDestroyed { get { return ComponentDestroyed || (!ReferenceEquals(gameObject, null) && gameObject.Destroyed); } }
        public Transform transform { get { return gameObject.transform; } }
        internal virtual void InternalAwake() { }
        public T GetComponent<T>() { return gameObject.GetComponent<T>(); }
        public T GetComponentInParent<T>() { return gameObject.GetComponentInParent<T>(); }
        public T[] GetComponentsInChildren<T>(bool includeInactive = false) { return gameObject.GetComponentsInChildren<T>(includeInactive); }
        public bool CompareTag(string t) { return gameObject.CompareTag(t); }
    }

    public class Behaviour : Component { public bool enabled = true; }

    public abstract class MonoBehaviour : Behaviour
    {
        internal override void InternalAwake()
        {
            System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            System.Reflection.MethodInfo awake = GetType().GetMethod("Awake", f, null, Type.EmptyTypes, null);
            if (awake != null) awake.Invoke(this, null);
            System.Reflection.MethodInfo onEnable = GetType().GetMethod("OnEnable", f, null, Type.EmptyTypes, null);
            if (onEnable != null && enabled) onEnable.Invoke(this, null);
        }
    }

    public class Transform : Component, IEnumerable<Transform>
    {
        internal readonly List<Transform> Children = new List<Transform>();
        Transform parent_;
        Vector3 localPosition_;
        Quaternion localRotation_ = Quaternion.identity;
        public Vector3 localScale = Vector3.one;

        public Transform parent { get { return parent_; } }
        public int childCount { get { return Children.Count; } }
        public Transform GetChild(int i) { return Children[i]; }
        public Transform root { get { Transform t = this; while (t.parent_ != null) t = t.parent_; return t; } }

        public void SetParent(Transform p) { SetParent(p, true); }
        public void SetParent(Transform p, bool worldPositionStays)
        {
            Vector3 wp = position; Quaternion wr = rotation;
            if (parent_ != null) parent_.Children.Remove(this);
            parent_ = p;
            if (p != null) p.Children.Add(this);
            if (worldPositionStays) { position = wp; rotation = wr; }
        }

        public Vector3 localPosition { get { return localPosition_; } set { localPosition_ = value; } }
        public Quaternion localRotation { get { return localRotation_; } set { localRotation_ = value; } }

        public Vector3 position
        {
            get { return parent_ == null ? localPosition_ : parent_.position + parent_.rotation * Vector3.Scale(localPosition_, parent_.lossyScale); }
            set { localPosition_ = parent_ == null ? value : Quaternion.Inverse(parent_.rotation) * (value - parent_.position); }
        }
        public Quaternion rotation
        {
            get { return parent_ == null ? localRotation_ : parent_.rotation * localRotation_; }
            set { localRotation_ = parent_ == null ? value : Quaternion.Inverse(parent_.rotation) * value; }
        }
        public Vector3 lossyScale
        {
            get { return parent_ == null ? localScale : Vector3.Scale(parent_.lossyScale, localScale); }
        }
        public Vector3 forward { get { return rotation * Vector3.forward; } }
        public Vector3 eulerAngles { get { return rotation.eulerAngles; } set { rotation = Quaternion.Euler(value.x, value.y, value.z); } }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; }
        public Transform Find(string n) { foreach (Transform c in Children) if (c.gameObject.name == n) return c; return null; }
        public IEnumerator<Transform> GetEnumerator() { return Children.GetEnumerator(); }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() { return Children.GetEnumerator(); }
    }

    public class Collider : Behaviour { public bool isTrigger; }
    public class BoxCollider : Collider { public Vector3 center; public Vector3 size = Vector3.one; }
    public class CapsuleCollider : Collider { public Vector3 center; public float radius = 0.5f; public float height = 2f; }
    public class CharacterController : Collider { }

    public class Renderer : Component { public Material sharedMaterial; public Material material { get { return sharedMaterial; } set { sharedMaterial = value; } } }
    public class MeshRenderer : Renderer { }

    public class Shader : Object { public static Shader Find(string name) { return new Shader { name = name }; } }
    public class Material : Object
    {
        public Shader shader;
        public Color color = Color.white;
        public Material(Shader s) { shader = s; }
        public void SetColor(string prop, Color c) { color = c; }
    }

    public static class Time { public static float time; public static float deltaTime = 1f / 60f; }

    public static class Debug
    {
        public static readonly List<string> Messages = new List<string>();
        public static void Log(object m) { Messages.Add("LOG " + m); }
        public static void LogWarning(object m) { Messages.Add("WARN " + m); }
        public static void LogError(object m) { Messages.Add("ERROR " + m); }
    }

    public static class Gizmos
    {
        public static Color color;
        public static void DrawWireCube(Vector3 c, Vector3 s) { }
        public static void DrawCube(Vector3 c, Vector3 s) { }
        public static void DrawWireSphere(Vector3 c, float r) { }
        public static void DrawSphere(Vector3 c, float r) { }
        public static void DrawLine(Vector3 a, Vector3 b) { }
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
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3 operator -(Vector3 a) { return new Vector3(-a.x, -a.y, -a.z); }
        public static Vector3 operator *(Vector3 a, float d) { return new Vector3(a.x * d, a.y * d, a.z * d); }
        public static Vector3 operator *(float d, Vector3 a) { return a * d; }
        public static Vector3 Scale(Vector3 a, Vector3 b) { return new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); }
        public float magnitude { get { return (float)Math.Sqrt(x * x + y * y + z * z); } }
        public static float Distance(Vector3 a, Vector3 b) { return (a - b).magnitude; }
        public override string ToString() { return "(" + x.ToString("0.##") + ", " + y.ToString("0.##") + ", " + z.ToString("0.##") + ")"; }
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public static Quaternion identity { get { return new Quaternion { w = 1 }; } }
        public static Quaternion Euler(float ex, float ey, float ez)
        {
            // Unity order: Z, X, Y. Only yaw is needed by the blockout, full formula anyway.
            double cx = Math.Cos(ex * Math.PI / 360), sx = Math.Sin(ex * Math.PI / 360);
            double cy = Math.Cos(ey * Math.PI / 360), sy = Math.Sin(ey * Math.PI / 360);
            double cz = Math.Cos(ez * Math.PI / 360), sz = Math.Sin(ez * Math.PI / 360);
            Quaternion q = new Quaternion();
            q.w = (float)(cy * cx * cz + sy * sx * sz);
            q.x = (float)(cy * sx * cz + sy * cx * sz);
            q.y = (float)(sy * cx * cz - cy * sx * sz);
            q.z = (float)(cy * cx * sz - sy * sx * cz);
            return q;
        }
        public static Quaternion Inverse(Quaternion q) { return new Quaternion { x = -q.x, y = -q.y, z = -q.z, w = q.w }; }
        public static Quaternion operator *(Quaternion a, Quaternion b)
        {
            return new Quaternion
            {
                w = a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z,
                x = a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
                y = a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
                z = a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w
            };
        }
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            Vector3 u = new Vector3(q.x, q.y, q.z);
            float s = q.w;
            Vector3 a = u * (2f * Dot(u, v));
            Vector3 b = v * (s * s - Dot(u, u));
            Vector3 c = Cross(u, v) * (2f * s);
            return a + b + c;
        }
        static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        static Vector3 Cross(Vector3 a, Vector3 b) { return new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
        public Vector3 eulerAngles
        {
            get
            {
                double yaw = Math.Atan2(2 * (w * y + x * z), 1 - 2 * (y * y + x * x));
                return new Vector3(0, (float)(yaw * 180 / Math.PI), 0);
            }
        }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return new Color(1, 1, 1); } }
        public static Color gray { get { return new Color(0.5f, 0.5f, 0.5f); } }
        public static Color yellow { get { return new Color(1, 0.92f, 0.016f); } }
        public static Color cyan { get { return new Color(0, 1, 1); } }
        public static Color red { get { return new Color(1, 0, 0); } }
        public static Color green { get { return new Color(0, 1, 0); } }
        public static Color magenta { get { return new Color(1, 0, 1); } }
    }

    public static class Mathf
    {
        public static int Max(int a, int b) { return Math.Max(a, b); }
        public static float Max(float a, float b) { return Math.Max(a, b); }
        public static float Min(float a, float b) { return Math.Min(a, b); }
        public static float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static float Clamp01(float v) { return Clamp(v, 0, 1); }
        public static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static float Abs(float v) { return Math.Abs(v); }
        public static bool Approximately(float a, float b) { return Math.Abs(a - b) < 1e-5f; }
    }

    public class SerializeField : Attribute { }
    public class HideInInspector : Attribute { }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string t) { } }
    public class HeaderAttribute : Attribute { public HeaderAttribute(string t) { } }
    public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public class MinAttribute : Attribute { public MinAttribute(float a) { } }
    public class DisallowMultipleComponent : Attribute { }
    public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    public class AddComponentMenu : Attribute { public AddComponentMenu(string s) { } }
    public class CreateAssetMenuAttribute : Attribute { public string fileName; public string menuName; }
    public class ContextMenu : Attribute { public ContextMenu(string s) { } }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject, new() { return new T(); }
    }
}

namespace UnityEngine.Events
{
    public class UnityEvent
    {
        readonly List<Action> calls = new List<Action>();
        public int InvocationCount { get; private set; }
        public void AddListener(Action a) { calls.Add(a); }
        public void RemoveListener(Action a) { calls.Remove(a); }
        public void Invoke() { InvocationCount++; foreach (Action a in calls.ToArray()) a(); }
    }
    public class UnityEvent<T0>
    {
        readonly List<Action<T0>> calls = new List<Action<T0>>();
        public int InvocationCount { get; private set; }
        public void AddListener(Action<T0> a) { calls.Add(a); }
        public void Invoke(T0 v) { InvocationCount++; foreach (Action<T0> a in calls.ToArray()) a(v); }
    }
}
