using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using PlanetBee.ECS.Hive;
using PlanetBee.ECS.WorldMap;
using PlanetBee.Network;

namespace PlanetBee.ECS.Combat
{
    public partial class RaidSystem : SystemBase
    {
        private EndSimulationEntityCommandBufferSystem _commandBufferSystem;
        private ColonyState _colonyState;
        private bool _isProcessingRaid = false;

        protected override void OnCreate()
        {
            _commandBufferSystem = World.GetOrCreateSystem<EndSimulationEntityCommandBufferSystem>();
        }

        protected override void OnUpdate()
        {
            // Process completed raids from the backend
            var ecb = _commandBufferSystem.CreateCommandBuffer().AsParallelWriter();

            // Check for raid results that need to be applied
            Entities.ForEach((int entityInQueryIndex, in RaidResultComponent raidResult) =>
            {
                if (_isProcessingRaid) return;

                _isProcessingRaid = true;

                try
                {
                    // Get colony state to apply resource changes
                    var colonyQuery = SystemAPI.QueryRef<ColonyStateComponent>();
                    if (!colonyQuery.HasComponent(_colonyState.Entity))
                    {
                        // Initialize colony state if needed
                        _colonyState = new ColonyStateComponent();
                        EntityManager.AddComponentData(_colonyState.Entity, _colonyState);
                    }

                    // Apply raid result effects
                    ApplyRaidEffects(raidResult);

                    // Send colony state update to backend
                    UpdateColonyStateOnBackend();
                }
                finally
                {
                    _isProcessingRaid = false;
                }
            }).Schedule();

            // Clean up raid result component after processing
            Entities.WithNone<RaidResultComponent>().ForEach((Entity entity) =>
            {
                EntityManager.RemoveComponent<RaidResultComponent>(entity);
            }).Run();
        }

        private void ApplyRaidEffects(RaidResultComponent raidResult)
        {
            // Apply resource changes to defender
            if (raidResult.DefenderResourceChanges > 0)
            {
                // Resources lost by defender
                var defenderQuery = SystemAPI.QueryBuilder().WithAll<ResourceComponent>().Build();
                var defenderEntities = defenderQuery.ToEntityArray(Allocator.Temp);

                foreach (var defenderEntity in defenderEntities)
                {
                    ref var defenderResources = ref EntityManager.GetComponentData<ResourceComponent>(defenderEntity);
                    defenderResources.Honey = Math.Max(0, defenderResources.Honey - raidResult.DefenderResourceChanges);
                    EntityManager.SetComponentData(defenderEntity, defenderResources);
                }

                defenderEntities.Dispose();
            }

            // Apply resource changes to attacker
            if (raidResult.AttackerResourceChanges > 0)
            {
                var attackerQuery = SystemAPI.QueryBuilder().WithAll<ResourceComponent>().Build();
                var attackerEntities = attackerQuery.ToEntityArray(Allocator.Temp);

                foreach (var attackerEntity in attackerEntities)
                {
                    ref var attackerResources = ref EntityManager.GetComponentData<ResourceComponent>(attackerEntity);
                    attackerResources.Honey = Math.Max(0, attackerResources.Honey - raidResult.AttackerResourceChanges);
                    EntityManager.SetComponentData(attackerEntity, attackerResources);
                }

                attackerEntities.Dispose();
            }
        }

        private void UpdateColonyStateOnBackend()
        {
            // This would trigger a sync with the backend
            // In a full implementation, this would send the updated colony state
        }

        protected override void OnDestroy()
        {
            _isProcessingRaid = false;
        }
    }

    [Serializable]
    public struct RaidResultComponent : IComponentData
    {
        public string RaidId;
        public string Outcome;
        public int AttackerCasualties;
        public int DefenderCasualties;
        public int DefenderResourceChanges;
        public int AttackerResourceChanges;
        public bool ShieldGained;
    }
}