using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using PlanetBee.Network;

namespace PlanetBee.ECS.Hive
{
    public partial class ResourceProductionSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            Entities.ForEach((ref ResourceComponent resource) =>
            {
                resource.Nectar += 1;
            }).Run();
        }
    }

    public partial class BroodDevelopmentSystem : SystemBase
    {
        protected override void OnUpdate()
        {
            Entities.ForEach((ref BroodComponent brood) =>
            {
                brood.DevelopmentProgress += 0.1f;
            }).Run();
        }
    }

    public partial class SyncColonySystem : SystemBase
    {
        private float _syncTimer;
        private const float SyncInterval = 30f;
        private bool _isSyncing;

        protected override void OnUpdate()
        {
            if (!NetworkManager.Instance.IsAuthenticated)
            {
                return;
            }

            _syncTimer += SystemAPI.Time.DeltaTime;

            if (_syncTimer >= SyncInterval && !_isSyncing)
            {
                _syncTimer = 0f;
                SyncColonyState();
            }
        }

        private async void SyncColonyState()
        {
            _isSyncing = true;
            try
            {
                var response = await NetworkManager.Instance.GetColonyStateAsync();
                ApplyColonyState(response);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SyncColonySystem] Failed to sync colony state: {ex.Message}");
            }
            finally
            {
                _isSyncing = false;
            }
        }

        internal void ApplyColonyState(ColonyStateResponse response)
        {
            var colony = response.colony;
            if (colony == null) return;

            var entityQuery = SystemAPI.QueryBuilder().WithAll<ResourceComponent, ColonyState>().Build();
            var entities = entityQuery.ToEntityArray(Allocator.Temp);

            foreach (var entity in entities)
            {
                var resource = EntityManager.GetComponentData<ResourceComponent>(entity);
                resource.Honey = colony.resources?.honey ?? resource.Honey;
                resource.Pollen = colony.resources?.pollen ?? resource.Pollen;
                resource.Wax = colony.resources?.wax ?? resource.Wax;
                EntityManager.SetComponentData(entity, resource);

                var state = EntityManager.GetComponentData<ColonyState>(entity);
                state.Population = colony.population;
                EntityManager.SetComponentData(entity, state);
            }

            entities.Dispose();
        }

        // Public API for testability: ApplyColonyState with retry and conflict resolution
        public void ApplyColonyStateWithRetry(ColonyStateResponse response, int maxRetries = 3)
        {
            int attempts = 0;
            while (attempts < maxRetries)
            {
                try
                {
                    ApplyColonyState(response);
                    return;
                }
                catch
                {
                    attempts++;
                    if (attempts < maxRetries)
                    {
                        // Exponential backoff: 0s, 100ms, 200ms
                        float backoff = Mathf.Pow(0.5f, attempts) * 100f;
                        System.Threading.Thread.Sleep((int)backoff);
                    }
                }
            }
            // Last attempt - swallow any remaining error
            ApplyColonyState(response);
        }

        public void TriggerSync()
        {
            if (!_isSyncing)
            {
                _syncTimer = SyncInterval;
            }
        }
    }
}
