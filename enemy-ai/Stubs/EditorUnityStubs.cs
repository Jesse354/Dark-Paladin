// LOCAL COMPILE-CHECK STUBS ONLY. Reuses Gamma's combat/.verify/MeleeEditorStubs.cs and EditorStubs.cs.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
// Editor and input compile-check stubs only. Not for Unity Assets.

namespace UnityEngine.SceneManagement
{
    public static class SceneManager
    {
        public static void MoveGameObjectToScene(GameObject go, Scene scene) { go.scene = scene; }
    }
}

namespace UnityEngine.Rendering
{
    public class RenderPipelineAsset : UnityEngine.Object { public Material defaultMaterial { get; set; } }
    public static class GraphicsSettings { public static RenderPipelineAsset currentRenderPipeline { get; set; } }
}

namespace UnityEngine
{
    public partial class Material { public Shader shader { get; set; } }
    public partial class CapsuleCollider
    {
        public int direction { get; set; }
    }
    public class Avatar : Object { public bool isValid { get; set; } public bool isHuman { get; set; } }
    public partial class Animator
    {
        public Avatar avatar { get; set; }
        public bool applyRootMotion { get; set; }
    }
    public static partial class Input
    {
        public static bool GetKeyDown(KeyCode key) { return false; }
        public static bool GetKey(KeyCode key) { return false; }
    }
}

namespace UnityEditor
{
    public class SceneAsset : UnityEngine.Object { }
    public static class EditorApplication { public static bool isPlayingOrWillChangePlaymode { get; set; } }
    public static class Selection { public static GameObject activeGameObject { get; set; } }
    public static partial class EditorUtility { public static bool IsPersistent(UnityEngine.Object o) { return false; } }
    public class SerializedObject
    {
        public SerializedObject(UnityEngine.Object o) { }
        public SerializedProperty FindProperty(string path) { return new SerializedProperty(); }
        public bool ApplyModifiedPropertiesWithoutUndo() { return true; }
    }
    public class SerializedProperty {
        public float floatValue { get; set; }
        public bool boolValue { get; set; }
        public int intValue { get; set; }
        public string stringValue { get; set; }
        public UnityEngine.Object objectReferenceValue { get; set; }
        public int arraySize { get; set; }
        public SerializedProperty GetArrayElementAtIndex(int index) { return new SerializedProperty(); }
        public SerializedProperty FindPropertyRelative(string path) { return new SerializedProperty(); }
    }
    public static class PrefabUtility
    {
        public static GameObject LoadPrefabContents(string path) { return new GameObject(); }
        public static void UnloadPrefabContents(GameObject contents) { }
        public static GameObject SaveAsPrefabAsset(GameObject root, string path, out bool success) { success = true; return root; }
        public static UnityEngine.Object InstantiatePrefab(UnityEngine.Object asset, Scene scene) { return asset; }
        public static void RecordPrefabInstancePropertyModifications(UnityEngine.Object o) { }
    }
    public static class Undo
    {
        public static void IncrementCurrentGroup() { }
        public static int GetCurrentGroup() { return 0; }
        public static void SetCurrentGroupName(string name) { }
        public static void RegisterFullObjectHierarchyUndo(UnityEngine.Object o, string name) { }
        public static T AddComponent<T>(GameObject go) where T : Component { return go.AddComponent<T>(); }
        public static void RecordObject(UnityEngine.Object o, string name) { }
        public static void RegisterCreatedObjectUndo(UnityEngine.Object o, string name) { }
        public static void CollapseUndoOperations(int group) { }
    }
}

namespace UnityEditor.SceneManagement
{
    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }
    public enum OpenSceneMode { Single, Additive, AdditiveWithoutLoading }
    public static class EditorSceneManager
    {
        public static bool SaveCurrentModifiedScenesIfUserWantsTo() { return true; }
        public static Scene NewScene(NewSceneSetup setup, NewSceneMode mode) { return new Scene(); }
        public static Scene OpenScene(string path, OpenSceneMode mode) { return new Scene(); }
        public static bool MarkSceneDirty(Scene scene) { return true; }
        public static bool SaveScene(Scene scene, string path = "", bool saveAsCopy = false) { return true; }
    }
}

// Compile/test stubs only. Not for Unity Assets.

namespace UnityEditor
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class MenuItem : Attribute
    {
        public MenuItem(string itemName) { }
    }

    public static class AssetDatabase
    {
        public static readonly Dictionary<string, UnityEngine.Object> Assets = new Dictionary<string, UnityEngine.Object>();
        public static readonly HashSet<string> Folders = new HashSet<string> { "Assets" };
        public static int Created;

        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object
        {
            UnityEngine.Object o;
            return Assets.TryGetValue(path, out o) ? o as T : null;
        }
        public static UnityEngine.Object LoadMainAssetAtPath(string path)
        {
            UnityEngine.Object o;
            return Assets.TryGetValue(path, out o) ? o : null;
        }
        public static void CreateAsset(UnityEngine.Object asset, string path)
        {
            if (Assets.ContainsKey(path)) throw new InvalidOperationException("Duplicate asset " + path);
            Assets[path] = asset;
            Created++;
        }
        public static bool IsValidFolder(string path) { return Folders.Contains(path); }
        public static string CreateFolder(string parent, string name)
        {
            if (!Folders.Contains(parent)) throw new InvalidOperationException("Missing parent " + parent);
            string p = parent + "/" + name;
            Folders.Add(p);
            return p;
        }
        public static void SaveAssets() { }
        public static void Refresh() { }
        public static bool DeleteAsset(string path) { Assets.Remove(path); return true; }
    }

    public static partial class EditorUtility
    {
        public static void SetDirty(UnityEngine.Object target) { }
    }
}
