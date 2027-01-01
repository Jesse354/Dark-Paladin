using System;
using UnityEngine;
using UnityEngine.Events;

namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// Interactable captive: the player chooses Free or Leave.
    /// The decision is written to the persistent RunDecisions record (sequel flags) and is
    /// mirrored into checkpoint snapshots. Once chosen it can never be changed, including
    /// after a checkpoint reload or death.
    /// Jesse's decision: prisoner choices have NO gameplay effect in the demo. This is a pure
    /// interaction (Free / Leave prompt, at most a simple placeholder reaction). No gameplay change of any kind. The choice is only recorded quietly in
    /// RunDecisions and the checkpoint snapshot for the full game later.
    /// OnFreed / OnLeft are presentation hooks only (animation, sound, UI).
    /// </summary>
    [AddComponentMenu("Dark Paladin/Level/Prisoner Choice")]
    public class PrisonerChoice : CheckpointPersistentBase
    {
        [SerializeField] string id = "prisoner";
        [SerializeField] string prompt = "A captive is chained here.";
        [SerializeField] string freeLabel = "Free";
        [SerializeField] string leaveLabel = "Leave";

        PrisonerDecision decision = PrisonerDecision.Undecided;

        [Tooltip("Presentation hook only: prisoner was freed. No gameplay effect.")]
        public UnityEvent OnFreed = new UnityEvent();
        [Tooltip("Presentation hook only: prisoner was left. No gameplay effect.")]
        public UnityEvent OnLeft = new UnityEvent();

        /// <summary>Fired once when the decision is made: (choice, decision).</summary>
        public event Action<PrisonerChoice, PrisonerDecision> Decided;

        public override string CheckpointId { get { return id; } }
        public string Id { get { return id; } set { id = value; } }
        public string Prompt { get { return prompt; } set { prompt = value; } }
        public string FreeLabel { get { return freeLabel; } }
        public string LeaveLabel { get { return leaveLabel; } }

        /// <summary>Current decision, reconciled with the persistent record.</summary>
        public PrisonerDecision Decision
        {
            get { SyncFromRun(); return decision; }
        }

        public bool IsDecided { get { return Decision != PrisonerDecision.Undecided; } }

        /// <summary>Prompt to show; empty once decided.</summary>
        public string CurrentPrompt { get { return IsDecided ? "" : prompt; } }

        void Start() { SyncFromRun(); }

        public bool ChooseFree() { return Choose(PrisonerDecision.Freed); }
        public bool ChooseLeave() { return Choose(PrisonerDecision.Left); }

        /// <summary>Returns false if already decided or decision is Undecided.</summary>
        public bool Choose(PrisonerDecision choice)
        {
            if (choice == PrisonerDecision.Undecided) return false;
            SyncFromRun();
            if (decision != PrisonerDecision.Undecided) return false;

            CheckpointManager mgr = CheckpointManager.Instance;
            if (mgr != null && !mgr.Decisions.RecordPrisoner(id, choice))
            {
                // Someone recorded it first; adopt that.
                SyncFromRun();
                return false;
            }
            decision = choice;
            FireOutcome(choice);
            return true;
        }

        void FireOutcome(PrisonerDecision choice)
        {
            if (choice == PrisonerDecision.Freed) OnFreed.Invoke();
            else if (choice == PrisonerDecision.Left) OnLeft.Invoke();
            Action<PrisonerChoice, PrisonerDecision> e = Decided;
            if (e != null) e(this, choice);
        }

        void SyncFromRun()
        {
            CheckpointManager mgr = CheckpointManager.Instance;
            if (mgr == null) return;
            PrisonerDecision recorded = mgr.Decisions.GetPrisoner(id);
            if (recorded != PrisonerDecision.Undecided) decision = recorded;
        }

        public override void CaptureCheckpointState(CheckpointSnapshot snapshot)
        {
            SyncFromRun();
            if (decision != PrisonerDecision.Undecided) snapshot.PrisonerDecisions[id] = decision;
        }

        public override void RestoreCheckpointState(CheckpointSnapshot snapshot)
        {
            // Never roll back: the persistent record wins over the snapshot.
            SyncFromRun();
            if (decision == PrisonerDecision.Undecided)
            {
                PrisonerDecision saved;
                if (snapshot.PrisonerDecisions.TryGetValue(id, out saved) && saved != PrisonerDecision.Undecided)
                {
                    decision = saved;
                    CheckpointManager mgr = CheckpointManager.Instance;
                    if (mgr != null) mgr.Decisions.RecordPrisoner(id, saved);
                }
            }
            // Outcome events are not re-fired on restore.
        }
    }
}
