using System;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Placeholder telegraph visuals: emissive/color flash through one cached MaterialPropertyBlock
    /// (no material instances, no per-frame allocations) and a projected-area placeholder disc for AoE.
    /// Animation and audio hook the C# events. All visuals here are placeholders, not final art.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Dark Paladin/AI/Telegraph Presenter")]
    public class TelegraphPresenter : MonoBehaviour
    {
        [Tooltip("Renderers to flash. If empty, child renderers are cached on Awake.")]
        [SerializeField] Renderer[] renderers;
        [SerializeField] Color telegraphColor = new Color(1f, 0.82f, 0.35f);      // warm gold placeholder
        [SerializeField] Color unblockableColor = new Color(1f, 0.1f, 0.05f);     // distinct red placeholder
        [SerializeField] Color activeColor = Color.white;
        [SerializeField] float maxEmission = 3f;
        [SerializeField] float pulseHz = 6f;
        [Tooltip("Optional pre-placed ground disc. If empty, a primitive cylinder placeholder is created on first AoE telegraph.")]
        [SerializeField] Transform areaPlaceholder;
        [SerializeField] bool createAreaPlaceholderIfMissing = true;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int ColorId = Shader.PropertyToID("_Color");

        MaterialPropertyBlock block;
        Renderer areaRenderer;
        EnemyAttackDefinition current;
        AttackPhase phase = AttackPhase.Idle;
        float phaseTime;
        bool flashing;
        Color lastColor = new Color(-1f, -1f, -1f);
        Vector3 areaCenter;
        float areaRadius;

        // ---- Hook events for animation / audio / VFX ----
        /// <summary>(presenter, attack, unblockable)</summary>
        public event Action<TelegraphPresenter, EnemyAttackDefinition> TelegraphStarted;
        public event Action<TelegraphPresenter, EnemyAttackDefinition> TelegraphEnded;
        public event Action<TelegraphPresenter, EnemyAttackDefinition> StrikeActive;
        public event Action<TelegraphPresenter, EnemyAttackDefinition> RecoveryStarted;
        public event Action<TelegraphPresenter, EnemyAttackDefinition> AttackFinished;
        public event Action<TelegraphPresenter, EnemyAttackDefinition> AttackCancelled;
        /// <summary>Audio cue hook: (presenter, attack, cue id).</summary>
        public static event Action<TelegraphPresenter, EnemyAttackDefinition, string> AudioCue;
        /// <summary>Static mirror for animation systems that prefer a global hook.</summary>
        public static event Action<TelegraphPresenter, EnemyAttackDefinition, AttackPhase> AnyPhase;

        public EnemyAttackDefinition CurrentAttack { get { return current; } }
        public bool IsUnblockableTelegraph { get { return current != null && current.unblockable; } }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<Renderer>(true);
            if (areaPlaceholder != null)
            {
                areaRenderer = areaPlaceholder.GetComponent<Renderer>();
                areaPlaceholder.gameObject.SetActive(false);
            }
        }

        public void BeginTelegraph(EnemyAttackDefinition attack, Vector3 projectedAreaCenter, float projectedAreaRadius)
        {
            current = attack;
            phase = AttackPhase.Telegraph;
            phaseTime = 0f;
            areaCenter = projectedAreaCenter;
            areaRadius = projectedAreaRadius;
            if (attack == null) return;

            flashing = (attack.telegraphStyle & TelegraphStyle.ColorFlash) != 0;
            if ((attack.telegraphStyle & TelegraphStyle.GroundDecal) != 0 && attack.kind == EnemyAttackKind.Area)
                ShowArea(true);
            if ((attack.telegraphStyle & TelegraphStyle.AudioCue) != 0)
            {
                var a = AudioCue; if (a != null) a(this, attack, attack.audioCueId);
            }
            var t = TelegraphStarted; if (t != null) t(this, attack);
            RaisePhase(AttackPhase.Telegraph);
        }

        public void EnterActive()
        {
            if (current == null) return;
            var te = TelegraphEnded; if (te != null) te(this, current);
            phase = AttackPhase.Active;
            phaseTime = 0f;
            ApplyFlash(activeColor, 1f);
            var s = StrikeActive; if (s != null) s(this, current);
            RaisePhase(AttackPhase.Active);
        }

        public void EnterRecovery()
        {
            if (current == null) return;
            phase = AttackPhase.Recovery;
            phaseTime = 0f;
            ShowArea(false);
            ClearFlash();
            var r = RecoveryStarted; if (r != null) r(this, current);
            RaisePhase(AttackPhase.Recovery);
        }

        public void Finish()
        {
            if (current == null) return;
            var f = AttackFinished; if (f != null) f(this, current);
            ResetVisuals();
        }

        public void Cancel()
        {
            if (current == null) return;
            var c = AttackCancelled; if (c != null) c(this, current);
            ResetVisuals();
        }

        /// <summary>Checkpoint reset: clear any telegraph visuals and state, whether or not an attack is running.</summary>
        public void ClearAll()
        {
            if (current != null) { Cancel(); return; }
            ResetVisuals();
        }

        void ResetVisuals()
        {
            current = null;
            phase = AttackPhase.Idle;
            flashing = false;
            ShowArea(false);
            ClearFlash();
        }

        void Update()
        {
            if (current == null || phase != AttackPhase.Telegraph) return;
            phaseTime += Time.deltaTime;
            if (!flashing) return;
            // Ramp up plus pulse; intensity grows toward the strike so the timing reads.
            float dur = Mathf.Max(0.01f, current.telegraphDuration);
            float ramp = Mathf.Clamp01(phaseTime / dur);
            float pulse = 0.75f + 0.25f * Mathf.Sin(phaseTime * pulseHz * Mathf.PI * 2f);
            Color c = current.unblockable ? unblockableColor : telegraphColor;
            ApplyFlash(c, Mathf.Lerp(0.25f, 1f, ramp) * pulse);
        }

        void ApplyFlash(Color c, float intensity)
        {
            if (renderers == null) return;
            Color e = c * (maxEmission * intensity);
            // Skip redundant writes.
            if (Mathf.Abs(e.r - lastColor.r) < 0.01f && Mathf.Abs(e.g - lastColor.g) < 0.01f && Mathf.Abs(e.b - lastColor.b) < 0.01f) return;
            lastColor = e;
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || r == areaRenderer) continue;
                r.GetPropertyBlock(block);
                block.SetColor(EmissionId, e);
                block.SetColor(BaseColorId, Color.Lerp(Color.white, c, intensity * 0.6f));
                block.SetColor(ColorId, Color.Lerp(Color.white, c, intensity * 0.6f));
                r.SetPropertyBlock(block);
            }
        }

        void ClearFlash()
        {
            if (renderers == null) return;
            lastColor = new Color(-1f, -1f, -1f);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || r == areaRenderer) continue;
                r.GetPropertyBlock(block);
                block.SetColor(EmissionId, Color.black);
                block.SetColor(BaseColorId, Color.white);
                block.SetColor(ColorId, Color.white);
                r.SetPropertyBlock(block);
            }
        }

        void ShowArea(bool show)
        {
            if (show && areaPlaceholder == null && createAreaPlaceholderIfMissing)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "AoE Telegraph Placeholder";
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                areaPlaceholder = go.transform;
                areaRenderer = go.GetComponent<Renderer>();
            }
            if (areaPlaceholder == null) return;
            if (show)
            {
                areaPlaceholder.position = areaCenter + Vector3.up * 0.03f;
                areaPlaceholder.localScale = new Vector3(areaRadius * 2f, 0.02f, areaRadius * 2f);
            }
            areaPlaceholder.gameObject.SetActive(show);
        }

        void RaisePhase(AttackPhase p)
        {
            var a = AnyPhase; if (a != null) a(this, current, p);
        }

        void OnDisable() { ResetVisuals(); }
    }
}
