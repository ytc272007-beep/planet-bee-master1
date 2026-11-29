using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using PlanetBee.ECS.Hive;

// NOTE: This file lives in Assets/Scripts/ECS/Raid (no .asmdef => Assembly-CSharp)
// on purpose. Hive, WorldMap and Network are also in Assembly-CSharp, so they are
// not visible from the PlanetBee.ECS.Combat assembly where this file used to live.
// Assembly-CSharp automatically references the Combat asmdef, so the namespace
// below is kept as PlanetBee.ECS.Combat for compatibility.
namespace PlanetBee.ECS.Combat
{
    [UpdateInGroup(typeof(SimulationSystemGroup))]
    public partial class RaidSystem : SystemBase
    {
        private EndSimulationEntityCommandBufferSystem _commandBufferSystem;

        protected override void OnCreate()
        {
            _commandBufferSystem = World.GetOrCreateSystemManaged<EndSimulationEntityCommandBufferSystem>();
            RequireForUpdate<RaidResultComponent>();
        }

        protected override void OnUpdate()
        {
            var ecb = _commandBufferSystem.CreateCommandBuffer();

            // Main-thread iteration: no lambda capture of 'this', structural changes go through the ECB.
            foreach (var (raidResult, entity) in
                     SystemAPI.Query<RefRO<RaidResultComponent>>().WithEntityAccess())
            {
                ApplyRaidEffects(raidResult.ValueRO);

                // Consume the result so it is applied only once.
                ecb.RemoveComponent<RaidResultComponent>(entity);
            }
        }

        private void ApplyRaidEffects(in RaidResultComponent raidResult)
        {
            // Resources lost by defender
            if (raidResult.DefenderResourceChanges > 0)
            {
                foreach (var resources in SystemAPI.Query<RefRW<ResourceComponent>>())
                {
                    resources.ValueRW.Honey = math.max(0, resources.ValueRO.Honey - raidResult.DefenderResourceChanges);
                }
            }

            // Resources lost by attacker
            if (raidResult.AttackerResourceChanges > 0)
            {
                foreach (var resources in SystemAPI.Query<RefRW<ResourceComponent>>())
                {
                    resources.ValueRW.Honey = math.max(0, resources.ValueRO.Honey - raidResult.AttackerResourceChanges);
                }
            }

            // TODO: sync updated colony state with the backend (PlanetBee.Network) from a
            // managed system/MonoBehaviour, not from inside this ECS update.
        }
    }

    [Serializable]
    public struct RaidResultComponent : IComponentData
    {
        // FixedString instead of string: IComponentData must be unmanaged.
        public FixedString64Bytes RaidId;
        public FixedString64Bytes Outcome;
        public int AttackerCasualties;
        public int DefenderCasualties;
        public int DefenderResourceChanges;
        public int AttackerResourceChanges;
        public bool ShieldGained;
    }
}
