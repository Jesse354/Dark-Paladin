#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using ClankerStudios.DarkPaladin.Combat;
using ClankerStudios.DarkPaladin.Level;
using ClankerStudios.DarkPaladin.Player;
using MeleeBuilder = ClankerStudios.DarkPaladin.Combat.Editor.MeleeTestArenaBuilder;

namespace ClankerStudios.DarkPaladin.AI.Editor
{
    /// <summary>Builds or updates the enemy AI test arena in place. All visuals are primitive placeholders.</summary>
    public static class EnemyTestArenaBuilder
    {
        public const string SceneFolder = "Assets/_Project/AI/Scenes";
        public const string ScenePath = SceneFolder + "/EnemyTestArena.unity";
        public const string DataFolder = "Assets/_Project/AI/Data";
        public const string PrefabFolder = DataFolder + "/Prefabs";
        public const string ArrowPrefabPath = PrefabFolder + "/EnemyArrow_Placeholder.prefab";
        public const string NavMeshPath = DataFolder + "/EnemyTestArena_NavMesh.asset";
        public const string RootName = "EnemyTestArena";
        public const string SpawnName = "PlayerSpawnPoint";
        public const string CheckpointId = "test.enc01";

        static readonly string[] Kinds = { "Swordsman", "Archer", "Shield" };
        static readonly string[] Materials = { "Floor", "Wall", "Ledge", "Swordsman", "Archer", "Shield", "Facing", "Arrow" };

        public static string EnemyPath(string kind) { return DataFolder + "/PROPOSAL_Enemy_" + kind + ".asset"; }
        public static string WeaknessPath(string kind) { return DataFolder + "/PROPOSAL_Weakness_" + kind + ".asset"; }
        public static string PrefabPath(string kind) { return PrefabFolder + "/PROPOSAL_" + kind + ".prefab"; }
        public static string AttackPath(string id) { return DataFolder + "/PROPOSAL_Attack_" + id + ".asset"; }
        public static string MaterialPath(string key) { return DataFolder + "/Mat_" + key + ".mat"; }

        [MenuItem("Clanker Studios/AI/Build Enemy Test Arena")]
        public static void BuildEnemyTestArena()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Exit Play mode before building the enemy test arena.");
                return;
            }

