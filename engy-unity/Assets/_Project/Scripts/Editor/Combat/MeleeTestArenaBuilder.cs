#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ClankerStudios.DarkPaladin.Level;

namespace ClankerStudios.DarkPaladin.Combat.Editor
{
    public static class MeleeTestArenaBuilder
    {
        public const string SceneFolder = "Assets/_Project/Combat/Scenes";
        public const string ScenePath = SceneFolder + "/MeleeTestArena.unity";
        public const string DataFolder = "Assets/_Project/Combat/Data/MeleeArena";
        public const string PrefabFolder = "Assets/_Project/Combat/Prefabs";
        public const string DummyPrefabPath = PrefabFolder + "/TrainingDummy.prefab";
        public const string GuardPrefabPath = PrefabFolder + "/TrainingDummy_Guard.prefab";
        public const string WeaknessPath = DataFolder + "/Weakness_Neutral.asset";
        public const string SwordPath = DataFolder + "/Weapon_Sword_MeleeArena.asset";
        public const string AxePath = DataFolder + "/Weapon_Axe_MeleeArena.asset";
        public const string RootName = "MeleeTestArena";
        public const string SpawnName = "PlayerSpawnPoint";
        const string LegacySpawnName = "PLAYER SPAWN POINT - place paladin here, facing +Z";

        [MenuItem("Clanker Studios/Combat/Build Melee Test Arena")]
        public static void BuildMeleeTestArena()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Exit Play mode before building the melee test arena.");
                return;
            }

            try { CheckDestinations(); }
            catch (InvalidOperationException e)
            {
                Debug.LogError(e.Message);
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            CombatAssetPresets.CreatePipelineTestAssets();
            string[] pipeline =
            {
                CombatAssetPresets.SwordLight1Path, CombatAssetPresets.AxeHeavyPath, CombatAssetPresets.BowPath,
                CombatAssetPresets.SwordWeaponPath, CombatAssetPresets.AxeWeaponPath, CombatAssetPresets.BowWeaponPath
            };
            for (int i = 0; i < pipeline.Length; i++)
            {
                if (AssetDatabase.LoadMainAssetAtPath(pipeline[i]) == null)
                {
                    Debug.LogError("Melee test arena was not built because " + pipeline[i] + " is missing.");
                    return;
                }
            }

            Scene scene;
            if (AssetDatabase.LoadMainAssetAtPath(ScenePath) != null)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            else
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            EnsureFolder(SceneFolder);
            EnsureFolder(DataFolder);
            EnsureFolder(PrefabFolder);

            WeaknessProfile weakness = EnsureMeleeAssets();

            Material floorMat = MaterialAsset("Floor", new Color(0.38f, 0.39f, 0.41f));
            Material dummyMat = MaterialAsset("Dummy", new Color(0.65f, 0.43f, 0.25f));
            Material guardMat = MaterialAsset("Guard", new Color(0.25f, 0.42f, 0.72f));
            Material facingMat = MaterialAsset("Facing", new Color(0.95f, 0.90f, 0.65f));

            EnsurePrefab(DummyPrefabPath, false, weakness, dummyMat, facingMat);
            EnsurePrefab(GuardPrefabPath, true, weakness, guardMat, facingMat);

            MeleeTestArena arena = FindArena(scene);
            if (arena == null)
            {
                GameObject root = new GameObject(RootName);
                SceneManager.MoveGameObjectToScene(root, scene);
                arena = root.AddComponent<MeleeTestArena>();
            }
            arena.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            arena.transform.localScale = Vector3.one;

            bool created;
            GameObject floor = PrimitiveChild(arena.transform, "Floor (16 x 16 m)", PrimitiveType.Cube, floorMat, true, out created);
            Place(floor, new Vector3(0f, -0.25f, 0f), Quaternion.identity, new Vector3(MeleeArenaValues.FloorSize, 0.5f, MeleeArenaValues.FloorSize));

            GameObject lightGo = Child(arena.transform, "Directional Light", out created);
            Light light = Ensure<Light>(lightGo);
            light.type = LightType.Directional;
            light.color = Color.white;
            light.intensity = 1.1f;
            lightGo.transform.localRotation = Quaternion.Euler(50f, -30f, 0f);

            GameObject spawn = EnsureSpawn(scene, arena);
            Vector3 spawnPosition = spawn.transform.position;
            Quaternion spawnRotation = spawn.transform.rotation;

            GameObject cameraGo = Child(arena.transform, "Fallback Camera", out created);
            Camera camera = Ensure<Camera>(cameraGo);
            Ensure<AudioListener>(cameraGo);
            Ensure<MeleeArenaFallbackCamera>(cameraGo);
            cameraGo.tag = "MainCamera";
            Vector3 cameraPosition = spawnPosition + spawnRotation * new Vector3(0f, 5f, -3f);
            cameraGo.transform.position = cameraPosition;
            cameraGo.transform.rotation = Quaternion.LookRotation(spawnPosition + spawnRotation * new Vector3(0f, 1f, 5f) - cameraPosition);

            var dummies = new TrainingDummy[MeleeArenaValues.DummyCount];
            for (int i = 0; i < dummies.Length; i++)
            {
                string name = MeleeArenaValues.DummyNames[i];
                Transform existing = arena.transform.Find(name);
                TrainingDummy dummy = existing != null ? existing.GetComponent<TrainingDummy>() : null;
                if (existing != null && dummy == null)
                {
                    Debug.LogError("Cannot build melee test arena: " + name + " exists but is not a training dummy.");
                    return;
                }
                if (dummy == null)
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(i == MeleeArenaValues.GuardIndex ? GuardPrefabPath : DummyPrefabPath);
                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    instance.name = name;
                    instance.transform.SetParent(arena.transform, false);
                    dummy = instance.GetComponent<TrainingDummy>();
                }

                float x, z;
                MeleeArenaValues.DummyOffset(i, out x, out z);
                dummy.transform.position = spawnPosition + spawnRotation * new Vector3(x, 0f, z);
                dummy.transform.rotation = Quaternion.LookRotation(spawnRotation * new Vector3(-x, 0f, -z));
                dummy.transform.localScale = Vector3.one;
                dummy.arena = arena;
                dummy.gameObject.SetActive(true);
                Record(dummy.transform);
                Record(dummy);
                dummies[i] = dummy;
            }

