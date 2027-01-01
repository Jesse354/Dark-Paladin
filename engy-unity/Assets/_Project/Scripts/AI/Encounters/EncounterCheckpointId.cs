namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// Validates hand-authored checkpoint ids of the form {section}.{encounter}, e.g. courtyard.enc01.
    /// Exactly one dot; each part is non-empty and contains only lowercase ASCII letters, digits,
    /// '_' or '-', and starts with a letter or digit. Ids are serialized and never generated at runtime.
    /// </summary>
    public static class EncounterCheckpointId
    {
        public static bool IsValid(string id)
        {
            return GetError(id) == null;
        }

        /// <summary>Returns null if valid, otherwise a description of the problem.</summary>
        public static string GetError(string id)
        {
            if (string.IsNullOrEmpty(id)) return "checkpoint id is empty";
            int dot = -1;
            for (int i = 0; i < id.Length; i++)
            {
                char c = id[i];
                if (c == '.')
                {
                    if (dot >= 0) return "checkpoint id must contain exactly one dot: {section}.{encounter}";
                    dot = i;
                    continue;
                }
                bool alnum = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
                if (!alnum && c != '_' && c != '-')
                    return "checkpoint id may only contain lowercase letters, digits, '_' and '-', separated by one dot";
                if (!alnum && (i == 0 || id[i - 1] == '.'))
                    return "each part of the checkpoint id must start with a lowercase letter or digit";
            }
            if (dot < 0) return "checkpoint id must be {section}.{encounter}, e.g. courtyard.enc01";
            if (dot == 0 || dot == id.Length - 1) return "checkpoint id needs both a section and an encounter, e.g. courtyard.enc01";
            return null;
        }
    }
}
