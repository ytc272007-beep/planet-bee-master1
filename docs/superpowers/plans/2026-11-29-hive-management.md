# Planet Bee Hive Management Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Implement the core Hive Management system including building placement, resource management (Honey/Pollen/Wax), and population growth mechanics, utilizing the existing Unity DOTS/ECS architecture.

**Architecture:** Use ECS Systems to iterate over `ResourceComponent` and `ColonyState`. Introduce a `BuildingRegistry` for building stats and use `EntityCommandBuffer` for structural changes (adding/upgrading buildings).

**Tech Stack:** Unity DOTS (Entities, Systems, Components)

**Spec:** `/work/planet-bee-master/docs/game-design-plan.md`

## Global Constraints

- Unity DOTS/ECS architecture must be used (unmanaged components only).
- All resource management must happen within simulation systems.
- Syncing with backend must use existing `NetworkManager` patterns.
- Follow existing namespace `PlanetBee.ECS.Hive`.

## Review Focus

1. **Resource Underflow:** Current implementation allows negative resources; `math.max(0, ...)` logic must be strictly enforced.
2. **Sync Frequency:** Frequent backend syncing can cause race conditions or performance hits; `SyncInterval` of 30s must be strictly followed.
3. **Building Validation:** Queen Chamber level dependencies must be validated before allowing chamber upgrades.
4. **Population Cap:** Must not exceed calculated limit based on chamber levels.
5. **Entity Lifecycle:** Building entities must persist correctly through scene changes/game saves via ECS serialization patterns.

---

### Task 1: Hive Management Core Systems

**Files:**
- Modify: `/work/planet-bee-master/Assets/Scripts/ECS/Hive/ColonyComponents.cs`
- Create: `/work/planet-bee-master/Assets/Scripts/ECS/Hive/BuildingSystems.cs`
- Test: `/work/planet-bee-master/Tests/Editor/ECS/HiveSimTests.cs`

**Interfaces:**
- Consumes: `ResourceComponent` (existing)
- Produces: `BuildingComponent` (new), `BuildingRegistry` (new)

- [ ] **Step 1: Write failing test for building production and dependency**
- [ ] **Step 2: Run test to verify it fails**
- [ ] **Step 3: Implement `BuildingRegistry` and `BuildingSystem` to manage production based on building level**
- [ ] **Step 4: Run test to verify it passes**
- [ ] **Step 5: Commit**

### Task 2: Resource Logic & Decay

**Files:**
- Modify: `/work/planet-bee-master/Assets/Scripts/ECS/Hive/ColonySystems.cs`
- Test: `/work/planet-bee-master/Tests/Editor/ECS/HiveSimTests.cs`

**Interfaces:**
- Consumes: `ResourceComponent`
- Produces: `ResourceDecaySystem`

- [ ] **Step 1: Write failing test for Honey upkeep cost and decay**
- [ ] **Step 2: Run test to verify it fails**
- [ ] **Step 3: Update `ResourceProductionSystem` to handle upkeep costs based on population**
- [ ] **Step 4: Run test to verify it passes**
- [ ] **Step 5: Commit**

### Task 3: Sync & Backend Integration

**Files:**
- Modify: `/work/planet-bee-master/Assets/Scripts/ECS/Hive/ColonySystems.cs`

**Interfaces:**
- Consumes: `NetworkManager` (existing)
- Produces: `SyncColonySystem` (updated)

- [ ] **Step 1: Write test for `SyncColonySystem` handling server response data**
- [ ] **Step 2: Run test to verify it fails**
- [ ] **Step 3: Implement improved `ApplyColonyState` to ensure ECS component atomicity**
- [ ] **Step 4: Run test to verify it passes**
- [ ] **Step 5: Commit**
