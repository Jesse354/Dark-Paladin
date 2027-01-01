using UnityEngine;

namespace ClankerStudios.DarkPaladin.AI
{
    /// <summary>
    /// PROPOSAL ONLY. Example configs built from the breakdown's proposed archetypes
    /// (cultist swordsman, archer, shield cultist, temple warden, ritual caller, dark priest).
    /// Jesse's own enemy types and weaknesses replace these. All numbers are placeholder tuning values.
    /// Weaknesses are NOT set here: assign Gamma's WeaknessProfile assets to EnemyDefinition.weaknessProfile.
    /// Ranges follow Gamma's reach numbers: sword ~2.2 m (2.8 m lunge), axe 2.6 m / 150 degree sweep,
    /// bow effective 35 m, dodge ~3 m, melee arenas >= 12 x 12 m for 3-4 enemies.
    /// Creates runtime ScriptableObject instances; for shipping, author .asset files instead.
    /// </summary>
    public static class ExampleEnemyLibrary
    {
        public const string Label = "PROPOSAL";

        static EnemyAttackDefinition Attack(string id, EnemyAttackKind kind, float tele, float active, float rec, float range,
            float arc, float dmg, float cooldown, float weight)
        {
            var a = ScriptableObject.CreateInstance<EnemyAttackDefinition>();
            a.name = "PROPOSAL_" + id;
            a.attackId = id;
            a.displayName = "PROPOSAL " + id;
            a.kind = kind;
            a.telegraphDuration = tele;
            a.activeDuration = active;
            a.recoveryDuration = rec;
            a.range = range;
            a.arcDegrees = arc;
            a.damage = dmg;
            a.cooldown = cooldown;
            a.weight = weight;
            if (kind == EnemyAttackKind.Area) a.telegraphStyle |= TelegraphStyle.GroundDecal;
            return a;
        }

        static EnemyDefinition Enemy(string id, string name)
        {
            var e = ScriptableObject.CreateInstance<EnemyDefinition>();
            e.name = "PROPOSAL_" + id;
            e.enemyId = id;
            e.displayName = "PROPOSAL " + name;
            e.isProposal = true;
            return e;
        }

        /// <summary>PROPOSAL: closes in with cuts and thrusts, sometimes flanks.</summary>
        public static EnemyDefinition Swordsman()
        {
            var e = Enemy("cultist_swordsman", "Cultist Swordsman");
            e.maxHealth = 60f;
            e.preferredRangeMin = 2.0f; e.preferredRangeMax = 3.2f; // just outside sword reach, inside lunge + step
            e.attacks = new[]
            {
                Attack("swordsman_cut", EnemyAttackKind.Melee, 0.55f, 0.12f, 0.7f, 2.4f, 110f, 10f, 1.2f, 3f),
                Attack("swordsman_thrust", EnemyAttackKind.Melee, 0.7f, 0.1f, 0.8f, 3.0f, 40f, 12f, 2.0f, 1.5f),
            };
            return e;
        }

        /// <summary>PROPOSAL: holds back on ledges with 15-30 m sightlines; interrupted by any hit while drawing.</summary>
        public static EnemyDefinition Archer()
        {
            var e = Enemy("cultist_archer", "Cultist Archer");
            e.maxHealth = 40f;
            e.preferredRangeMin = 15f; e.preferredRangeMax = 30f; // ledge sightlines 15-30 m; bow effective 35 m
            e.sightRange = 35f;
            e.strafeWhileWaiting = false;
            var shot = Attack("archer_shot", EnemyAttackKind.Ranged, 1.1f, 0.05f, 0.9f, 35f, 20f, 9f, 2.2f, 1f);
            shot.interruptibleDuringTelegraph = true;
            shot.minRange = 4f;
            shot.parryable = false;
            shot.dodgeable = true;
            e.attacks = new[] { shot };
            return e;
        }

