using System;
using NUnit.Framework;
using ClankerStudios.DarkPaladin.Level;

namespace ClankerStudios.DarkPaladin.AI.Tests
{
    [TestFixture]
    public class EnemyTestArenaTests
    {
        [Test]
        public void Layout_HasFourWaypointsInsideArena_AndArcherTwentyMetresAway()
        {
            Assert.AreEqual(4, EnemyArenaMath.WaypointCount);
            for (int i = 0; i < EnemyArenaMath.WaypointCount; i++)
            {
                Assert.AreEqual("WP_0" + (i + 1), EnemyArenaMath.WaypointName(i));
                float x = EnemyArenaMath.WaypointX(i), z = EnemyArenaMath.WaypointZ(i);
                float cx = x, cz = z;
                EnemyArenaMath.ClampGround(ref cx, ref cz);
                Assert.AreEqual((double)x, (double)cx, 0.0001);
                Assert.AreEqual((double)z, (double)cz, 0.0001);
            }
            double dx = EnemyArenaMath.ArcherX - EnemyArenaMath.PlayerX;
            double dz = EnemyArenaMath.ArcherZ - EnemyArenaMath.PlayerZ;
            Assert.AreEqual(20.0, Math.Sqrt(dx * dx + dz * dz), 0.0001);
            Assert.AreEqual(3.0, (double)EnemyArenaMath.LedgeHeight, 0.0001);
        }

        [Test]
        public void ClampGround_KeepsEnemiesInsideWallsAndOutsideLedge()
        {
            float x = -20f, z = -20f;
            EnemyArenaMath.ClampGround(ref x, ref z);
            Assert.AreEqual(-9.6, (double)x, 0.0001);
            Assert.AreEqual(-9.6, (double)z, 0.0001);

            x = 0f; z = 9.5f;
            EnemyArenaMath.ClampGround(ref x, ref z);
            Assert.AreEqual(8.6, (double)z, 0.0001);

            x = 2.8f; z = 9.5f;
            EnemyArenaMath.ClampGround(ref x, ref z);
            Assert.AreEqual(2.9, (double)x, 0.0001);

            x = 20f; z = 20f;
            EnemyArenaMath.ClampGround(ref x, ref z);
            Assert.AreEqual(9.6, (double)x, 0.0001);
            Assert.AreEqual(9.6, (double)z, 0.0001);
        }

        [Test]
        public void Remaining_ReportsEachPhaseAndNeverGoesNegative()
        {
            Assert.AreEqual(0.4, (double)EnemyArenaMath.Remaining(AttackPhase.Telegraph, 0.2f, 0.6f, 0.15f, 0.8f), 0.0001);
            Assert.AreEqual(0.1, (double)EnemyArenaMath.Remaining(AttackPhase.Active, 0.05f, 0.6f, 0.15f, 0.8f), 0.0001);
            Assert.AreEqual(0.5, (double)EnemyArenaMath.Remaining(AttackPhase.Recovery, 0.3f, 0.6f, 0.15f, 0.8f), 0.0001);
            Assert.AreEqual(0.0, (double)EnemyArenaMath.Remaining(AttackPhase.Idle, 0f, 0.6f, 0.15f, 0.8f), 0.0001);
            Assert.AreEqual(0.0, (double)EnemyArenaMath.Remaining(AttackPhase.Telegraph, 1f, 0.6f, 0.15f, 0.8f), 0.0001);
            Assert.AreEqual("0.55 s", EnemyArenaMath.Seconds(0.55f));
        }

        [Test]
        public void TelegraphGap_ContactReplacesReleaseTime()
        {
            var g = new TelegraphGapTracker();
            Assert.IsFalse(g.HasLast);
            Assert.AreEqual("--", g.Describe());
            g.Begin(10f);
            g.Strike(11.1f);
            Assert.IsTrue(g.HasLast);
            Assert.IsFalse(g.LastWasContact);
            Assert.AreEqual(1.1, (double)g.LastGap, 0.0001);
            g.Contact(11.6f);
            Assert.IsTrue(g.LastWasContact);
            Assert.AreEqual(1.6, (double)g.LastGap, 0.0001);
            g.Contact(12f);
            Assert.AreEqual(1.6, (double)g.LastGap, 0.0001);
            Assert.AreEqual("1.60 s (contact)", g.Describe());
        }

        [Test]
        public void TelegraphGap_CancelKeepsPreviousValue_ResetClearsIt()
        {
            var g = new TelegraphGapTracker();
            g.Begin(0f);
            g.Strike(0.55f);
            g.Begin(2f);
            g.Cancel();
            g.Contact(2.2f);
            Assert.AreEqual(0.55, (double)g.LastGap, 0.0001);
            Assert.IsFalse(g.LastWasContact);
            g.Reset();
            Assert.IsFalse(g.HasLast);
        }

        [Test]
        public void TokenCoordinator_ReportsPoolOfEachHolder()
        {
            var c = new AttackTokenCoordinator();
            c.Request(11, TokenPool.Melee, 0.6f, true, 0f);
            c.Request(22, TokenPool.Ranged, 1.1f, true, 0f);
            TokenPool pool;
            Assert.IsTrue(c.TryGetPool(11, out pool));
            Assert.AreEqual(TokenPool.Melee, pool);
            Assert.IsTrue(c.TryGetPool(22, out pool));
            Assert.AreEqual(TokenPool.Ranged, pool);
            c.Release(11);
            Assert.IsFalse(c.TryGetPool(11, out pool));
            Assert.AreEqual(TokenPool.None, pool);
        }

        [Test]
        public void InitialSnapshot_RespawnsTestEncounter()
        {
            CheckpointSnapshot s = EnemyArenaMath.InitialSnapshot("test.enc01");
            Assert.IsTrue(EncounterCheckpointId.IsValid(s.CheckpointId));
            Assert.IsFalse(s.GetFlag("test.enc01.cleared", true));
            Assert.AreEqual(0, s.ClearedEncounters.Count);
        }
    }
}
