using NUnit.Framework;
using UnityEngine;
using ClankerStudios.DarkPaladin.AI;
using ClankerStudios.DarkPaladin.Combat;

namespace ClankerStudios.DarkPaladin.AI.Tests
{
    [TestFixture]
    public class EnemyAttackIntegrationTests
    {
        [Test]
        public void ExampleMeleeAttacks_HaveAtLeastPointFourSecondWindup()
        {
            var all = ExampleEnemyLibrary.AllProposals();
            for (int i = 0; i < all.Length; i++)
                for (int j = 0; j < all[i].attacks.Length; j++)
                {
                    var a = all[i].attacks[j];
                    if (a.kind == EnemyAttackKind.Melee)
                        Assert.GreaterOrEqual(a.telegraphDuration, EnemyAttackDefinition.MinMeleeTelegraph, a.attackId);
                }
            Assert.GreaterOrEqual(new EnemyAttackDefinition().telegraphDuration, 0.4f);
        }

        [Test]
        public void LateTracking_DefaultsOff()
        {
            var a = ScriptableObject.CreateInstance<EnemyAttackDefinition>();
            Assert.IsFalse(a.lateTracking);
            var s = ExampleEnemyLibrary.Swordsman();
            for (int i = 0; i < s.attacks.Length; i++) Assert.IsFalse(s.attacks[i].lateTracking);
        }

        [Test]
        public void ArrowHit_IsNeverParryable()
        {
            var a = ExampleEnemyLibrary.Archer().attacks[0];
            a.parryable = true; // even if authored incorrectly
            HitInfo h = EnemyStrikeDelivery.BuildHit(a, null, Vector3.zero, Vector3.forward);
            Assert.IsFalse(h.Parryable);
            Assert.AreEqual(WeaponKind.EnemyRanged, h.Weapon);
            Assert.AreEqual(a.damage, h.Amount, 1e-5f);
        }

        [Test]
        public void MeleeHit_PreservesDamageAndFlags()
        {
            var a = ScriptableObject.CreateInstance<EnemyAttackDefinition>();
            a.kind = EnemyAttackKind.Melee;
            a.damage = 17f;
            a.poiseDamage = 9f;
            a.breaksGuard = true;
            a.unblockable = true;
            HitInfo h = EnemyStrikeDelivery.BuildHit(a, null, Vector3.zero, Vector3.forward);
            Assert.AreEqual(17f, h.Amount, 1e-5f);
            Assert.AreEqual(9f, h.PoiseDamage, 1e-5f);
            Assert.IsTrue(h.BreaksGuard);
            Assert.IsTrue(h.Unblockable);
            Assert.AreEqual(WeaponKind.EnemyMelee, h.Weapon);
        }
    }
}
