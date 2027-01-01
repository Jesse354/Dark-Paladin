using NUnit.Framework;
using ClankerStudios.DarkPaladin.AI;

namespace ClankerStudios.DarkPaladin.AI.Tests
{
    [TestFixture]
    public class AttackTokenCoordinatorTests
    {
        AttackTokenCoordinator c;

        [SetUp]
        public void SetUp()
        {
            c = new AttackTokenCoordinator();
            c.MaxMeleeTokens = 1;
            c.MaxRangedTokens = 1;
            c.MinResolveSeparation = 0.35f;
            c.OffscreenDelay = 0.5f;
            c.MaxStartDelay = 2.5f;
        }

        [Test]
        public void MeleeLimit_SecondMeleeAttackerIsDenied()
        {
            Assert.IsTrue(c.Request(1, TokenPool.Melee, 0.6f, true, 0f).Granted);
            Assert.IsFalse(c.Request(2, TokenPool.Melee, 0.6f, true, 0f).Granted);
            Assert.AreEqual(1, c.CountInPool(TokenPool.Melee));
        }

        [Test]
        public void MeleeAndRangedLimitsAreSeparate()
        {
            Assert.IsTrue(c.Request(1, TokenPool.Melee, 0.6f, true, 0f).Granted);
            Assert.IsTrue(c.Request(2, TokenPool.Ranged, 1.0f, true, 0f).Granted);
            Assert.IsFalse(c.Request(3, TokenPool.Ranged, 1.0f, true, 0f).Granted);
        }

        [Test]
        public void Release_FreesSlotForNextAttacker()
        {
            c.Request(1, TokenPool.Melee, 0.6f, true, 0f);
            c.Release(1);
            Assert.IsFalse(c.HoldsToken(1));
            Assert.IsTrue(c.Request(2, TokenPool.Melee, 0.6f, true, 0.1f).Granted);
        }

        [Test]
        public void SameOwner_RequestAgainIsGrantedWithoutExtraSlot()
        {
            c.Request(1, TokenPool.Melee, 0.6f, true, 0f);
            Assert.IsTrue(c.Request(1, TokenPool.Melee, 0.6f, true, 0.1f).Granted);
            Assert.AreEqual(1, c.CountInPool(TokenPool.Melee));
        }

        [Test]
        public void ResolveSeparation_SecondTelegraphIsDelayedSoStrikesAre035Apart()
        {
            // Melee strike at 0.6. Ranged telegraph 0.4 would resolve at 0.4, only 0.2 away -> delayed.
            var a = c.Request(1, TokenPool.Melee, 0.6f, true, 0f);
            Assert.AreEqual(0f, a.StartDelay, 1e-4f);
            var b = c.Request(2, TokenPool.Ranged, 0.4f, true, 0f);
            Assert.IsTrue(b.Granted);
            Assert.AreEqual(TokenResult.GrantedDelayed, b.Result);
            float resolveB = b.StartDelay + 0.4f;
            Assert.GreaterOrEqual(resolveB - 0.6f, 0.35f - 1e-4f);
        }

        [Test]
        public void ResolveSeparation_NoDelayWhenAlreadyFarEnoughApart()
        {
            c.Request(1, TokenPool.Melee, 0.6f, true, 0f);
            var b = c.Request(2, TokenPool.Ranged, 1.0f, true, 0f); // resolves at 1.0, 0.4 after 0.6
            Assert.AreEqual(0f, b.StartDelay, 1e-4f);
        }

        [Test]
        public void OffscreenAttacker_IsDelayedAndTelegraphLengthened()
        {
            var d = c.Request(1, TokenPool.Melee, 0.6f, false, 0f);
            Assert.IsTrue(d.Granted);
            Assert.GreaterOrEqual(d.StartDelay, 0.5f - 1e-4f);
            Assert.Greater(d.TelegraphMultiplier, 1f);
        }

        [Test]
        public void OnscreenAttacker_NoSoftening()
        {
            var d = c.Request(1, TokenPool.Melee, 0.6f, true, 0f);
            Assert.AreEqual(1f, d.TelegraphMultiplier, 1e-4f);
        }

        [Test]
        public void ExcessiveDelay_IsDenied()
        {
            c.MaxStartDelay = 0.2f;
            var d = c.Request(1, TokenPool.Melee, 0.6f, false, 0f); // needs 0.5 s delay
            Assert.IsFalse(d.Granted);
            Assert.AreEqual(0, c.ActiveTokens);
        }

        [Test]
        public void StaleToken_Expires()
        {
            c.TokenTimeout = 2f;
            c.Request(1, TokenPool.Melee, 0.6f, true, 0f);
            Assert.IsFalse(c.Request(2, TokenPool.Melee, 0.6f, true, 1f).Granted);
            Assert.IsTrue(c.Request(2, TokenPool.Melee, 0.6f, true, 5f).Granted);
        }

        [Test]
        public void TokenPoolNone_AlwaysGrantedWithoutSlot()
        {
            var d = c.Request(9, TokenPool.None, 0.5f, true, 0f);
            Assert.IsTrue(d.Granted);
            Assert.AreEqual(0, c.ActiveTokens);
        }
    }
}
