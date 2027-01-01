#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

namespace ClankerStudios.DarkPaladin.Combat.Editor
{
    /// <summary>Creates or updates the pipeline-test combat data assets in place, preserving asset GUIDs.</summary>
    public static class CombatAssetPresets
    {
        public const string Folder = "Assets/_Project/Combat/Data";
        public const string SwordLight1Path = Folder + "/Attack_Sword_Light1.asset";
        public const string AxeHeavyPath = Folder + "/Attack_Axe_HeavyOverhead.asset";
        public const string BowPath = Folder + "/Bow_Bound.asset";
        public const string SwordWeaponPath = Folder + "/Weapon_Sword.asset";
        public const string AxeWeaponPath = Folder + "/Weapon_Axe.asset";
        public const string BowWeaponPath = Folder + "/Weapon_Bow.asset";

        [MenuItem("Clanker Studios/Combat/Create Pipeline-Test Assets")]
        public static void CreatePipelineTestAssets()
        {
            // Check every destination first so a conflicting asset doesn't leave a partial update.
            try
            {
                Check<AttackDefinition>(SwordLight1Path);
                Check<AttackDefinition>(AxeHeavyPath);
                Check<BowDefinition>(BowPath);
                Check<WeaponDefinition>(SwordWeaponPath);
                Check<WeaponDefinition>(AxeWeaponPath);
                Check<WeaponDefinition>(BowWeaponPath);
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError(e.Message);
                return;
            }

            EnsureFolder(Folder);

            AttackDefinition sword = GetOrCreate<AttackDefinition>(SwordLight1Path);
            CombatPresetValues.ApplySwordLight1(sword);
            EditorUtility.SetDirty(sword);

            AttackDefinition axe = GetOrCreate<AttackDefinition>(AxeHeavyPath);
            CombatPresetValues.ApplyAxeHeavyOverhead(axe);
            EditorUtility.SetDirty(axe);

            BowDefinition bow = GetOrCreate<BowDefinition>(BowPath);
            CombatPresetValues.ApplyBow(bow);
            EditorUtility.SetDirty(bow);

            WeaponDefinition swordWeapon = GetOrCreate<WeaponDefinition>(SwordWeaponPath);
            CombatPresetValues.ApplySwordWeapon(swordWeapon, sword);
            EditorUtility.SetDirty(swordWeapon);

            WeaponDefinition axeWeapon = GetOrCreate<WeaponDefinition>(AxeWeaponPath);
            CombatPresetValues.ApplyAxeWeapon(axeWeapon, axe);
            EditorUtility.SetDirty(axeWeapon);

            WeaponDefinition bowWeapon = GetOrCreate<WeaponDefinition>(BowWeaponPath);
            CombatPresetValues.ApplyBowWeapon(bowWeapon, bow);
            EditorUtility.SetDirty(bowWeapon);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Dark Paladin: created/updated 6 pipeline-test combat assets in " + Folder + ".");
        }

        static void Check<T>(string path) where T : ScriptableObject
        {
            UnityEngine.Object existing = AssetDatabase.LoadMainAssetAtPath(path);
            if (existing != null && !(existing is T))
                throw new InvalidOperationException("Cannot create combat preset: " + path + " already contains a different asset type.");
        }

        static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
