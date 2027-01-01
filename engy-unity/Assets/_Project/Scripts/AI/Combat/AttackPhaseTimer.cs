using System;

namespace ClankerStudios.DarkPaladin.AI
{
    public enum AttackPhase
    {
        Idle = 0,
        Telegraph = 1,
        Active = 2,
        Recovery = 3,
        Complete = 4,
    }

    /// <summary>
    /// Deterministic telegraph -> active -> recovery timer. Engine-free (uses plain floats) so it is unit tested.
    /// Zero-length phases are skipped. Large dt values correctly cross several phases.
    /// </summary>
    public sealed class AttackPhaseTimer
    {
        public AttackPhase Phase { get; private set; }
        public float PhaseElapsed { get; private set; }
        public float TelegraphDuration { get; private set; }
        public float ActiveDuration { get; private set; }
        public float RecoveryDuration { get; private set; }

        /// <summary>Fired on every phase entry, including the first and Complete.</summary>
        public event Action<AttackPhase> PhaseEntered;
        /// <summary>Fired once when the active phase begins (the strike "resolves").</summary>
        public event Action BecameActive;

        public bool IsRunning { get { return Phase == AttackPhase.Telegraph || Phase == AttackPhase.Active || Phase == AttackPhase.Recovery; } }

        /// <summary>0..1 progress through the current phase.</summary>
        public float PhaseProgress
        {
            get
            {
                float d = DurationOf(Phase);
                return d <= 0f ? 1f : Math.Min(1f, PhaseElapsed / d);
            }
        }

        public AttackPhaseTimer() { Phase = AttackPhase.Idle; }

        public void Begin(float telegraph, float active, float recovery)
        {
            TelegraphDuration = Math.Max(0f, telegraph);
            ActiveDuration = Math.Max(0f, active);
            RecoveryDuration = Math.Max(0f, recovery);
            PhaseElapsed = 0f;
            Phase = AttackPhase.Idle;
            Advance();
        }

        public void Begin(EnemyAttackDefinition a, float telegraphMultiplier = 1f)
        {
            if (a == null) { Begin(0f, 0f, 0f); return; }
            Begin(a.telegraphDuration * Math.Max(0f, telegraphMultiplier), a.activeDuration, a.recoveryDuration);
        }

        public void Cancel()
        {
            Phase = AttackPhase.Idle;
            PhaseElapsed = 0f;
        }

        public void Tick(float dt)
        {
            if (!IsRunning || dt <= 0f) return;
            PhaseElapsed += dt;
            int guard = 0;
            while (IsRunning && PhaseElapsed >= DurationOf(Phase) && guard++ < 8)
            {
                PhaseElapsed -= DurationOf(Phase);
                Advance();
            }
            if (!IsRunning) PhaseElapsed = 0f;
        }

        /// <summary>Seconds until the active phase begins; 0 if already active or later; -1 if idle.</summary>
        public float TimeUntilActive
        {
            get
            {
                if (Phase == AttackPhase.Telegraph) return Math.Max(0f, TelegraphDuration - PhaseElapsed);
                if (Phase == AttackPhase.Active || Phase == AttackPhase.Recovery || Phase == AttackPhase.Complete) return 0f;
                return -1f;
            }
        }

        float DurationOf(AttackPhase p)
        {
            switch (p)
            {
                case AttackPhase.Telegraph: return TelegraphDuration;
                case AttackPhase.Active: return ActiveDuration;
                case AttackPhase.Recovery: return RecoveryDuration;
                default: return 0f;
            }
        }

        void Advance()
        {
            // Move to the next non-zero phase.
            AttackPhase next = Phase;
            for (int i = 0; i < 4; i++)
            {
                next = Next(next);
                if (next == AttackPhase.Complete || DurationOf(next) > 0f) break;
            }
            Phase = next;
            if (Phase == AttackPhase.Complete) PhaseElapsed = 0f;
            var entered = PhaseEntered;
            if (entered != null) entered(Phase);
            if (Phase == AttackPhase.Active)
            {
                var a = BecameActive;
                if (a != null) a();
            }
        }

        static AttackPhase Next(AttackPhase p)
        {
            switch (p)
            {
                case AttackPhase.Idle: return AttackPhase.Telegraph;
                case AttackPhase.Telegraph: return AttackPhase.Active;
                case AttackPhase.Active: return AttackPhase.Recovery;
                default: return AttackPhase.Complete;
            }
        }
    }
}
