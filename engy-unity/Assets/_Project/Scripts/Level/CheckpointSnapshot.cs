using System;
using System.Collections.Generic;

namespace ClankerStudios.DarkPaladin.Level
{
    public enum PrisonerDecision { Undecided = 0, Freed = 1, Left = 2 }

    /// <summary>
    /// Plain-data record of the world at the moment a checkpoint was activated.
    /// Holds player health, cleared encounters, door open states and prisoner decisions.
    /// Prisoner decisions stored here are informational: the authoritative record is
    /// RunDecisions, because a choice can never be undone by a checkpoint reload.
    /// </summary>
    [Serializable]
    public class CheckpointSnapshot
    {
        public string CheckpointId = "";
        public float PlayerHealth;
        public float PlayerMaxHealth;
        public HashSet<string> ClearedEncounters = new HashSet<string>();
        public Dictionary<string, bool> DoorOpen = new Dictionary<string, bool>();
        public Dictionary<string, PrisonerDecision> PrisonerDecisions = new Dictionary<string, PrisonerDecision>();
        /// <summary>Extension slot for other ICheckpointPersistent objects: key -&gt; bool.</summary>
        public Dictionary<string, bool> CustomFlags = new Dictionary<string, bool>();

        public CheckpointSnapshot Clone()
        {
            CheckpointSnapshot c = new CheckpointSnapshot();
            c.CheckpointId = CheckpointId;
            c.PlayerHealth = PlayerHealth;
            c.PlayerMaxHealth = PlayerMaxHealth;
            c.ClearedEncounters = new HashSet<string>(ClearedEncounters);
            c.DoorOpen = new Dictionary<string, bool>(DoorOpen);
            c.PrisonerDecisions = new Dictionary<string, PrisonerDecision>(PrisonerDecisions);
            c.CustomFlags = new Dictionary<string, bool>(CustomFlags);
            return c;
        }

        public bool IsEncounterCleared(string id) { return ClearedEncounters.Contains(id); }

        public bool GetDoorOpen(string id, bool fallback)
        {
            bool v;
            return DoorOpen.TryGetValue(id, out v) ? v : fallback;
        }

        public bool GetFlag(string key, bool fallback)
        {
            bool v;
            return CustomFlags.TryGetValue(key, out v) ? v : fallback;
        }
    }

    /// <summary>
    /// Persistent record of the player's choices for this run, meant for sequel flags.
    /// Unlike the checkpoint snapshot it is never rolled back by death or checkpoint reload.
    /// In-memory only for now; saving to disk is left for later (Export/Import give a simple text form).
    /// </summary>
    [Serializable]
    public class RunDecisions
    {
        readonly Dictionary<string, PrisonerDecision> prisoners = new Dictionary<string, PrisonerDecision>();

        /// <summary>Fired when a prisoner decision is first recorded: (prisonerId, decision).</summary>
        public event Action<string, PrisonerDecision> PrisonerDecisionRecorded;

        public IDictionary<string, PrisonerDecision> Prisoners { get { return prisoners; } }

        public PrisonerDecision GetPrisoner(string id)
        {
            PrisonerDecision d;
            return id != null && prisoners.TryGetValue(id, out d) ? d : PrisonerDecision.Undecided;
        }

        public bool IsPrisonerDecided(string id) { return GetPrisoner(id) != PrisonerDecision.Undecided; }

        /// <summary>
        /// Record a decision. Returns false (and changes nothing) if this prisoner was already
        /// decided or the decision is Undecided. First choice wins, forever.
        /// </summary>
        public bool RecordPrisoner(string id, PrisonerDecision decision)
        {
            if (string.IsNullOrEmpty(id) || decision == PrisonerDecision.Undecided) return false;
            if (IsPrisonerDecided(id)) return false;
            prisoners[id] = decision;
            Action<string, PrisonerDecision> e = PrisonerDecisionRecorded;
            if (e != null) e(id, decision);
            return true;
        }

        public int CountFreed() { return Count(PrisonerDecision.Freed); }
        public int CountLeft() { return Count(PrisonerDecision.Left); }

        int Count(PrisonerDecision d)
        {
            int n = 0;
            foreach (KeyValuePair<string, PrisonerDecision> kv in prisoners) if (kv.Value == d) n++;
            return n;
        }

        /// <summary>Only for starting a brand-new run.</summary>
        public void ClearForNewRun() { prisoners.Clear(); }

        public string Export()
        {
            List<string> parts = new List<string>();
            foreach (KeyValuePair<string, PrisonerDecision> kv in prisoners) parts.Add(kv.Key + "=" + kv.Value);
            parts.Sort(StringComparer.Ordinal);
            return string.Join(";", parts.ToArray());
        }

        public void Import(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            foreach (string part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                string id = part.Substring(0, eq);
                string val = part.Substring(eq + 1);
                if (val == "Freed") RecordPrisoner(id, PrisonerDecision.Freed);
                else if (val == "Left") RecordPrisoner(id, PrisonerDecision.Left);
            }
        }
    }
}
