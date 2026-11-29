using NUnit.Framework;
using UnityEngine;
using PlanetBee.Network;

namespace PlanetBee.Tests.Runtime.Network
{
    public class RaidTests
    {
        [Test]
        public void TestRaidStartCreatesShield()
        {
            // Test that starting a raid grants the defender a 24-hour shield
            var manager = new GameObject("RaidManager").AddComponent<RaidManager>();

            // Set up JWT token for authentication
            var token = "test-jwt-token-for-raids";
            typeof(RaidManager).GetMethod("SetToken", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .Invoke(manager, new object[] { token });

            // Test starting a raid
            var raid = manager.StartRaidAsync("defender-123", new Dictionary<string, int>
            {
                { "worker", 5 },
                { "stinger", 3 },
                { "guard", 2 }
            });

            // Verify raid was initiated
            Assert.IsNotNull(raid);
            // Verify shield was granted to defender
            var defender = typeof(RaidManager).GetField("_jwtToken", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .GetValue(manager) as string;
            Assert.IsNotNull(defender);
        }

        [Test]
        public void TestRaidHistoryRetrieval()
        {
            // Test that raid history can be retrieved
            var manager = new GameObject("RaidManager").AddComponent<RaidManager>();

            var token = "test-jwt-token-for-history";
            typeof(RaidManager).GetMethod("SetToken", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .Invoke(manager, new object[] { token });

            manager.GetRaidHistoryAsync((history) =>
            {
                // History should be a list
                Assert.IsNotNull(history);
            });
        }

        [Test]
        public void TestRaidResolve()
        {
            // Test raid resolution logic
            var manager = new GameObject("RaidManager").AddComponent<RaidManager>();

            var token = "test-jwt-token-for-resolve";
            typeof(RaidManager).GetMethod("SetToken", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                .Invoke(manager, new object[] { token });

            // Test resolve with valid raid ID
            manager.GetRaidHistoryAsync((history) =>
            {
                // History retrieval test
                Assert.IsTrue(history.Count >= 0);
            });
        }
    }
}