            GameObject overlayGo = Child(arena.transform, "Combat Debug Overlay (F1)", out created);
            CombatDebugOverlay overlay = Ensure<CombatDebugOverlay>(overlayGo);
            overlay.arena = arena;

            arena.dummies = dummies;
            arena.playerSpawn = spawn.transform;
            arena.autoSword = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(SwordPath);
            arena.autoAxe = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AxePath);
            arena.fallbackCamera = camera;
            // Keep a previously assigned player only while it still belongs to this scene.
            if (arena.player != null && arena.player.gameObject.scene != scene) arena.player = null;
            if (arena.player == null)
            {
                foreach (GameObject r in scene.GetRootGameObjects())
                {
                    CombatController c = r.GetComponentInChildren<CombatController>();
                    if (c != null && c.GetComponent<TrainingDummy>() == null) { arena.player = c; break; }
                }
            }

            EditorUtility.SetDirty(arena);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("Could not save " + ScenePath + ".");
                return;
            }
            Selection.activeGameObject = spawn;
            Debug.Log("Dark Paladin: built " + ScenePath + ". Press Play to let Engy's ArenaBootstrap spawn the player at Michael's PlayerSpawnPoint. Set Up Selected Humanoid for Melee Test is a fallback.");
        }

        static void CheckDestinations()
        {
            Check<AttackDefinition>(CombatAssetPresets.SwordLight1Path);
            Check<AttackDefinition>(CombatAssetPresets.AxeHeavyPath);
            Check<BowDefinition>(CombatAssetPresets.BowPath);
            Check<WeaponDefinition>(CombatAssetPresets.SwordWeaponPath);
            Check<WeaponDefinition>(CombatAssetPresets.AxeWeaponPath);
            Check<WeaponDefinition>(CombatAssetPresets.BowWeaponPath);
            Check<SceneAsset>(ScenePath);
            Check<WeaknessProfile>(WeaknessPath);
            Check<WeaponDefinition>(SwordPath);
            Check<WeaponDefinition>(AxePath);
            Check<GameObject>(DummyPrefabPath);
            Check<GameObject>(GuardPrefabPath);
            foreach (MeleeArenaValues.Attack a in MeleeArenaValues.ExtraAttacks)
                Check<AttackDefinition>(AttackPath(a.Key));
            foreach (string m in new[] { "Floor", "Dummy", "Guard", "Facing" })
                Check<Material>(DataFolder + "/Mat_" + m + ".mat");

            CheckPrefab(DummyPrefabPath);
            CheckPrefab(GuardPrefabPath);
        }

        static void CheckPrefab(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null && prefab.GetComponent<TrainingDummy>() == null)
                throw new InvalidOperationException("Cannot build melee test arena: " + path + " contains an unrelated prefab.");
        }

        static void Check<T>(string path) where T : UnityEngine.Object
        {
            UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing != null && !(existing is T))
                throw new InvalidOperationException("Cannot build melee test arena: " + path + " already contains a different asset type.");
        }

        public static string AttackPath(string key) { return DataFolder + "/Attack_" + key + ".asset"; }

        /// <summary>Checks the shared melee weapons before another test arena uses them.</summary>
        public static void CheckSharedWeapons()
        {
            Check<AttackDefinition>(CombatAssetPresets.SwordLight1Path);
            Check<AttackDefinition>(CombatAssetPresets.AxeHeavyPath);
            Check<WeaponDefinition>(SwordPath);
            Check<WeaponDefinition>(AxePath);
            foreach (MeleeArenaValues.Attack a in MeleeArenaValues.ExtraAttacks)
                Check<AttackDefinition>(AttackPath(a.Key));
        }

        /// <summary>Creates any missing full-combo weapons for another test arena, without opening the melee scene or resetting existing assets.</summary>
        public static void EnsureSharedWeapons()
        {
            CheckSharedWeapons();
            EnsureFolder(CombatAssetPresets.Folder);
            EnsureFolder(DataFolder);
            if (AssetDatabase.LoadAssetAtPath<AttackDefinition>(CombatAssetPresets.SwordLight1Path) == null)
            {
                AttackDefinition a = GetOrCreate<AttackDefinition>(CombatAssetPresets.SwordLight1Path);
                CombatPresetValues.ApplySwordLight1(a);
                EditorUtility.SetDirty(a);
            }
            if (AssetDatabase.LoadAssetAtPath<AttackDefinition>(CombatAssetPresets.AxeHeavyPath) == null)
            {
                AttackDefinition a = GetOrCreate<AttackDefinition>(CombatAssetPresets.AxeHeavyPath);
                CombatPresetValues.ApplyAxeHeavyOverhead(a);
                EditorUtility.SetDirty(a);
            }
            EnsureMeleeAssets(true);
        }

        static WeaknessProfile EnsureMeleeAssets(bool preserveExisting = false)
        {
            var attacks = new Dictionary<string, AttackDefinition>();
            foreach (MeleeArenaValues.Attack spec in MeleeArenaValues.ExtraAttacks)
            {
                bool keep = preserveExisting && AssetDatabase.LoadAssetAtPath<AttackDefinition>(AttackPath(spec.Key)) != null;
                AttackDefinition a = GetOrCreate<AttackDefinition>(AttackPath(spec.Key));
                if (!keep)
                {
                    spec.Apply(a);
                    EditorUtility.SetDirty(a);
                }
                attacks.Add(spec.Key, a);
            }

            if (!preserveExisting || AssetDatabase.LoadAssetAtPath<WeaponDefinition>(SwordPath) == null)
            {
                WeaponDefinition sword = GetOrCreate<WeaponDefinition>(SwordPath);
                CombatPresetValues.ApplySwordWeapon(sword, AssetDatabase.LoadAssetAtPath<AttackDefinition>(CombatAssetPresets.SwordLight1Path));
                sword.lightCombo = new[]
                {
                    AssetDatabase.LoadAssetAtPath<AttackDefinition>(CombatAssetPresets.SwordLight1Path),
                    attacks["Sword_Light2"], attacks["Sword_Light3"]
                };
                sword.heavy = attacks["Sword_Heavy"];
                sword.heavyForward = attacks["Sword_HeavyLunge"];
                sword.thrust = attacks["Sword_Thrust"];
                sword.riposte = attacks["Sword_Riposte"];
                EditorUtility.SetDirty(sword);
            }

            if (!preserveExisting || AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AxePath) == null)
            {
                WeaponDefinition axe = GetOrCreate<WeaponDefinition>(AxePath);
                CombatPresetValues.ApplyAxeWeapon(axe, AssetDatabase.LoadAssetAtPath<AttackDefinition>(CombatAssetPresets.AxeHeavyPath));
                axe.lightCombo = new[] { attacks["Axe_Light1"], attacks["Axe_Light2"], attacks["Axe_Light3"] };
                EditorUtility.SetDirty(axe);
            }

            // Neutral multipliers keep the first test's damage equal to the specification.
            if (preserveExisting)
                return AssetDatabase.LoadAssetAtPath<WeaknessProfile>(WeaknessPath);

            WeaknessProfile weakness = GetOrCreate<WeaknessProfile>(WeaknessPath);
            EditorUtility.SetDirty(weakness);
            return weakness;
        }

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Material MaterialAsset(string key, Color color)
        {
            string path = DataFolder + "/Mat_" + key + ".mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            UnityEngine.Rendering.RenderPipelineAsset pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            Shader shader = null;
            if (pipeline != null)
            {
                string type = pipeline.GetType().Name;
                shader = Shader.Find(type.Contains("HDRenderPipeline") ? "HDRP/Lit" : "Universal Render Pipeline/Lit");
                if (shader == null && pipeline.defaultMaterial != null) shader = pipeline.defaultMaterial.shader;
            }
            else
            {
                shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Diffuse");
            }
            if (shader == null) throw new InvalidOperationException("No suitable shader found for the melee test arena.");

            Material mat = existing;
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void EnsurePrefab(string path, bool guarding, WeaknessProfile profile, Material bodyMat, Material facingMat)
        {
            bool existingPrefab = AssetDatabase.LoadMainAssetAtPath(path) != null;
            GameObject root = existingPrefab ? PrefabUtility.LoadPrefabContents(path) : new GameObject(guarding ? "TrainingDummy_Guard" : "TrainingDummy");
            try
            {
                root.transform.localPosition = Vector3.zero;
                root.transform.localRotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;

                // HitboxController looks for Hurtbox on the collider's own GameObject.
                CapsuleCollider col = Ensure<CapsuleCollider>(root);
                col.center = new Vector3(0f, 0.925f, 0f);
                col.height = 1.85f;
                col.radius = 0.35f;
                col.direction = 1;
                col.isTrigger = false;

                Health health = Ensure<Health>(root);
                SerializedObject serialized = new SerializedObject(health);
                SerializedProperty max = serialized.FindProperty("maxHealth");
                SerializedProperty full = serialized.FindProperty("startFull");
                if (max != null) max.floatValue = MeleeArenaValues.DummyHealth;
                if (full != null) full.boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                PoiseComponent poise = Ensure<PoiseComponent>(root);
                // All arena dummies use cultist values so the specified stagger can be tested.
                poise.maxPoise = 40f;
                poise.staggerFrames = 45;
                poise.guardBrokenFrames = 90;
                poise.guardBrokenDamageMultiplier = 1.25f;
                poise.regenDelay = 2f;
                poise.regenPerSecond = 15f;

                WeaknessProfileHolder weakness = Ensure<WeaknessProfileHolder>(root);
                weakness.profile = profile;

                Hurtbox hurtbox = Ensure<Hurtbox>(root);
                hurtbox.damageableSource = health;
                hurtbox.poise = poise;
                hurtbox.weaknessSource = weakness;
                hurtbox.defender = null;
                hurtbox.dodgeIFrameSource = null;
                hurtbox.teamId = (int)CombatTeam.Enemy;
                hurtbox.canBlock = guarding;
                hurtbox.isBlocking = guarding;
                hurtbox.blockArcDegrees = 120f;
                hurtbox.chipDamageFraction = 0f;

                TrainingDummy dummy = Ensure<TrainingDummy>(root);
                dummy.health = health;
                dummy.hurtbox = hurtbox;
                dummy.poise = poise;
                dummy.weakness = weakness;
                dummy.arena = null;
                dummy.startingHealth = MeleeArenaValues.DummyHealth;
                dummy.guarding = guarding;
                dummy.autoAttack = guarding;

                bool created;
                GameObject body = PrimitiveChild(root.transform, "Body (placeholder)", PrimitiveType.Capsule, bodyMat, false, out created);
                Place(body, new Vector3(0f, 0.925f, 0f), Quaternion.identity, new Vector3(0.7f, 0.925f, 0.7f));
                GameObject face = PrimitiveChild(root.transform, "Facing (placeholder)", PrimitiveType.Cube, facingMat, false, out created);
                Place(face, new Vector3(0f, 1.5f, 0.34f), Quaternion.identity, new Vector3(0.25f, 0.15f, 0.2f));
                if (guarding)
                {
                    GameObject shield = PrimitiveChild(root.transform, "Shield (placeholder)", PrimitiveType.Cube, facingMat, false, out created);
                    Place(shield, new Vector3(0f, 1f, 0.42f), Quaternion.identity, new Vector3(0.65f, 0.8f, 0.08f));
                }

                bool success;
                PrefabUtility.SaveAsPrefabAsset(root, path, out success);
                if (!success) throw new InvalidOperationException("Could not save training dummy prefab: " + path);
            }
            finally
            {
                if (existingPrefab) PrefabUtility.UnloadPrefabContents(root);
                else UnityEngine.Object.DestroyImmediate(root);
            }
        }

        static GameObject EnsureSpawn(Scene scene, MeleeTestArena arena)
        {
            int count;
            PlayerSpawnPoint chosen = arena.EnsureSceneSpawn(scene.GetRootGameObjects(), SpawnName, LegacySpawnName, out count);
            GameObject spawn = chosen.gameObject;

            // Remove only the visual children created by the previous arena builder.
            RemoveLegacyMarker(spawn.transform, "Spawn marker (no collider)");
            RemoveLegacyMarker(spawn.transform, "Spawn forward (no collider)");

            Record(chosen);
            Record(spawn);
            if (count > 1)
                Debug.LogWarning("[Combat] The melee test arena contains more than one PlayerSpawnPoint. Kept " + spawn.name +
                    " for the arena; remove the other spawn points so Engy's bootstrap uses the same one.");
            return spawn;
        }

        static void RemoveLegacyMarker(Transform spawn, string name)
        {
            Transform marker = spawn.Find(name);
            if (marker == null) return;
            // Preserve anything the user parented to the old marker.
            var children = new List<Transform>();
            foreach (Transform child in marker) children.Add(child);
            foreach (Transform child in children) child.SetParent(spawn, true);
            UnityEngine.Object.DestroyImmediate(marker.gameObject);
        }

        public static MeleeTestArena FindArena(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                MeleeTestArena a = root.GetComponent<MeleeTestArena>();
                if (a != null) return a;
            }
            return null;
        }

        internal static T Ensure<T>(GameObject go) where T : Component, new()
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static GameObject Child(Transform parent, string name, out bool created)
        {
            Transform t = parent.Find(name);
            created = t == null;
            if (t != null)
            {
                t.gameObject.SetActive(true);
                return t.gameObject;
            }
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject PrimitiveChild(Transform parent, string name, PrimitiveType type, Material material, bool keepCollider, out bool created)
        {
            Transform t = parent.Find(name);
            GameObject go;
            created = t == null;
            if (created)
            {
                go = GameObject.CreatePrimitive(type);
                go.name = name;
                go.transform.SetParent(parent, false);
            }
            else go = t.gameObject;

            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = material;
            return go;
        }

        static void Place(GameObject go, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
        }

        static void Record(UnityEngine.Object obj)
        {
            EditorUtility.SetDirty(obj);
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        }

        internal static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
