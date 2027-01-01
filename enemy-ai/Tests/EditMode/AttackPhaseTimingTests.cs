using NUnit.Framework;
using ClankerStudios.DarkPaladin.AI;

namespace ClankerStudios.DarkPaladin.AI.Tests
{
    [TestFixture]
    public class AttackPhaseTimingTests
    {
        [Test]
        public void PhasesRunInOrder_TelegraphActiveRecoveryComplete()
        {
            var t = new AttackPhaseTimer();
            int activeCalls = 0;
            t.BecameActive += () => activeCalls++;
            t.Begin(0.6f, 0.2f, 0.8f);
            Assert.AreEqual(AttackPhase.Telegraph, t.Phase);
            t.Tick(0.59f);
            Assert.AreEqual(AttackPhase.Telegraph, t.Phase);
            t.Tick(0.02f);
            Assert.AreEqual(AttackPhase.Active, t.Phase);
            t.Tick(0.2f);
            Assert.AreEqual(AttackPhase.Recovery, t.Phase);
            t.Tick(0.8f);
            Assert.AreEqual(AttackPhase.Complete, t.Phase);
            Assert.AreEqual(1, activeCalls);
            Assert.IsFalse(t.IsRunning);
        }

        [Test]
        public void LargeDelta_CrossesMultiplePhases()
        {
            var t = new AttackPhaseTimer();
            t.Begin(0.1f, 0.1f, 0.1f);
            t.Tick(0.25f);
            Assert.AreEqual(AttackPhase.Recovery, t.Phase);
            t.Tick(1f);
            Assert.AreEqual(AttackPhase.Complete, t.Phase);
        }

        [Test]
        public void ZeroLengthTelegraph_StartsActive()
        {
            var t = new AttackPhaseTimer();
            int activeCalls = 0;
            t.BecameActive += () => activeCalls++;
            t.Begin(0f, 0.2f, 0.3f);
            Assert.AreEqual(AttackPhase.Active, t.Phase);
            Assert.AreEqual(1, activeCalls);
        }

        [Test]
        public void TelegraphMultiplier_LengthensOnlyTelegraph()
        {
            var t = new AttackPhaseTimer();
            t.Begin(0.5f * 1.35f, 0.1f, 0.1f);
            Assert.AreEqual(0.675f, t.TimeUntilActive, 1e-4f);
            t.Tick(0.67f);
            Assert.AreEqual(AttackPhase.Telegraph, t.Phase);
            t.Tick(0.01f);
            Assert.AreEqual(AttackPhase.Active, t.Phase);
        }

        [Test]
        public void Cancel_ReturnsToIdle()
        {
            var t = new AttackPhaseTimer();
            t.Begin(0.5f, 0.1f, 0.1f);
            t.Cancel();
            Assert.AreEqual(AttackPhase.Idle, t.Phase);
            t.Tick(10f);
            Assert.AreEqual(AttackPhase.Idle, t.Phase);
        }

        [Test]
        public void TimeUntilActive_CountsDown()
        {
            var t = new AttackPhaseTimer();
            t.Begin(1f, 0.1f, 0.1f);
            t.Tick(0.25f);
            Assert.AreEqual(0.75f, t.TimeUntilActive, 1e-4f);
            Assert.AreEqual(0.25f, t.PhaseProgress, 1e-4f);
        }
    }
}