            EnemyDefinition[] proposals = { ExampleEnemyLibrary.Swordsman(), ExampleEnemyLibrary.Archer(), ExampleEnemyLibrary.ShieldCultist() };
            try
            {
                try { CheckDestinations(proposals); }
                catch (InvalidOperationException e)
                {
                    Debug.LogError(e.Message);
                    return;
                }
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

                Scene scene;
                if (AssetDatabase.LoadMainAssetAtPath(ScenePath) != null)
                    scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                else
                    scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                EnemyTestArena arena = FindArena(scene);
                if (arena == null)
                {
                    foreach (GameObject r in scene.GetRootGameObjects())
                    {
                        if (r.name == RootName)
                        {
                            Debug.LogError("Cannot build enemy test arena: " + RootName + " exists but is not an enemy test arena.");
                            return;
                        }
                    }
                }

                EnsureFolder(SceneFolder);
                EnsureFolder(DataFolder);
                EnsureFolder(PrefabFolder);

                Type surfaceType = EnemyArenaNavigation.FindSurfaceType();
                bool navigation = surfaceType != null;

                var mats = new Dictionary<string, Material>();
                mats["Floor"] = MaterialAsset("Floor", new Color(0.36f, 0.36f, 0.39f), false);
                mats["Wall"] = MaterialAsset("Wall", new Color(0.22f, 0.21f, 0.26f), false);
                mats["Ledge"] = MaterialAsset("Ledge", new Color(0.43f, 0.35f, 0.48f), false);
                mats["Swordsman"] = MaterialAsset("Swordsman", new Color(0.65f, 0.25f, 0.22f), true);
                mats["Archer"] = MaterialAsset("Archer", new Color(0.25f, 0.55f, 0.30f), true);
                mats["Shield"] = MaterialAsset("Shield", new Color(0.22f, 0.40f, 0.72f), true);
                mats["Facing"] = MaterialAsset("Facing", new Color(0.95f, 0.90f, 0.65f), false);
                mats["Arrow"] = MaterialAsset("Arrow", new Color(1f, 0.85f, 0.35f), true);

                var prefabs = new GameObject[Kinds.Length];
                for (int i = 0; i < Kinds.Length; i++)
                {
                    EnemyDefinition def = EnsureEnemyData(Kinds[i], proposals[i]);
                    prefabs[i] = EnsureEnemyPrefab(Kinds[i], def, mats[Kinds[i]], mats["Facing"], navigation);
                }
                ArrowProjectile arrow = EnsureArrowPrefab(mats["Arrow"], mats["Facing"]);

                MeleeBuilder.EnsureSharedWeapons();
                WeaponDefinition sword = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(MeleeBuilder.SwordPath);
                WeaponDefinition axe = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(MeleeBuilder.AxePath);
                if (sword == null || axe == null)
                {
                    Debug.LogError("Enemy test arena was not built because the shared melee weapons are missing.");
                    return;
                }

                if (arena == null)
                {
                    GameObject root = new GameObject(RootName);
                    SceneManager.MoveGameObjectToScene(root, scene);
                    arena = root.AddComponent<EnemyTestArena>();
                }
                arena.gameObject.SetActive(true);
                arena.enabled = true;
                arena.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                arena.transform.localScale = Vector3.one;

                int walkable = LayerMask.NameToLayer("Walkable");
                if (walkable < 0)
                {
                    Debug.LogWarning("[AI] Layer 'Walkable' is not defined. Using Default; add Walkable in Project Settings > Tags and Layers and rebuild.");
                    walkable = 0;
                }

                float half = EnemyArenaMath.FloorSize * 0.5f;
                Box(arena.transform, "Floor (20 x 20 m)", mats["Floor"], new Vector3(0f, -0.25f, 0f),
                    new Vector3(EnemyArenaMath.FloorSize, 0.5f, EnemyArenaMath.FloorSize), walkable);
                Box(arena.transform, "Archer Ledge (3 m)", mats["Ledge"], new Vector3(0f, EnemyArenaMath.LedgeHeight * 0.5f, 11f),
                    new Vector3(EnemyArenaMath.LedgeHalfWidth * 2f, EnemyArenaMath.LedgeHeight, 4f), walkable);

                Box(arena.transform, "Wall West", mats["Wall"], new Vector3(-half - 0.25f, 1.5f, 0f), new Vector3(0.5f, 3f, 21f), 0);
                Box(arena.transform, "Wall East", mats["Wall"], new Vector3(half + 0.25f, 1.5f, 0f), new Vector3(0.5f, 3f, 21f), 0);
                Box(arena.transform, "Wall South", mats["Wall"], new Vector3(0f, 1.5f, -half - 0.25f), new Vector3(20f, 3f, 0.5f), 0);
                float segment = half - EnemyArenaMath.LedgeHalfWidth;
                float segmentX = EnemyArenaMath.LedgeHalfWidth + segment * 0.5f;
                Box(arena.transform, "Wall North West", mats["Wall"], new Vector3(-segmentX, 1.5f, half + 0.25f), new Vector3(segment, 3f, 0.5f), 0);
                Box(arena.transform, "Wall North East", mats["Wall"], new Vector3(segmentX, 1.5f, half + 0.25f), new Vector3(segment, 3f, 0.5f), 0);

                GameObject lightGo = Child(arena.transform, "Directional Light");
                Light light = Ensure<Light>(lightGo);
                light.type = LightType.Directional;
                light.color = Color.white;
                light.intensity = 1.1f;
                lightGo.transform.localRotation = Quaternion.Euler(50f, -30f, 0f);

                PlayerSpawnPoint spawnPoint = EnsureSpawn(scene, arena);
                Transform spawn = spawnPoint.transform;

                EnsureCamera(scene, arena, spawn);

                GameObject routeGo = Child(arena.transform, "PatrolRoute");
                PatrolRoute route = Ensure<PatrolRoute>(routeGo);
                route.RouteId = "test.patrol01";
                route.Loop = true;
                route.Waypoints.Clear();
                for (int i = 0; i < EnemyArenaMath.WaypointCount; i++)
                {
                    GameObject wp = Child(routeGo.transform, EnemyArenaMath.WaypointName(i));
                    wp.transform.position = new Vector3(EnemyArenaMath.WaypointX(i), 0f, EnemyArenaMath.WaypointZ(i));
                    wp.transform.SetSiblingIndex(i);
                    route.AddWaypoint(wp.transform);
                }
                EditorUtility.SetDirty(route);

                GameObject zoneGo = Child(arena.transform, "EnemySpawnZone");
                zoneGo.transform.localPosition = new Vector3(0f, 0f, 3f);
                zoneGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                zoneGo.transform.localScale = Vector3.one;
                EnemySpawnZone zone = Ensure<EnemySpawnZone>(zoneGo);
                zone.ZoneId = "test.zone01";
                zone.Size = new Vector3(8f, 0.2f, 4f);
                zone.PatrolRoute = route;
                zone.SuggestedCount = 4;
                EditorUtility.SetDirty(zone);

                GameObject anchorGo = Child(arena.transform, "ArcherSpawnAnchor");
                anchorGo.transform.localPosition = new Vector3(EnemyArenaMath.ArcherX, EnemyArenaMath.LedgeHeight, EnemyArenaMath.ArcherZ);
                anchorGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

                GameObject tokenGo = Child(arena.transform, "Attack Token Service");
                AttackTokenService tokens = Ensure<AttackTokenService>(tokenGo);
                tokens.enabled = true;
                tokens.maxMeleeAttackers = 1;
                tokens.maxRangedAttackers = 1;
                EditorUtility.SetDirty(tokens);

                GameObject poolGo = Child(arena.transform, "Enemy Arrow Pool");
                poolGo.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                EnemyArrowPool pool = Ensure<EnemyArrowPool>(poolGo);
                pool.arrowPrefab = arrow;
                pool.poolSize = 16;
                pool.arrowHitMask = ~0;
                EditorUtility.SetDirty(pool);

                GameObject spawnerGo = Child(arena.transform, "EnemyEncounterSpawner");
                EnemyEncounterSpawner spawner = Ensure<EnemyEncounterSpawner>(spawnerGo);
                var w = new Wire(spawner);
                w.String("checkpointId", CheckpointId);
                w.Ref("spawnZone", zone);
                w.Ref("encounter", null);
                w.Bool("autoFindEncounter", false);
                w.Bool("spawnOnEncounterStart", false);
                w.Ref("arrowPool", pool);
                w.Ref("testArena", arena.transform);
                w.Bool("testArenaNavigation", navigation);
                w.Ref("tokenService", tokens);
                w.ArrayRefs("preplacedEnemies", new UnityEngine.Object[0]);
                SerializedProperty entries = w.Prop("entries");
                entries.arraySize = 3;
                int[] counts = { 2, 1, 1 };
                for (int i = 0; i < 3; i++)
                {
                    SerializedProperty e = entries.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("enemyPrefab").objectReferenceValue = prefabs[i];
                    e.FindPropertyRelative("count").intValue = counts[i];
                    e.FindPropertyRelative("spawnAnchor").objectReferenceValue = i == 1 ? anchorGo.transform : null;
                    e.FindPropertyRelative("holdPosition").boolValue = i == 1;
                }
                w.Apply();

                GameObject combatGo = Child(arena.transform, "Player Combat Setup");
                MeleeTestArena combat = Ensure<MeleeTestArena>(combatGo);
                // Migrate only the old generated weapons. Keep weapons Jesse assigned himself.
                WeaponDefinition oldSword = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(DataFolder + "/Player_Sword.asset");
                WeaponDefinition oldAxe = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(DataFolder + "/Player_Axe.asset");
                if (combat.autoSword == null || (oldSword != null && combat.autoSword == oldSword)) combat.autoSword = sword;
                if (combat.autoAxe == null || (oldAxe != null && combat.autoAxe == oldAxe)) combat.autoAxe = axe;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (WeaponLoadout loadout in root.GetComponentsInChildren<WeaponLoadout>(true))
                    {
                        bool changed = false;
                        if (oldSword != null && loadout.sword == oldSword) { loadout.sword = sword; changed = true; }
                        if (oldAxe != null && loadout.axe == oldAxe) { loadout.axe = axe; changed = true; }
                        if (changed)
                        {
                            EditorUtility.SetDirty(loadout);
                            PrefabUtility.RecordPrefabInstancePropertyModifications(loadout);
                        }
                    }
                }
                combat.playerSpawn = spawn;
                // Used only for Gamma's player equipment routine. Its own Update would also notify lock-on.
                combat.enabled = false;
                EditorUtility.SetDirty(combat);

