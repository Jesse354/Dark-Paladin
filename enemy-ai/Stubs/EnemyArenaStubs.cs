// LOCAL COMPILE-CHECK STUBS ONLY. Never copy into Assets.
using System;

namespace UnityEngine
{
    public partial class GameObject
    {
        public Component GetComponent(Type type) { return null; }
        public Component AddComponent(Type type) { return null; }
    }
    public partial class Component
    {
        public Component GetComponent(Type type) { return gameObject != null ? gameObject.GetComponent(type) : null; }
        public T GetComponentInChildren<T>(bool includeInactive) where T : class { return GetComponentInChildren<T>(); }
    }
    public partial class Transform { public void SetSiblingIndex(int index) { } }
    public partial class Material { public void EnableKeyword(string keyword) { } }
    public static partial class Physics { public static void SyncTransforms() { } }
    public static partial class Debug { public static bool isDebugBuild { get { return true; } } }
    public static class Application { public static bool isEditor { get { return true; } } }
}
namespace UnityEngine.AI
{
    public partial class NavMeshAgent { public float height, baseOffset; }
}
