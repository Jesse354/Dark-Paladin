using System.Text;
using UnityEngine;
using ClankerStudios.DarkPaladin.Combat;
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Development-only enemy AI overlay. F2 toggles the display; F3 restores the encounter.
    /// F1 belongs to Gamma's combat overlay. Release builds keep an inert component so the scene has no missing script.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyDebugOverlay : MonoBehaviour
    {
        public EnemyTestArena arena;
        public bool visible = true;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        readonly StringBuilder text = new StringBuilder(1024);
        GUIStyle style;
#if ENABLE_INPUT_SYSTEM
        InputAction toggle;
        InputAction reset;

        static InputAction MakeKey(string name, string binding)
        {
            var a = new InputAction(name, InputActionType.Button);
            a.AddBinding(binding);
            a.Enable();
            return a;
        }
#endif

        void Awake()
        {
            if (!Application.isEditor && !Debug.isDebugBuild) enabled = false;
        }

        void OnEnable()
        {
            if (arena == null) arena = GetComponentInParent<EnemyTestArena>();
#if ENABLE_INPUT_SYSTEM
            toggle = MakeKey("ToggleEnemyOverlay", "<Keyboard>/f2");
            reset = MakeKey("RespawnEnemyEncounter", "<Keyboard>/f3");
#endif
        }

        void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            Dispose(ref toggle);
            Dispose(ref reset);
#endif
        }

#if ENABLE_INPUT_SYSTEM
        static void Dispose(ref InputAction a)
        {
            if (a == null) return;
            a.Disable();
            a.Dispose();
            a = null;
        }
#endif

        void Update()
        {
            bool pressedToggle = false, pressedReset = false;
#if ENABLE_INPUT_SYSTEM
            pressedToggle = toggle != null && toggle.WasPressedThisFrame();
            pressedReset = reset != null && reset.WasPressedThisFrame();
#elif ENABLE_LEGACY_INPUT_MANAGER
            pressedToggle = Input.GetKeyDown(KeyCode.F2);
            pressedReset = Input.GetKeyDown(KeyCode.F3);
#endif
            if (pressedToggle) visible = !visible;
            if (pressedReset && arena != null) arena.RespawnEncounter();
        }

        void OnGUI()
        {
            if (!visible) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label);
                style.fontSize = 14;
                style.wordWrap = true;
                style.normal.textColor = Color.white;
            }

            text.Length = 0;
            text.AppendLine("Enemy AI - F2 hide/show | F3 respawn encounter");
            if (arena == null || arena.spawner == null)
                text.AppendLine("No enemy encounter assigned.");
            else
                BuildText(arena);

            float width = Mathf.Min(620f, Screen.width - 20f);
            string output = text.ToString();
            int lines = 1, column = 0;
            int columns = (int)Mathf.Max(1f, (width - 16f) / 7.5f);
            for (int i = 0; i < output.Length; i++)
            {
                if (output[i] == '\n') { lines++; column = 0; }
                else if (++column >= columns) { lines++; column = 0; }
            }
            float height = Mathf.Min(Screen.height - 20f, lines * 20f + 16f);
            float x = Mathf.Max(10f, Screen.width - width - 10f);
            Color old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(new Rect(x, 10f, width, height), Texture2D.blackTexture);
            GUI.color = old;
            GUI.Label(new Rect(x + 8f, 18f, width - 16f, height - 16f), output, style);
        }

        void BuildText(EnemyTestArena a)
        {
            EnemyEncounterSpawner s = a.spawner;
            text.Append(s.CheckpointId).Append(" | alive ").Append(s.AliveCount).Append("/").Append(s.SpawnedCount)
                .AppendLine(a.navigationEnabled ? " | NavMesh" : " | straight-line movement");
            if (!a.HasTarget) text.AppendLine("WARNING: no player target found.");

            EnemyBrain last = null;
            bool notified = false;
            for (int i = 0; i < s.SpawnedCount; i++)
            {
                EnemyBrain b = s.GetBrain(i);
                if (b == null) continue;
                text.Append(b.name).Append(": ").Append(b.State.ToString());
                if (b.WaitingToStartAttack)
                    text.Append(" | waiting ").Append(EnemyArenaMath.Seconds(b.CurrentPhaseTimeLeft));
                else if (b.State == EnemyState.Attack)
                    text.Append(" | ").Append(b.CurrentAttackPhase.ToString()).Append(" ")
                        .Append(EnemyArenaMath.Seconds(b.CurrentPhaseTimeLeft)).Append(" left");
                else
                    text.Append(" | no attack phase");
                if (b.InPunishWindow) text.Append(" | punish window");
                text.AppendLine();

                notified |= b.DebugLockOnNotified;
                if (b.DebugGap.HasLast && (last == null || b.DebugGapSequence > last.DebugGapSequence)) last = b;
            }

            AttackTokenService service = a.tokens != null ? a.tokens :
                (AttackTokenService.HasInstance ? AttackTokenService.Instance : null);
            AppendHolders(s, service, TokenPool.Melee, "Melee token: ");
            AppendHolders(s, service, TokenPool.Ranged, "Ranged token: ");

            text.Append("Last telegraph-to-hit: ");
            if (last != null) text.Append(last.DebugGap.Describe()).Append(" - ").Append(last.name);
            else text.Append("--");
            text.AppendLine();

            LockOnSystem l = a.PlayerLockOn;
            text.Append("Lock-on notified of combat start: ").Append(notified ? "yes" : "no");
            text.Append(" | locked on: ").AppendLine(l != null && l.IsLockedOn ? "yes" : "no");
            for (int i = 0; i < s.SpawnedCount; i++)
            {
                EnemyBrain b = s.GetBrain(i);
                if (b != null && b.DebugLockOnNotified)
                    text.Append("  notified by ").AppendLine(b.name);
            }
            if (!string.IsNullOrEmpty(a.LastRestorePath))
                text.Append("Last F3 restore: ").AppendLine(a.LastRestorePath);
        }

        void AppendHolders(EnemyEncounterSpawner s, AttackTokenService service, TokenPool pool, string label)
        {
            text.Append(label);
            if (service == null) { text.AppendLine("none"); return; }
            AttackTokenCoordinator c = service.Coordinator;
            int found = 0;
            int total = c.CountInPool(pool);
            for (int i = 0; i < s.SpawnedCount; i++)
            {
                EnemyBrain b = s.GetBrain(i);
                if (b == null) continue;
                TokenPool held;
                if (c.TryGetPool(b.GetInstanceID(), out held) && held == pool)
                {
                    if (found++ > 0) text.Append(", ");
                    text.Append(b.name);
                }
            }
            if (total > found)
            {
                if (found++ > 0) text.Append(", ");
                text.Append(total - (found - 1)).Append(" other");
            }
            if (found == 0) text.Append("none");
            text.Append(" (").Append(total).Append("/")
                .Append(pool == TokenPool.Melee ? c.MaxMeleeTokens : c.MaxRangedTokens).AppendLine(")");
        }
#else
        void Awake() { enabled = false; }
#endif
    }
}