                arena.playerSpawn = spawn;
                arena.spawner = spawner;
                arena.tokens = tokens;
                arena.combatSetup = combat;

                // Keep the player already placed, exactly where it is.
                if (arena.player != null && arena.player.gameObject.scene != scene) arena.player = null;
                if (arena.player == null) arena.player = FindPlayer(scene);

                arena.navigationEnabled = false;
                if (surfaceType != null)
                {
                    Component surface = arena.GetComponent(surfaceType);
                    if (surface == null) surface = arena.gameObject.AddComponent(surfaceType);
                    EnemyArenaNavigation.Set(surface, "collectObjects", "Children");
                    EnemyArenaNavigation.Set(surface, "layerMask", (LayerMask)(1 << walkable));
                    Behaviour b = surface as Behaviour;
                    if (b != null) b.enabled = true;
                    Physics.SyncTransforms();
                    arena.navigationEnabled = EnemyArenaNavigation.Build(surface);
                    if (arena.navigationEnabled) SaveNavMesh(surface);
                    EditorUtility.SetDirty(surface);
                }
                else
                {
                    Debug.LogWarning("[AI] AI Navigation package (NavMeshSurface) not found. The enemy test arena will use straight-line movement.");
                }

                var spawnerNav = new Wire(spawner);
                spawnerNav.Bool("testArenaNavigation", arena.navigationEnabled);
                spawnerNav.Apply();

