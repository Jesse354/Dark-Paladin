using System;

namespace ClankerStudios.DarkPaladin.Combat
{
    /// <summary>Melee arena layout and the remaining melee attacks from combat/docs/combat-design.md.</summary>
    public static class MeleeArenaValues
    {
        public const float FloorSize = 16f;
        public const float SpawnX = 0f;
        public const float SpawnZ = -5f;
        public const float DummyHealth = 1000f;
        public const int DummyCount = 4;
        public const int GuardIndex = 3;

        public static readonly string[] DummyNames =
        {
            "TrainingDummy_3m", "TrainingDummy_6m", "TrainingDummy_9m", "TrainingDummy_Guard"
        };

        static readonly float[] X = { 0f, -3f, 3.5f, -4f };
        static readonly float[] Distances = { 3f, 6f, 9f, 4.5f };

        /// <summary>Offset from the player spawn. Distances are measured on the floor plane.</summary>
        public static void DummyOffset(int index, out float x, out float z)
        {
            if (index < 0 || index >= DummyCount) throw new ArgumentOutOfRangeException("index");
            x = X[index];
            z = (float)Math.Sqrt(Distances[index] * Distances[index] - x * x);
        }

        public sealed class Attack
        {
            public readonly string Key, Name;
            public readonly WeaponKind Weapon;
            public readonly AttackStrength Strength;
            public readonly int Id, AnimationIndex, Startup, Active, Recovery;
            public readonly float Damage, Poise, Step, Reach;

            public Attack(string key, string name, WeaponKind weapon, AttackStrength strength, int id, int animationIndex,
                int startup, int active, int recovery, float damage, float poise, float step, float reach)
            {
                Key = key; Name = name; Weapon = weapon; Strength = strength; Id = id; AnimationIndex = animationIndex;
                Startup = startup; Active = active; Recovery = recovery; Damage = damage; Poise = poise;
                Step = step; Reach = reach;
            }

            public void Apply(AttackDefinition a)
            {
                a.displayName = Name;
                a.attackId = Id;
                a.weapon = Weapon;
                a.strength = Strength;
                a.animationIndex = AnimationIndex;
                a.animationClipName = ""; // Only sword light 1 and axe heavy have pipeline-test clips.
                a.startupFrames = Startup;
                a.activeFrames = Active;
                a.recoveryFrames = Recovery;
                a.damage = Damage;
                a.poiseDamage = Poise;
                a.breaksGuard = false;
                a.parryable = true;
                a.unblockable = false;
                a.hyperArmor = false;
                a.rootMotionDistance = Step;
                a.trackingDegrees = Strength == AttackStrength.Heavy ? 15f : 30f;
                a.reach = Reach;
                a.comboWindowStart = 0;
                a.dodgeCancelStart = Recovery / 2;
                a.switchCancelStart = Recovery / 2;
                a.hitboxShape = HitboxShape.Box;
                const float near = 0.3f;
                a.hitboxOffset = new UnityEngine.Vector3(0f, 1.1f, (near + Reach) * 0.5f);
                bool sweep = Key == "Axe_Light3";
                float width = sweep ? 4f : (Weapon == WeaponKind.Axe ? 2f : 1.6f);
                a.hitboxSize = new UnityEngine.Vector3(width, 1.6f, Reach - near);
                a.sweepArcDegrees = sweep ? 150f : 90f;
                a.startGuard = Weapon == WeaponKind.Axe ? GuardPose.AxeShoulder : GuardPose.VomTag;
                a.endGuard = Weapon == WeaponKind.Axe ? GuardPose.AxeShoulder : GuardPose.VomTag;
            }
        }

        // Sword light 1 (100) and axe heavy (200) reuse the pipeline-test assets.
        public static readonly Attack[] ExtraAttacks =
        {
            new Attack("Sword_Light2", "Sword Light 2 - Left Unterhau", WeaponKind.Sword, AttackStrength.Light, 101, 2, 8, 4, 16, 12, 10, 0.3f, 2.2f),
            new Attack("Sword_Light3", "Sword Light 3 - Mittelhau", WeaponKind.Sword, AttackStrength.Light, 102, 3, 9, 5, 18, 16, 14, 0.4f, 2.3f),
            new Attack("Sword_Thrust", "Sword - Thrust", WeaponKind.Sword, AttackStrength.Light, 103, 4, 9, 3, 15, 15, 8, 0.9f, 2.6f),
            new Attack("Sword_Heavy", "Sword Heavy - Zornhau", WeaponKind.Sword, AttackStrength.Heavy, 104, 5, 20, 5, 26, 26, 28, 0.8f, 2.4f),
            new Attack("Sword_HeavyLunge", "Sword Heavy - Lunge Thrust", WeaponKind.Sword, AttackStrength.Heavy, 105, 6, 18, 4, 28, 24, 20, 1.4f, 2.8f),
            new Attack("Sword_Riposte", "Sword - Riposte", WeaponKind.Sword, AttackStrength.Light, 106, 7, 6, 3, 14, 22, 20, 0.5f, 2.5f),
            new Attack("Axe_Light1", "Axe Light 1 - Diagonal Chop", WeaponKind.Axe, AttackStrength.Light, 201, 0, 16, 5, 24, 18, 22, 0.5f, 2.6f),
            new Attack("Axe_Light2", "Axe Light 2 - Rising Diagonal", WeaponKind.Axe, AttackStrength.Light, 202, 2, 14, 5, 24, 18, 22, 0.3f, 2.5f),
            new Attack("Axe_Light3", "Axe Light 3 - Horizontal Sweep", WeaponKind.Axe, AttackStrength.Light, 203, 3, 18, 7, 28, 22, 28, 0.4f, 2.6f)
        };

        public static Attack Find(string key)
        {
            for (int i = 0; i < ExtraAttacks.Length; i++)
                if (ExtraAttacks[i].Key == key) return ExtraAttacks[i];
            throw new ArgumentException("Unknown melee arena attack: " + key);
        }
    }
}
