using UnityEngine;
using ClankerStudios.DarkPaladin.Player;
using ClankerStudios.DarkPaladin.CameraSystem;
using ClankerStudios.DarkPaladin.Combat;
using ClankerStudios.DarkPaladin.Abilities;

namespace ClankerStudios.DarkPaladin.Core
{
    /// <summary>
    /// Builds a gray test arena from code so the controller and camera can be tested
    /// without authored assets. Runs automatically after the first scene loads if no
    /// ThirdPersonController exists yet. Placeholders only.
    /// </summary>
    public static class ArenaBootstrap
    {
        private static bool _built;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBuild()
        {
            if (_built) return;
            if (Object.FindFirstObjectByType<ThirdPersonController>() != null) return;
            if (TempleLayoutPresent()) BuildPlayerForTemple();
            else Build();
        }

        /// <summary>
        /// True if Michael's temple blockout is in the scene. Checked by type name so this assembly
        /// has no compile dependency on level-systems. His builder runs in Start(), after this hook,
        /// so the builder component is what we look for; the PlayerSpawnPoint may not exist yet.
        /// </summary>
        private static bool TempleLayoutPresent()
        {
            MonoBehaviour[] all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                string n = all[i].GetType().Name;
                if (n == "TempleBlockoutBuilder" || n == "PlayerSpawnPoint") return true;
            }
            return false;
        }

        /// <summary>
        /// Temple mode: no gray arena, dummies or extra light. Spawns the player now (so Michael's
        /// placeholder capsule sees a ThirdPersonController and stays out), then moves it onto the
        /// PlayerSpawnPoint once the blockout has built.
        /// </summary>
        public static void BuildPlayerForTemple()
        {
            if (_built) return;
            _built = true;
            GameObject player = CreatePlayer(null);
            WireCamera(player);
            player.AddComponent<SnapToPlayerSpawnPoint>();
        }

        public static void Build()
        {
            if (_built) return;
            _built = true;

            Material gray = MakeMaterial(new Color(0.45f, 0.45f, 0.47f));
            Material dark = MakeMaterial(new Color(0.28f, 0.28f, 0.30f));
            Material accent = MakeMaterial(new Color(0.55f, 0.42f, 0.32f));

            GameObject root = new GameObject("GrayTestArena");

            CreateBox("Floor", root.transform, new Vector3(0f, -0.25f, 0f), new Vector3(40f, 0.5f, 40f), Quaternion.identity, gray);

            // Ramp: 20 degree incline.
            CreateBox("Ramp", root.transform, new Vector3(-6f, 0.6f, 6f), new Vector3(4f, 0.3f, 8f), Quaternion.Euler(-20f, 0f, 0f), dark);

            // Steep ramp above the slope limit, to test sliding.
            CreateBox("SteepRamp", root.transform, new Vector3(6f, 1.4f, 6f), new Vector3(4f, 0.3f, 6f), Quaternion.Euler(-55f, 0f, 0f), dark);

            // Steps.
            for (int i = 0; i < 5; i++)
            {
                float h = 0.25f * (i + 1);
                CreateBox("Step_" + i, root.transform, new Vector3(0f, h * 0.5f, 8f + i * 0.6f), new Vector3(3f, h, 0.6f), Quaternion.identity, accent);
            }

            // Wall for camera collision.
            CreateBox("CameraWall", root.transform, new Vector3(0f, 2f, -6f), new Vector3(8f, 4f, 0.4f), Quaternion.identity, dark);

            EnsureLight();

            GameObject player = CreatePlayer(root.transform);

            CreateDummy("DummyTarget_A", root.transform, new Vector3(-2.5f, 0f, 5f), accent);
            CreateDummy("DummyTarget_B", root.transform, new Vector3(3f, 0f, 7f), accent);

            WireCamera(player);
        }

        private static void WireCamera(GameObject player)
        {
            ThirdPersonController controller = player.GetComponent<ThirdPersonController>();
            LockOnSystem lockOn = player.GetComponent<LockOnSystem>();
            Camera cam = Camera.main;
            GameObject camGo;
            if (cam == null)
            {
                camGo = new GameObject("MainCamera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            else
            {
                camGo = cam.gameObject;
            }

            ThirdPersonCamera orbit = camGo.GetComponent<ThirdPersonCamera>();
            if (orbit == null) orbit = camGo.AddComponent<ThirdPersonCamera>();
            orbit.SetTarget(player.transform, lockOn);
            controller.SetCamera(camGo.transform);
            controller.SetLockOn(lockOn);
            if (lockOn != null) lockOn.SetCamera(camGo.transform);
        }

        private static GameObject CreatePlayer(Transform parent)
        {
            GameObject player = new GameObject("PlayerPlaceholder");
            if (parent != null) player.transform.SetParent(parent, false);
            player.transform.position = new Vector3(0f, 0.05f, 0f);

            CharacterController cc = player.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.925f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 45f;
            cc.skinWidth = 0.04f;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "CapsuleVisual";
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.925f, 0f);
            visual.transform.localScale = new Vector3(0.7f, 0.925f, 0.7f);
            Collider col = visual.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            Renderer r = visual.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = MakeMaterial(new Color(0.75f, 0.72f, 0.62f));

            // Facing marker so turn direction is visible on the capsule.
            GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "FacingMarker";
            nose.transform.SetParent(player.transform, false);
            nose.transform.localPosition = new Vector3(0f, 1.3f, 0.38f);
            nose.transform.localScale = new Vector3(0.15f, 0.15f, 0.25f);
            Collider noseCol = nose.GetComponent<Collider>();
            if (noseCol != null) Object.Destroy(noseCol);

            player.AddComponent<LockOnSystem>();
            player.AddComponent<ThirdPersonController>();
            player.AddComponent<DodgeInvulnerabilityBridge>();
            player.AddComponent<AbilityController>();
            return player;
        }

        private static void CreateDummy(string name, Transform parent, Vector3 position, Material mat)
        {
            GameObject dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            dummy.name = name;
            dummy.transform.SetParent(parent, false);
            dummy.transform.position = position + new Vector3(0f, 1f, 0f);
            Renderer r = dummy.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            dummy.AddComponent<DummyLockOnTarget>();
        }

        private static void CreateBox(string name, Transform parent, Vector3 position, Vector3 scale, Quaternion rotation, Material mat)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.position = position;
            box.transform.rotation = rotation;
            box.transform.localScale = scale;
            Renderer r = box.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }

        private static void EnsureLight()
        {
            if (Object.FindFirstObjectByType<Light>() != null) return;
            GameObject lightGo = new GameObject("DirectionalLight");
            Light light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Diffuse");
            Material mat = shader != null ? new Material(shader) : new Material(Shader.Find("Sprites/Default"));
            if (mat != null)
            {
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            }
            return mat;
        }
    }
}
