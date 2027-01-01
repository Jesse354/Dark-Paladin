using NUnit.Framework;
using UnityEngine;
using ClankerStudios.DarkPaladin.AI;
using ClankerStudios.DarkPaladin.Combat;

namespace ClankerStudios.DarkPaladin.AI.Tests
{
    /// <summary>
    /// Replaces the original "damage/weakness math" tests: by team decision the AI does no weakness or
    /// damage math (Gamma's Hurtbox applies WeaknessProfile). These check the data wiring instead.
    /// </summary>
    [TestFixture]
    public class EnemyDataAndReactionTests
    {
        [Test]
        public void ExampleLibrary_AllSixProposalsAreLabelledAndHaveAttacks()
        {
            var all = ExampleEnemyLibrary.AllProposals();
            Assert.AreEqual(6, all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                Assert.IsTrue(all[i].isProposal, all[i].enemyId);
                Assert.IsTrue(all[i].displayName.StartsWith("PROPOSAL"), all[i].displayName);
                Assert.Greater(all[i].attacks.Length, 0, all[i].enemyId);
                Assert.IsNull(all[i].weaknessProfile, "weakness data belongs to Gamma's WeaknessProfile");
            }
        }

        [Test]
        public void ExampleArcher_PreferredBandFitsLedgeSightlines()
        {
            var a = ExampleEnemyLibrary.Archer();
            Assert.GreaterOrEqual(a.preferredRangeMin, 15f);
            Assert.LessOrEqual(a.preferredRangeMax, 30f);
            Assert.GreaterOrEqual(a.sightRange, 30f);
        }

        [Test]
        public void ExampleSwordsman_EngageBandAroundSwordReach()
        {
            var s = ExampleEnemyLibrary.Swordsman();
            Assert.GreaterOrEqual(s.preferredRangeMin, 2.0f);
            Assert.LessOrEqual(s.preferredRangeMax, 3.4f);
            Assert.Less(s.preferredRangeMin, s.preferredRangeMax);
        }

        [Test]
        public void WeaknessProfile_IsGammasAsset_ReadOnlyInterruptFlag()
        {
            var e = ExampleEnemyLibrary.Archer();
            Assert.IsTrue(e.InterruptDrawOnHit, "no profile defaults to interruptible");
            var wp = ScriptableObject.CreateInstance<WeaknessProfile>();
            wp.interruptDrawOnHit = false;
            e.weaknessProfile = wp;
            Assert.IsFalse(e.InterruptDrawOnHit);
        }

        [Test]
        public void TokenPool_AutoResolvesByKind()
        {
            var m = ScriptableObject.CreateInstance<EnemyAttackDefinition>();
            m.kind = EnemyAttackKind.Melee;
            Assert.AreEqual(TokenPool.Melee, m.ResolvedTokenPool);
            var r = ScriptableObject.CreateInstance<EnemyAttackDefinition>();
            r.kind = EnemyAttackKind.Ranged;
            Assert.AreEqual(TokenPool.Ranged, r.ResolvedTokenPool);
            var a = ScriptableObject.CreateInstance<EnemyAttackDefinition>();
            a.kind = EnemyAttackKind.Area;
            Assert.AreEqual(TokenPool.Ranged, a.ResolvedTokenPool);
        }

        [Test]
        public void AttackTotalDuration_SumsPhases()
        {
            var a = ScriptableObject.CreateInstance<EnemyAttackDefinition>();
            a.telegraphDuration = 0.5f; a.activeDuration = 0.2f; a.recoveryDuration = 0.7f;
            Assert.AreEqual(1.4f, a.TotalDuration, 1e-4f);
        }

        [Test]
        public void DefaultTokenLimits_AreOneMeleeOneRanged()
        {
            var c = new AttackTokenCoordinator();
            Assert.AreEqual(1, c.MaxMeleeTokens);
            Assert.AreEqual(1, c.MaxRangedTokens);
            Assert.AreEqual(0.35f, c.MinResolveSeparation, 1e-4f);
        }
    }
}
