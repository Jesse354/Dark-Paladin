using System;
using NUnit.Framework;
using ClankerStudios.DarkPaladin.AI;

namespace ClankerStudios.DarkPaladin.AI.Tests
{
    [TestFixture]
    public class EncounterCheckpointIdTests
    {
        [Test]
        public void AcceptsSectionDotEncounter()
        {
            string[] valid = { "courtyard.enc01", "hall.enc02", "crypts.mid_boss", "inner-sanctum.priest", "a.1" };
            for (int i = 0; i < valid.Length; i++)
            {
                Assert.IsTrue(EncounterCheckpointId.IsValid(valid[i]), valid[i]);
                Assert.IsNull(EncounterCheckpointId.GetError(valid[i]), valid[i]);
            }
        }

        [Test]
        public void RejectsEmptyOrMalformed()
        {
            string[] invalid = { null, "", " ", "spawner", "courtyard.", ".enc01", ".", "courtyard.enc.01",
                "Courtyard.enc01", "courtyard enc01", "courtyard.enc 01", " courtyard.enc01", "courtyard.enc01 ",
                "courtyard._enc01", "_courtyard.enc01", "courtyard/enc01", "courtyard.enc01\n" };
            for (int i = 0; i < invalid.Length; i++)
            {
                Assert.IsFalse(EncounterCheckpointId.IsValid(invalid[i]), invalid[i] ?? "null");
                Assert.IsNotNull(EncounterCheckpointId.GetError(invalid[i]), invalid[i] ?? "null");
            }
        }

        [Test]
        public void SpawnerIdIsPlainSerializedFieldWithoutRuntimeGeneration()
        {
            var f = typeof(EnemyEncounterSpawner).GetField("checkpointId",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(f);
            Assert.AreEqual(typeof(string), f.FieldType);
            Assert.IsTrue(f.IsDefined(typeof(UnityEngine.SerializeField), false));
        }
    }
}
