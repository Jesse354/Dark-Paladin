using System;
using System.Reflection;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>Optional AI Navigation package access. No compile-time reference to Unity.AI.Navigation.</summary>
    public static class EnemyArenaNavigation
    {
        public const string SurfaceTypeName = "Unity.AI.Navigation.NavMeshSurface";

        public static Type FindSurfaceType()
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type t = assemblies[i].GetType(SurfaceTypeName, false);
                if (t != null && typeof(Component).IsAssignableFrom(t)) return t;
            }
            return null;
        }

        public static Component GetSurface(GameObject go)
        {
            Type t = FindSurfaceType();
            return t != null && go != null ? go.GetComponent(t) : null;
        }

        public static void Set(Component c, string property, object value)
        {
            PropertyInfo p = c.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.Instance);
            if (p == null || !p.CanWrite) throw new InvalidOperationException("NavMeshSurface has no writable " + property + ".");
            if (p.PropertyType.IsEnum && value is string) value = Enum.Parse(p.PropertyType, (string)value);
            p.SetValue(c, value, null);
        }

        public static UnityEngine.Object Data(Component c)
        {
            if (c == null) return null;
            PropertyInfo p = c.GetType().GetProperty("navMeshData", BindingFlags.Public | BindingFlags.Instance);
            return p != null ? p.GetValue(c, null) as UnityEngine.Object : null;
        }

        public static bool Build(Component c)
        {
            if (c == null) return false;
            try
            {
                MethodInfo m = c.GetType().GetMethod("BuildNavMesh", BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
                if (m == null) throw new MissingMethodException(c.GetType().FullName, "BuildNavMesh");
                m.Invoke(c, null);
                return Data(c) != null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[EnemyTestArena] NavMesh bake failed; enemies use straight-line movement. " + e.Message);
                return false;
            }
        }
    }
}
