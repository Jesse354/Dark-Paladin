#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ClankerStudios.DarkPaladin.CameraSystem;
using ClankerStudios.DarkPaladin.Level;
using ClankerStudios.DarkPaladin.Player;

namespace ClankerStudios.DarkPaladin.Combat.Editor
{
    /// <summary>Adds melee combat to an existing Humanoid player. Never creates a player character.</summary>
    public static class MeleeTestPlayerSetup
    {
        [MenuItem("Clanker Studios/Combat/Set Up Selected Humanoid for Melee Test")]
        public static void SetUpSelectedHumanoid()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Exit Play mode before setting up the melee test player.");
                return;
            }

            GameObject selected = Selection.activeGameObject;
            if (selected == null || EditorUtility.IsPersistent(selected) || !selected.scene.IsValid())
            {
                Debug.LogError("Select the paladin in the MeleeTestArena Hierarchy first.");
                return;
            }

            Scene scene = selected.scene;
            MeleeTestArena arena = MeleeTestArenaBuilder.FindArena(scene);
            if (arena == null || arena.playerSpawn == null)
            {
                Debug.LogError("The selected object is not in the melee test arena. Run Clanker Studios > Combat > Build Melee Test Arena first.");
                return;
            }

            ThirdPersonController controller = selected.GetComponentInParent<ThirdPersonController>();
            GameObject root = controller != null ? controller.gameObject : selected;
            if (controller == null)
            {
                Animator parentAnimator = selected.GetComponentInParent<Animator>();
                if (parentAnimator != null) root = parentAnimator.gameObject;
            }

