namespace ClankerStudios.DarkPaladin.Level
{
    /// <summary>
    /// Implemented by anything whose state is part of a checkpoint snapshot.
    /// Restore strategy (see README): IN-PLACE RESET. On player death the scene is not
    /// reloaded; CheckpointManager teleports the player to the checkpoint spawn and calls
    /// RestoreCheckpointState on every registered object with the saved snapshot.
    /// Objects that spawn or destroy things at runtime (enemy spawners, traps) should
    /// implement this to put themselves back the way they were when the checkpoint was saved.
    /// </summary>
    public interface ICheckpointPersistent
    {
        /// <summary>Stable, unique id used as the key in the snapshot. Must not change between sessions.</summary>
        string CheckpointId { get; }

        /// <summary>Write current state into the snapshot being recorded.</summary>
        void CaptureCheckpointState(CheckpointSnapshot snapshot);

        /// <summary>Put this object back into the state stored in the snapshot.</summary>
        void RestoreCheckpointState(CheckpointSnapshot snapshot);
    }
}