        /// <summary>PROPOSAL: blocks frontal attacks; axe breaks guard; side/back attacks bypass (rules in WeaknessProfile).</summary>
        public static EnemyDefinition ShieldCultist()
        {
            var e = Enemy("shield_cultist", "Shield Cultist");
            e.maxHealth = 90f;
            e.canGuard = true;
            e.chaseSpeed = 2.4f;
            e.preferredRangeMin = 2.2f; e.preferredRangeMax = 3.2f;
            e.attacks = new[] { Attack("shield_swing", EnemyAttackKind.Melee, 0.8f, 0.15f, 1.0f, 2.6f, 100f, 12f, 1.8f, 1f) };
            return e;
        }

        /// <summary>PROPOSAL mid-boss: slow overhead and sweeping strikes; punish recovery.</summary>
        public static EnemyDefinition TempleWarden()
        {
            var e = Enemy("temple_warden", "Temple Warden");
            e.maxHealth = 400f;
            e.threatValue = 5;
            e.preferredRangeMin = 2.4f; e.preferredRangeMax = 4.2f;
            var overhead = Attack("warden_overhead", EnemyAttackKind.Melee, 1.2f, 0.2f, 1.6f, 3.6f, 60f, 30f, 2.5f, 2f);
            overhead.unblockable = true; overhead.parryable = false;
            var sweep = Attack("warden_sweep", EnemyAttackKind.Melee, 1.0f, 0.25f, 1.4f, 4.0f, 150f, 24f, 3f, 1.5f);
            e.attacks = new[] { overhead, sweep };
            return e;
        }

        /// <summary>PROPOSAL extension mini-boss: summons cultists and casts telegraphed area attacks.</summary>
        public static EnemyDefinition RitualCaller()
        {
            var e = Enemy("ritual_caller", "Ritual Caller");
            e.maxHealth = 300f;
            e.preferredRangeMin = 8f; e.preferredRangeMax = 14f;
            var curse = Attack("caller_area_curse", EnemyAttackKind.Area, 1.4f, 0.3f, 1.5f, 20f, 360f, 22f, 5f, 2f);
            curse.areaRadius = 3.0f; curse.interruptibleDuringTelegraph = true; curse.unblockable = true; // ~3 m dodge escapes
            var summon = Attack("caller_summon", EnemyAttackKind.Summon, 2.0f, 0.2f, 1.2f, 25f, 360f, 0f, 14f, 1f);
            summon.summonCount = 2; summon.interruptibleDuringTelegraph = true;
            e.attacks = new[] { curse, summon };
            return e;
        }

        /// <summary>PROPOSAL final boss: two phases mixing staff strikes, ranged curses and summons. Scripted defeat is external.</summary>
        public static EnemyDefinition DarkPriest()
        {
            var e = Enemy("dark_priest", "Dark Priest");
            e.maxHealth = 600f;
            e.preferredRangeMin = 2.6f; e.preferredRangeMax = 6f;
            var staff = Attack("priest_staff", EnemyAttackKind.Melee, 0.7f, 0.15f, 0.9f, 3.2f, 120f, 18f, 1.5f, 3f);
            var curse = Attack("priest_curse", EnemyAttackKind.Ranged, 1.3f, 0.1f, 1.6f, 25f, 25f, 16f, 4f, 1.5f);
            var zone = Attack("priest_area", EnemyAttackKind.Area, 1.5f, 0.3f, 1.4f, 20f, 360f, 20f, 7f, 1f);
            zone.areaRadius = 3.5f; zone.unblockable = true;
            var summon = Attack("priest_summon", EnemyAttackKind.Summon, 2.2f, 0.2f, 1.0f, 30f, 360f, 0f, 20f, 0.6f);
            summon.summonCount = 3;
            e.attacks = new[] { staff, curse, zone, summon };
            return e;
        }

        public static EnemyDefinition[] AllProposals()
        {
            return new[] { Swordsman(), Archer(), ShieldCultist(), TempleWarden(), RitualCaller(), DarkPriest() };
        }
    }
}