                GameObject overlayGo = Child(arena.transform, "Enemy Debug Overlay (F2)");
                EnemyDebugOverlay overlay = Ensure<EnemyDebugOverlay>(overlayGo);
                overlay.arena = arena;
                EditorUtility.SetDirty(overlay);

                EditorUtility.SetDirty(arena);
                EditorSceneManager.MarkSceneDirty(scene);
                AssetDatabase.SaveAssets();
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                {
                    Debug.LogError("Could not save " + ScenePath + ".");
                    return;
                }
                Selection.activeGameObject = spawn.gameObject;
                Debug.Log("Dark Paladin: built " + ScenePath + ". Press Play; Engy's ArenaBootstrap spawns the player if none is placed. F2 toggles enemy AI data, F3 respawns the encounter.");
            }
            finally
            {
                for (int i = 0; i < proposals.Length; i++)
                {
                    EnemyDefinition p = proposals[i];
                    if (p == null) continue;
                    for (int j = 0; j < p.attacks.Length; j++)
                        if (p.attacks[j] != null) UnityEngine.Object.DestroyImmediate(p.attacks[j]);
                    UnityEngine.Object.DestroyImmediate(p);
                }
            }
        }

        static void CheckDestinations(EnemyDefinition[] proposals)
        {
            Check<SceneAsset>(ScenePath);
            CheckPrefab<ArrowProjectile>(ArrowPrefabPath);
            if (AssetDatabase.LoadMainAssetAtPath(NavMeshPath) != null && AssetDatabase.LoadMainAssetAtPath(NavMeshPath).GetType().Name != "NavMeshData")
                throw new InvalidOperationException("Cannot build enemy test arena: " + NavMeshPath + " contains a different asset type.");

            for (int i = 0; i < Kinds.Length; i++)
            {
                Check<EnemyDefinition>(EnemyPath(Kinds[i]));
                Check<WeaknessProfile>(WeaknessPath(Kinds[i]));
                CheckPrefab<EnemyBrain>(PrefabPath(Kinds[i]));
                foreach (EnemyAttackDefinition a in proposals[i].attacks)
                    Check<EnemyAttackDefinition>(AttackPath(a.attackId));
            }
            foreach (string m in Materials) Check<Material>(MaterialPath(m));
            MeleeBuilder.CheckSharedWeapons();
        }

        static void Check<T>(string path) where T : UnityEngine.Object
        {
            UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing != null && !(existing is T))
                throw new InvalidOperationException("Cannot build enemy test arena: " + path + " already contains a different asset type.");
        }

        static void CheckPrefab<T>(string path) where T : Component
        {
            UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing == null) return;
            GameObject go = existing as GameObject;
            if (go == null || go.GetComponent<T>() == null)
                throw new InvalidOperationException("Cannot build enemy test arena: " + path + " contains an unrelated asset.");
        }

        static EnemyDefinition EnsureEnemyData(string kind, EnemyDefinition proposal)
        {
            bool newWeakness;
            WeaknessProfile weakness = GetOrCreate<WeaknessProfile>(WeaknessPath(kind), out newWeakness);
            if (newWeakness && kind == "Shield")
            {
                weakness.restrictGuardBreak = true;
                weakness.guardBreakOnlyBy = WeaponKind.Axe;
                weakness.attacksFromSideOrBackBypassGuard = true;
            }
            if (newWeakness && kind == "Archer") weakness.interruptDrawOnHit = true;
            EditorUtility.SetDirty(weakness);

            var attacks = new EnemyAttackDefinition[proposal.attacks.Length];
            for (int i = 0; i < attacks.Length; i++)
            {
                bool created;
                attacks[i] = GetOrCreate<EnemyAttackDefinition>(AttackPath(proposal.attacks[i].attackId), out created);
                if (created)
                {
                    CopyFields(proposal.attacks[i], attacks[i]);
                    EditorUtility.SetDirty(attacks[i]);
                }
            }

            bool newEnemy;
            EnemyDefinition enemy = GetOrCreate<EnemyDefinition>(EnemyPath(kind), out newEnemy);
            if (newEnemy)
            {
                CopyFields(proposal, enemy);
                enemy.attacks = attacks;
            }
            if (enemy.weaknessProfile == null) enemy.weaknessProfile = weakness;
            EditorUtility.SetDirty(enemy);
            return enemy;
        }

        // Existing assets are preserved on rebuild so Jesse's tuning survives.
        static void CopyFields<T>(T from, T to) where T : ScriptableObject
        {
            foreach (FieldInfo f in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (!f.IsInitOnly) f.SetValue(to, f.GetValue(from));
        }

        static GameObject EnsureEnemyPrefab(string kind, EnemyDefinition def, Material bodyMat, Material facingMat, bool navigation)
        {
            string path = PrefabPath(kind);
            bool existing = AssetDatabase.LoadMainAssetAtPath(path) != null;
            GameObject root = existing ? PrefabUtility.LoadPrefabContents(path) : new GameObject("PROPOSAL_" + kind);
            try
            {
                root.transform.localPosition = Vector3.zero;
                root.transform.localRotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;
                root.layer = 0;

                // Gamma's HitboxController looks for Hurtbox on the collider's own GameObject.
                CapsuleCollider col = Ensure<CapsuleCollider>(root);
                col.center = new Vector3(0f, 0.925f, 0f);
                col.height = 1.85f;
                col.radius = 0.35f;
                col.direction = 1;
                col.isTrigger = false;

                Health health = Ensure<Health>(root);
                var hw = new Wire(health);
                hw.Float("maxHealth", def.maxHealth);
                hw.Bool("startFull", true);
                hw.Apply();

                PoiseComponent poise = Ensure<PoiseComponent>(root);
                if (!existing)
                {
                    poise.maxPoise = 40f;
                    poise.staggerFrames = 45;
                    poise.guardBrokenFrames = 90;
                    poise.guardBrokenDamageMultiplier = 1.25f;
                    poise.regenDelay = 2f;
                    poise.regenPerSecond = 15f;
                }

                WeaknessProfileHolder weakness = Ensure<WeaknessProfileHolder>(root);
                weakness.profile = def.weaknessProfile;

                Hurtbox hurtbox = Ensure<Hurtbox>(root);
                hurtbox.damageableSource = health;
                hurtbox.poise = poise;
                hurtbox.weaknessSource = weakness;
                hurtbox.defender = null;
                hurtbox.dodgeIFrameSource = null;
                hurtbox.teamId = (int)CombatTeam.Enemy;
                hurtbox.canBlock = def.canGuard;
                hurtbox.isBlocking = false;
                hurtbox.blockArcDegrees = 120f;
                hurtbox.chipDamageFraction = 0f;

                GameObject body = PrimitiveChild(root.transform, "Body (placeholder)", PrimitiveType.Capsule, bodyMat, false);
                Place(body, new Vector3(0f, 0.925f, 0f), Quaternion.identity, new Vector3(0.7f, 0.925f, 0.7f));
                GameObject face = PrimitiveChild(root.transform, "Facing +Z (placeholder)", PrimitiveType.Cube, facingMat, false);
                Place(face, new Vector3(0f, 1.5f, 0.36f), Quaternion.identity, new Vector3(0.25f, 0.15f, 0.22f));

                GameObject right = Child(root.transform, "Hand_Prop_R");
                right.transform.localPosition = new Vector3(0.45f, 1.2f, 0.15f);
                GameObject left = Child(root.transform, "Hand_Prop_L");
                left.transform.localPosition = new Vector3(-0.48f, 1.4f, 0.45f);
                if (kind == "Archer")
                {
                    GameObject bow = PrimitiveChild(left.transform, "Bow (placeholder)", PrimitiveType.Cube, facingMat, false);
                    Place(bow, Vector3.zero, Quaternion.identity, new Vector3(0.06f, 1.1f, 0.08f));
                }
                else
                {
                    GameObject sword = PrimitiveChild(right.transform, "Sword (placeholder)", PrimitiveType.Cube, facingMat, false);
                    Place(sword, new Vector3(0f, 0f, 0.4f), Quaternion.identity, new Vector3(0.07f, 0.07f, 0.9f));
                }
                if (kind == "Shield")
                {
                    GameObject shield = PrimitiveChild(left.transform, "Shield (placeholder)", PrimitiveType.Cube, facingMat, false);
                    Place(shield, new Vector3(0.2f, -0.4f, 0f), Quaternion.identity, new Vector3(0.65f, 0.8f, 0.08f));
                }

                GameObject chest = Child(root.transform, "Chest Aim Point");
                chest.transform.localPosition = new Vector3(0f, 1.3f, 0f);

                Transform bowOrigin = left.transform;
                if (kind == "Archer")
                {
                    GameObject origin = Child(left.transform, "Arrow Origin");
                    origin.transform.localPosition = new Vector3(0f, 0f, 0.1f);
                    bowOrigin = origin.transform;
                }

                NavMeshAgent agent = root.GetComponent<NavMeshAgent>();
                if (navigation)
                {
                    agent = Ensure<NavMeshAgent>(root);
                    agent.radius = 0.35f;
                    agent.height = 1.85f;
                    agent.baseOffset = 0f;
                    agent.updateRotation = false;
                }
                if (agent != null) agent.enabled = navigation && kind != "Archer";

                CombatEventAdapter reactions = Ensure<CombatEventAdapter>(root);
                var rw = new Wire(reactions); rw.Ref("poise", poise); rw.Apply();

                EnemyCombatState combat = Ensure<EnemyCombatState>(root);
                var cw = new Wire(combat);
                cw.Ref("definition", def); cw.Ref("health", health); cw.Ref("reactions", reactions); cw.Apply();

                TelegraphPresenter presenter = Ensure<TelegraphPresenter>(root);
                var tw = new Wire(presenter);
                tw.ArrayRefs("renderers", new UnityEngine.Object[] { body.GetComponent<Renderer>() });
                tw.Apply();

                EnemyStrikeDelivery delivery = Ensure<EnemyStrikeDelivery>(root);
                var dw = new Wire(delivery);
                dw.Int("teamId", (int)CombatTeam.Enemy);
                dw.Ref("bowOrigin", kind == "Archer" ? bowOrigin : null);
                dw.Apply();

                EnemyBrain brain = Ensure<EnemyBrain>(root);
                var bw = new Wire(brain);
                bw.Ref("definition", def);
                bw.Ref("combat", combat);
                bw.Ref("reactions", reactions);
                bw.Ref("presenter", presenter);
                bw.Ref("strikeDelivery", delivery);
                bw.Ref("ownHurtbox", hurtbox);
                bw.Bool("holdPosition", kind == "Archer");
                bw.Bool("ignoreCharacterSightBlockers", true);
                bw.Apply();

                EnemyLockOnTarget lockOn = Ensure<EnemyLockOnTarget>(root);
                var lw = new Wire(lockOn);
                lw.Ref("chestPoint", chest.transform);
                lw.Ref("combat", combat);
                lw.Ref("brain", brain);
                lw.Apply();

                return SavePrefab(root, path);
            }
            finally { ReleasePrefab(root, existing); }
        }

        static ArrowProjectile EnsureArrowPrefab(Material shaftMat, Material tipMat)
        {
            bool existing = AssetDatabase.LoadMainAssetAtPath(ArrowPrefabPath) != null;
            GameObject root = existing ? PrefabUtility.LoadPrefabContents(ArrowPrefabPath) : new GameObject("EnemyArrow_Placeholder");
            try
            {
                root.transform.localPosition = Vector3.zero;
                root.transform.localRotation = Quaternion.identity;
                root.transform.localScale = Vector3.one;
                ArrowProjectile arrow = Ensure<ArrowProjectile>(root);
                arrow.hitMask = ~0;
                // The projectile's forward is +Z. A cube along Z shows the same direction as the flight.
                GameObject shaft = PrimitiveChild(root.transform, "Shaft (placeholder)", PrimitiveType.Cube, shaftMat, false);
                Place(shaft, Vector3.zero, Quaternion.identity, new Vector3(0.05f, 0.05f, 0.9f));
                GameObject tip = PrimitiveChild(root.transform, "Tip +Z (placeholder)", PrimitiveType.Cube, tipMat, false);
                Place(tip, new Vector3(0f, 0f, 0.5f), Quaternion.identity, new Vector3(0.12f, 0.12f, 0.16f));
                return SavePrefab(root, ArrowPrefabPath).GetComponent<ArrowProjectile>();
            }
            finally { ReleasePrefab(root, existing); }
        }

        static GameObject SavePrefab(GameObject root, string path)
        {
            bool success;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path, out success);
            if (!success) throw new InvalidOperationException("Could not save prefab: " + path);
            return saved;
        }

        static void ReleasePrefab(GameObject root, bool existing)
        {
            if (existing) PrefabUtility.UnloadPrefabContents(root);
            else UnityEngine.Object.DestroyImmediate(root);
        }

        static void SaveNavMesh(Component surface)
        {
            UnityEngine.Object data = EnemyArenaNavigation.Data(surface);
            if (data == null || EditorUtility.IsPersistent(data)) return;
            // Replace only the NavMesh asset previously generated by this builder.
            if (AssetDatabase.LoadMainAssetAtPath(NavMeshPath) != null) AssetDatabase.DeleteAsset(NavMeshPath);
            AssetDatabase.CreateAsset(data, NavMeshPath);
        }

        static PlayerSpawnPoint EnsureSpawn(Scene scene, EnemyTestArena arena)
        {
            var found = new List<PlayerSpawnPoint>();
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                PlayerSpawnPoint[] points = r.GetComponentsInChildren<PlayerSpawnPoint>(true);
                for (int i = 0; i < points.Length; i++) if (points[i] != null) found.Add(points[i]);
            }
            PlayerSpawnPoint preferred = arena.playerSpawn != null ? arena.playerSpawn.GetComponent<PlayerSpawnPoint>() : null;
            PlayerSpawnPoint chosen = MeleeTestArena.ChooseSpawn(found, preferred);
            if (chosen == null)
            {
                GameObject go = Child(arena.transform, SpawnName);
                go.transform.localPosition = new Vector3(EnemyArenaMath.PlayerX, 0f, EnemyArenaMath.PlayerZ);
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                chosen = go.AddComponent<PlayerSpawnPoint>();
            }
            chosen.gameObject.SetActive(true);
            chosen.enabled = true;
            if (found.Count > 1)
                Debug.LogWarning("[AI] The enemy test arena contains more than one PlayerSpawnPoint. Kept " + chosen.name +
                    "; remove the others so Engy's bootstrap uses the same one.");
            EditorUtility.SetDirty(chosen);
            return chosen;
        }

        static Transform FindPlayer(Scene scene)
        {
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                ThirdPersonController[] controllers = r.GetComponentsInChildren<ThirdPersonController>(true);
                for (int i = 0; i < controllers.Length; i++)
                    if (controllers[i] != null && controllers[i].GetComponent<TrainingDummy>() == null)
                        return controllers[i].transform;
            }
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                PlayerMarker[] markers = r.GetComponentsInChildren<PlayerMarker>(true);
                if (markers.Length > 0 && markers[0] != null) return markers[0].transform;
            }
            return null;
        }

        static void EnsureCamera(Scene scene, EnemyTestArena arena, Transform spawn)
        {
            Transform existing = arena.transform.Find("Fallback Camera");
            if (existing == null)
            {
                foreach (GameObject r in scene.GetRootGameObjects())
                {
                    Camera[] cameras = r.GetComponentsInChildren<Camera>(true);
                    for (int i = 0; i < cameras.Length; i++)
                        if (cameras[i] != null && cameras[i].CompareTag("MainCamera")) return;
                }
            }
            GameObject go = Child(arena.transform, "Fallback Camera");
            Ensure<Camera>(go);
            Ensure<AudioListener>(go);
            Ensure<MeleeArenaFallbackCamera>(go);
            go.tag = "MainCamera";
            Vector3 position = spawn.position + spawn.rotation * new Vector3(0f, 5f, -3f);
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(spawn.position + spawn.rotation * new Vector3(0f, 1f, 5f) - position);
        }

        public static EnemyTestArena FindArena(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                EnemyTestArena a = root.GetComponent<EnemyTestArena>();
                if (a != null) return a;
            }
            return null;
        }

        static T GetOrCreate<T>(string path, out bool created) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            created = asset == null;
            if (!created) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Material MaterialAsset(string key, Color color, bool emissive)
        {
            string path = MaterialPath(key);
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
            if (shader == null) throw new InvalidOperationException("No suitable shader found for the enemy test arena.");

            Material mat = existing;
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (emissive && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static T Ensure<T>(GameObject go) where T : Component, new()
        {
            T c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }

        static GameObject Child(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null)
            {
                if (t.GetComponent<ThirdPersonController>() != null || t.GetComponent<PlayerMarker>() != null)
                    throw new InvalidOperationException("Cannot rebuild over the placed player: " + name);
                // Never activate a parent containing the placed player if that would change the user's setup.
                if (t.GetComponentsInChildren<ThirdPersonController>(true).Length == 0)
                    t.gameObject.SetActive(true);
                return t.gameObject;
            }
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject PrimitiveChild(Transform parent, string name, PrimitiveType type, Material material, bool keepCollider)
        {
            Transform t = parent.Find(name);
            GameObject go;
            if (t == null)
            {
                go = GameObject.CreatePrimitive(type);
                go.name = name;
                go.transform.SetParent(parent, false);
            }
            else go = Child(parent, name);

            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }
            else Ensure<BoxCollider>(go);

            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = material;
            return go;
        }

        static void Box(Transform parent, string name, Material mat, Vector3 position, Vector3 scale, int layer)
        {
            GameObject go = PrimitiveChild(parent, name, PrimitiveType.Cube, mat, true);
            Place(go, position, Quaternion.identity, scale);
            go.layer = layer;
        }

        static void Place(GameObject go, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = scale;
        }

        static void EnsureFolder(string folder)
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

        sealed class Wire
        {
            readonly SerializedObject obj;
            readonly UnityEngine.Object target;

            public Wire(UnityEngine.Object target) { this.target = target; obj = new SerializedObject(target); }

            public SerializedProperty Prop(string name)
            {
                SerializedProperty p = obj.FindProperty(name);
                if (p == null) throw new InvalidOperationException(target.GetType().Name + " has no serialized property '" + name + "'.");
                return p;
            }

            public void Ref(string name, UnityEngine.Object value) { Prop(name).objectReferenceValue = value; }
            public void String(string name, string value) { Prop(name).stringValue = value; }
            public void Bool(string name, bool value) { Prop(name).boolValue = value; }
            public void Float(string name, float value) { Prop(name).floatValue = value; }
            public void Int(string name, int value) { Prop(name).intValue = value; }

            public void ArrayRefs(string name, UnityEngine.Object[] values)
            {
                SerializedProperty p = Prop(name);
                p.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                    p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            public void Apply()
            {
                obj.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(target);
            }
        }
    }
}
#endif