            Animator animator = null;
            Animator[] animators = root.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < animators.Length; i++)
            {
                Animator a = animators[i];
                if (a != null && a.avatar != null && a.avatar.isValid && a.avatar.isHuman)
                {
                    animator = a;
                    break;
                }
            }
            if (animator == null || root.GetComponentInParent<TrainingDummy>() != null)
            {
                Debug.LogError("Select the paladin with an Animator and a valid Humanoid avatar. Check that the FBX Rig > Animation Type is Humanoid.");
                return;
            }

            WeaponDefinition sword = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(MeleeTestArenaBuilder.SwordPath);
            WeaponDefinition axe = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(MeleeTestArenaBuilder.AxePath);
            if (sword == null || axe == null)
            {
                Debug.LogError("Melee arena weapons are missing. Run Clanker Studios > Combat > Build Melee Test Arena first.");
                return;
            }

            foreach (GameObject r in scene.GetRootGameObjects())
            {
                ThirdPersonController[] controllers = r.GetComponentsInChildren<ThirdPersonController>(true);
                for (int i = 0; i < controllers.Length; i++)
                {
                    if (controllers[i].gameObject != root && controllers[i].gameObject.activeInHierarchy)
                    {
                        Debug.LogError("This scene already has another player: " + controllers[i].name + ". Disable or remove it, or select that player instead.");
                        return;
                    }
                }
            }

            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Set up melee test player");
            Undo.RegisterFullObjectHierarchyUndo(root, "Set up melee test player");

            CharacterController cc = root.GetComponent<CharacterController>();
            if (cc == null)
            {
                cc = Undo.AddComponent<CharacterController>(root);
                cc.height = 1.85f;
                cc.radius = 0.35f;
                cc.center = new Vector3(0f, 0.925f, 0f);
                cc.stepOffset = 0.35f;
            }

            LockOnSystem lockOn = Add<LockOnSystem>(root);
            if (controller == null) controller = Undo.AddComponent<ThirdPersonController>(root);
            controller.SetLockOn(lockOn);

            Health health = Add<Health>(root);
            PoiseComponent poise = root.GetComponent<PoiseComponent>();
            if (poise == null)
            {
                poise = Undo.AddComponent<PoiseComponent>(root);
                poise.maxPoise = 60f;
                poise.staggerFrames = 30;
                poise.staggerImmunityFrames = 0;
                poise.regenDelay = 1.5f;
                poise.regenPerSecond = 20f;
            }

            WeaponLoadout loadout = Add<WeaponLoadout>(root);
            loadout.sword = sword;
            loadout.axe = axe;
            loadout.swordUnlocked = true;
            loadout.axeUnlocked = true;
            loadout.startingWeapon = WeaponKind.Sword;
            loadout.switchFrames = 24;
            loadout.swapAtFrame = 10;

            // Use a trigger so the player hurt collider does not interfere with the CharacterController.
            GameObject hurtGo = Child(root.transform, "MeleeTest_PlayerHurtbox");
            CapsuleCollider hurtCollider = hurtGo.GetComponent<CapsuleCollider>();
            if (hurtCollider == null) hurtCollider = Undo.AddComponent<CapsuleCollider>(hurtGo);
            hurtCollider.center = new Vector3(0f, 0.925f, 0f);
            hurtCollider.height = 1.85f;
            hurtCollider.radius = 0.35f;
            hurtCollider.isTrigger = true;
            Hurtbox hurtbox = Add<Hurtbox>(hurtGo);
            hurtbox.teamId = (int)CombatTeam.Player;
            hurtbox.damageableSource = health;
            hurtbox.poise = poise;
            hurtbox.dodgeIFrameSource = null;

            GameObject hitGo = Child(root.transform, "MeleeTest_PlayerHitbox");
            HitboxController hitbox = Add<HitboxController>(hitGo);
            hitbox.origin = root.transform;
            hitbox.teamId = (int)CombatTeam.Player;
            hitbox.hurtboxMask = ~0;

            LockOnSystemAdapter adapter = Add<LockOnSystemAdapter>(root);
            adapter.lockOnSystem = lockOn;

            CombatController combat = Add<CombatController>(root);
            hurtbox.defender = combat;
            combat.loadout = loadout;
            combat.hitbox = hitbox;
            combat.poise = poise;
            combat.lockOnProvider = adapter;
            combat.motorProvider = controller;

            if (combat.inputProvider == null || combat.inputProvider is MeleeTestInput)
                combat.inputProvider = Add<MeleeTestInput>(root);

            ControllerCombatBridge bridge = Add<ControllerCombatBridge>(root);
            bridge.controller = controller;
            bridge.combat = combat;
            bridge.hurtboxes = root.GetComponentsInChildren<Hurtbox>(true);
            Add<DodgeInvulnerabilityBridge>(root);

            // Combat sends the specified attack displacement through Engy's controller.
            Undo.RecordObject(animator, "Disable animation root motion");
            animator.applyRootMotion = false;
            if (animator.runtimeAnimatorController != null)
            {
                CombatAnimatorBridge animation = Add<CombatAnimatorBridge>(root);
                animation.animator = animator;
                combat.anim = animation;
            }

            ThirdPersonCamera follow = null;
            foreach (GameObject r in scene.GetRootGameObjects())
            {
                ThirdPersonCamera[] cameras = r.GetComponentsInChildren<ThirdPersonCamera>(true);
                for (int i = 0; i < cameras.Length; i++)
                {
                    if (cameras[i].gameObject.activeInHierarchy) { follow = cameras[i]; break; }
                }
                if (follow != null) break;
            }
            if (follow == null && arena.fallbackCamera != null)
                follow = Undo.AddComponent<ThirdPersonCamera>(arena.fallbackCamera.gameObject);
            if (follow != null)
            {
                Undo.RecordObject(follow, "Connect melee test camera");
                follow.SetTarget(root.transform, lockOn);
                controller.SetCamera(follow.transform);
                combat.cameraTransform = follow.transform;
                Record(follow);
            }

            root.transform.SetPositionAndRotation(arena.playerSpawn.position, arena.playerSpawn.rotation);
            Undo.RecordObject(arena, "Assign melee test player");
            arena.player = combat;
            Record(arena);

            foreach (Component c in root.GetComponentsInChildren<Component>(true))
                if (c != null) Record(c);

            EditorSceneManager.MarkSceneDirty(scene);
            Undo.CollapseUndoOperations(group);
            Selection.activeGameObject = root;
            Debug.Log("Dark Paladin: " + root.name + " is set up for melee testing. Save the scene, then press Play.");
        }

        static T Add<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            return c != null ? c : Undo.AddComponent<T>(go);
        }

        static GameObject Child(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t != null) return t.gameObject;
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create melee test child");
            go.transform.SetParent(parent, false);
            return go;
        }

        static void Record(UnityEngine.Object obj)
        {
            EditorUtility.SetDirty(obj);
            PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
        }
    }
}
#endif
