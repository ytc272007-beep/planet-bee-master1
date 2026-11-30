# Planet Bee: Underground Kingdom — Game Design Document

**Version:** 1.0  
**Date:** 2026-11-29  
**Status:** Draft for Review  
**Reference Game:** *The Ants: Underground Kingdom* (rebuilt.apk) — 1:1 feature parity target

---

## 1. Vision & Core Concept

### 1.1 Elevator Pitch
A bee-themed 4X strategy game where players build and manage a thriving underground hive, forage the surface world for resources, raid rival colonies, and guide their Queen from humble beginnings to an unstoppable swarm empire. Built on Unity DOTS/ECS for massive-scale simulation with a live backend.

### 1.2 Core Fantasy
*"From a single Queen to a continent-spanning hive mind — every bee has a purpose, every flower a prize, every rival a threat."*

### 1.3 Design Pillars
| Pillar | Description |
|--------|-------------|
| **Hive Management** | Deep underground base-building with comb chambers, resource logistics, brood rearing, and troop training |
| **World Exploration** | Hex-grid overworld with biomes, POIs, fog of war, and dynamic events |
| **Tactical Combat** | Rock-paper-scissors unit balance, formations, abilities, and narrative raid events |
| **Colony Progression** | Persistent upgrades, buffs, mutations, and seasonal meta-progression |
| **Social & Competitive** | Alliances (co-ops), leagues, leaderboards, co-op events |

---

## 2. Story & Lore

### 2.1 Origin Story — "The Great Migration"

> **Year 0 — The Collapse:** The Old Hive, a sprawling metropolis beneath the Ancient Oak, fell to the **Parasitic Mite Plague**. The Queen's pheromones faltered. The brood withered. The stores rotted.
>
> **The Exodus:** A young Queen — *Apis Regalis* — led the surviving workers through the root tunnels, guided by the **Dance of the Scouts** who found a new sanctuary: **The Hollow Glade**, a network of limestone caverns beneath a forgotten meadow, rich with wildflowers, free of mites, and defensible.
>
> **The Founding:** The Queen laid the First Brood in the **Royal Chamber**. The first workers emerged, built the **Founding Comb**, and swore the **Oath of the Swarm**: *We build. We forage. We defend. We endure.*
>
> **Now:** The hive grows. But the surface is not empty. Rival colonies, wasp empires, human encroachment, and the returning Mite threat loom. The Queen's pheromones call: **Expand. Dominate. Survive.**

### 2.2 Factions & Narrative Arcs
| Faction | Role | Narrative Hook |
|---------|------|----------------|
| **The Player's Colony (Apis Regalis)** | Protagonist | Rebuild from nothing; uncover ancient bee secrets |
| **Rival Bee Colonies** | PvP/PvE opponents | Compete for flowering territories; raid/ally |
| **Vespid Empire (Wasps/Hornets)** | Primary PvE antagonist | Seasonal invasions; boss raids; territory control |
| **Human Presence** | Environmental threat/opportunity | Pesticides, urbanization, but also gardens/beekeepers |
| **Ancient Hive Ruins** | Mystery/Lore | Dungeon-like POIs with permanent upgrades |
| **The Mite Plague** | Recurring crisis event | Periodic pandemics requiring colony-wide response |

---

## 3. Two Core Gameplay Areas

### 3.1 Area 1: Inside the Hive (Underground Management View)

**Visual Style:** Cross-section view of hexagonal comb chambers, dim bioluminescent lighting, pheromone trails connecting chambers.

#### 3.1.1 Building Types (Comb Chambers)

| Building | Function | Upgrade Path | Unlock Condition |
|----------|----------|--------------|------------------|
| **Queen Chamber** | Core building; increases max population, unlocks new chambers | L1→L25: +pop cap, +pheromone radius, +royal jelly output | Start (L1) |
| **Nursery / Brood Chamber** | Converts larvae → adult bees; sets unit production queue | L1→L20: +slots, -incubation time, +mutation chance | Queen Chamber L2 |
| **Honey Storage (Honey Pot)** | Stores Honey (primary currency/food) | L1→L30: +capacity, +decay protection, +auto-trade | Start (L1) |
| **Pollen Silo** | Stores Pollen (troop training resource) | L1→L20: +capacity, +processing efficiency | Queen Chamber L3 |
| **Wax Glandery** | Produces Wax (construction resource) from Honey | L1→L15: +production rate, +efficiency | Queen Chamber L4 |
| **Royal Jelly Synthesizer** | Produces Royal Jelly (elite/Queen upgrades) | L1→L10: +output, +quality tiers | Queen Chamber L8 |
| **Nectar Refinery** | Converts raw Nectar → Honey (processing) | L1→L15: +conversion rate, +byproduct Pollen | Queen Chamber L5 |
| **Guard Post** | Trains Guard units; enables defensive formations | L1→L20: +queue size, +training speed, +formation slots | Queen Chamber L4 |
| **Stinger Barracks** | Trains Stinger units; unlocks offensive abilities | L1→L20: +queue size, +training speed, +ability tiers | Queen Chamber L5 |
| **Worker Quarters** | Trains Worker units; increases forager capacity | L1→L20: +queue size, +forager slots, +carry capacity | Start (L1) |
| **Queen Guard Sanctum** | Trains Queen Guard (elite); requires Royal Jelly | L1→L10: +queue (max 1), +stats, +Royal Decree tiers | Queen Chamber L12, Royal Jelly Synth L3 |
| **Scout Tower / Dance Floor** | Increases fog-of-war reveal range; spawns foragers | L1→L15: +vision range, +forager speed, +event luck | Queen Chamber L3 |
| **Pheromone Relay** | Reduces building cooldowns; links chambers for bonuses | L1→L10: -cooldown %, +adjacency bonuses | Queen Chamber L6 |
| **Hive Entrance / Gate** | Defensive structure; controls raid access | L1→L15: +HP, +turret slots, +siege resistance | Queen Chamber L2 |
| **Archive / Memory Comb** | Unlocks permanent mutations/techs via Ancient Ruins finds | L1→L5: +tech slots, +research speed | Queen Chamber L10, Archive discovery |

#### 3.1.2 Hive Layout Mechanics
- **Hex-grid comb placement** — adjacent chambers grant **synergy bonuses** (e.g., Nursery + Queen Chamber = faster brood)
- **Pheromone trails** — auto-drawn between connected chambers; upgrade to reduce resource transport time
- **Depth levels** — deeper chambers = safer from raids but longer transport times; unlock at Queen Chamber L5, L10, L15
- **Comb damage** — raids can destroy chambers; repair costs Wax + time

#### 3.1.3 Resource Management (5 Resources)

| Resource | Primary Source | Primary Sink | Decay/Cap | Strategic Role |
|----------|----------------|--------------|-----------|----------------|
| **Nectar** | Foraging (Flower Patches), World Chunks | Refined → Honey | No cap, slow decay | Raw income; gathered outside |
| **Honey** | Nectar Refinery, Honey Storage | Troop upkeep, building upgrades, trading | Cap by Storage level | **Main currency**; food for population |
| **Pollen** | Foraging (Flower Patches, Aphid Farms), World Chunks | Troop training, brood food, upgrades | Cap by Silo level | **Military resource**; limits army size |
| **Wax** | Wax Glandery (converts Honey), Rare POIs | Building construction, comb repair, chamber upgrades | Cap by Storage | **Construction resource**; expansion bottleneck |
| **Royal Jelly** | Royal Jelly Synthesizer (Honey+Pollen), Rare POIs, Events | Queen Guard, Queen upgrades, mutations, elite tech | Cap by Synthesizer | **Prestige resource**; late-game power |

**Resource Flow:**
```
Nectar (world) → [Nectar Refinery] → Honey → [Wax Glandery] → Wax
Honey + Pollen → [Royal Jelly Synth] → Royal Jelly
Pollen (world) → [Pollen Silo] → Training/Upgrades
Honey → Population upkeep (per tick)
```

**Population Mechanics:**
- **Max Population** = Queen Chamber level × 50 + Nursery level × 10
- **Population Growth** = Nursery output − Honey upkeep − raid losses
- **Idle Workers** auto-assign to: foraging, construction, resource transport

---

### 3.2 Area 2: Outside the Hive (World Map View)

**Visual Style:** Hex-grid overworld, biome coloring, fog of war, hive markers, POI icons, forager trails.

#### 3.2.1 World Map Structure
- **Hex Grid** — radius scales with Queen Chamber level (start: 3 chunks, max: 50+)
- **Chunks** — each = 1 hex tile; contains biome, resources, POIs, threat level
- **Biomes (8 types)** — each with unique resource weights, POI spawn rates, enemies:

| Biome | Nectar | Pollen | Water | Wax | Royal Jelly | Key POIs | Threat |
|-------|--------|--------|-------|-----|-------------|----------|--------|
| **Meadow** | High | High | Med | Low | None | Flower Patch, Aphid Farm | Low |
| **Forest** | Med | High | High | Med | Rare | Rare Flower, Water Source | Med |
| **Garden** | High | Med | Med | Low | None | Flower Patch, Human Structure | Low |
| **Urban** | Low | Low | Low | High | None | Human Structure, Water Source | High |
| **Wasteland** | None | None | None | High | Rare | Enemy Nest, Rare Flower | Very High |
| **Mountains** | Low | Low | High | Med | Rare | Water Source, Ancient Ruins | High |
| **Swamp** | Med | Med | High | Low | Med | Aphid Farm, Rare Flower | Med |
| **Desert** | Low | Low | None | High | None | Rare Flower, Enemy Nest | High |

#### 3.2.2 POI Types & Mechanics

| POI Type | Resources | Mechanics | Respawn | Contestable |
|----------|-----------|-----------|---------|-------------|
| **Flower Patch** | Nectar, Pollen | Foragers harvest over time; depletes | 2–6 hrs | Yes (PvP) |
| **Aphid Farm** | Honey (via honeydew), Pollen | Requires Guard to defend from ladybugs | 4–8 hrs | Yes |
| **Enemy Nest** | Wax, Royal Jelly (on destroy) | Combat encounter; yields loot | 12–24 hrs | No (PvE) |
| **Human Structure** | Wax, Rare items | Stealth event; risk of pesticide | 24+ hrs | No |
| **Water Source** | Water (forager stamina), Royal Jelly chance | Required for distant foraging | Permanent | Yes |
| **Rare Flower** | High Nectar/Pollen, Royal Jelly chance | Limited harvests; high competition | 48+ hrs | Yes |
| **Ancient Ruins** | Permanent mutation, Archive fragments | Dungeon delve; co-op event | Weekly | Co-op only |

#### 3.2.3 Forager System
- **Forager Units** — spawned from Scout Tower; each = 1 entity on world map
- **Attributes:** Vision Range, Move Speed, Carry Capacity, Exploration Skill, Luck
- **Actions:** Explore (reveal fog), Harvest (gather from POI), Scout (reveal enemy hive), Return (deposit resources)
- **Stamina** — consumes Water; exhausted foragers return automatically
- **Events** — triggered on chunk entry (see Exploration Events below)

#### 3.2.4 Fog of War & Vision
- **States:** Unexplored (black) → Explored (gray, static) → Revealed (full vision) → Visible (real-time)
- **Vision Sources:** Hive (radius), Scout Tower (bonus), Foragers (mobile), Allied hives (shared)
- **Intel Sharing** — Alliance members share Revealed chunks

#### 3.2.5 Other Hives (PvP/PvE)
- **Player Hives** — ranked by Colony Power; can raid, scout, ally, trade
- **NPC Hives** — difficulty tiers (Weak/Normal/Strong/Elite); scripted behavior
- **Vespid Strongholds** — boss locations; require alliance raids
- **Hive Interaction:**
  - **Raid** — send troops to steal resources (see Combat)
  - **Scout** — reveal troop composition, building levels
  - **Trade** — resource exchange (alliance only)
  - **Reinforce** — send troops to defend ally
  - **Declare War/Ally** — diplomatic states

---

## 4. Troop System & Combat

### 4.1 Unit Types (4 + Queen)

| Unit | Role | Counter | Stats Focus | Signature Ability | Upgrade Path |
|------|------|---------|-------------|-------------------|--------------|
| **Worker** | Economy / Support | Strong vs Guard | HP, Carry, Speed, Heal | **HoneyDrop** — heals nearby allies | L1→L10: +heal, +carry, +SwarmTactics |
| **Stinger** | DPS / Assassin | Strong vs Worker | Damage, Speed, Range, Crit | **DiveBomb** — first-strike burst + VenomSting DoT | L1→L10: +damage, +DoT, +penetration |
| **Guard** | Tank / Control | Strong vs Stinger | HP, Armor, Taunt, Formation | **Taunt** — forces target + ShieldWall formation DR | L1→L10: +armor, +taunt duration, +aura |
| **Queen Guard** | Elite / Commander | Strong vs All | All stats, Aura, Leader | **RoyalDecree** — global buff + QueenPresence (no retreat) | L1→L5: +aura radius, +buff potency |
| **Queen** | Commander (1 per colony) | N/A | Pheromone radius, Global buffs | **Swarm Command** — activates colony-wide abilities | L1→L25: via Queen Chamber |

**Rock-Paper-Scissors Balance:**
```
Worker  → beats → Guard  → beats → Stinger  → beats → Worker
Queen Guard beats all (but expensive, limited to 1–5)
```

### 4.2 Formations (4 Types)
| Formation | Bonus | Best For |
|-----------|-------|----------|
| **Line** | +Range, +Focus Fire | Stinger/Worker ranged |
| **Wedge** | +Damage, +Penetration | Stinger charge, Guard break |
| **Circle** | +Armor, +AoE Resistance | Guard defense, Queen Guard protect |
| **Scatter** | +Speed, +Evasion, -AoE Dmg | Worker retreat, harassment |

### 4.3 Combat Resolution (Auto-Resolved, Deterministic)
1. **Pre-Combat:** Compare total Power (troops × stats × formation × terrain)
2. **Ability Phase:** Trigger abilities in Initiative order (Speed-based)
3. **Exchange Rounds:** Simultaneous damage application with type effectiveness multipliers
4. **Morale Check:** Units flee if casualties > threshold (Queen Guard prevents)
5. **Outcome:** Attacker Wins / Defender Wins / Draw → Resource transfer, casualties, RaidEvent

### 4.4 Raid Events (Narrative Outcomes)
| Event | Trigger | Effect |
|-------|---------|--------|
| **Pyrrhic Victory** | Won but >50% losses | -50% resources gained |
| **Scout Intel** | Scout survived | Reveal attacker's hive location 24h |
| **Vengeful Swarm** | Defender lost Queen Guard | Defender +20% stats next battle |
| **Resource Cache** | Lucky roll (Luck stat) | +100–500% bonus loot |
| **Ancient Ruins** | Raid Ancient Ruins POI | Permanent mutation chance |
| **Friendly Trader** | Neutral POI interaction | Trade resources for rare items |
| **Queen Blessing** | Queen Guard present | Colony +15% all production 24h |
| **Swarm Mutation** | Rare roll | Random unit type +1 permanent tier |

---

## 5. Progression: Early / Mid / Late Game

### 5.1 Early Game (Days 1–7 | Queen Chamber L1–L8)
**Goal:** Establish stable resource loop, secure local territory, build first army.

| Milestone | Requirements | Rewards |
|-----------|--------------|---------|
| **First Brood** | Nursery L1, Honey 200 | 10 Workers |
| **First Forager** | Scout Tower L1 | Explore 3 chunks |
| **First Flower Patch** | Discover Flower Patch POI | Nectar/Pollen income |
| **First Raid** | Guard Post L1, 5 Guards | Loot + Raid Event chance |
| **Queen Chamber L5** | Honey 5k, Wax 1k, Pollen 500 | Unlock Stinger Barracks, Nectar Refinery |
| **Alliance Join** | Apply to/accept invite | Shared vision, trade, co-op |

**Key Activities:**
- Optimize Nursery queue (Workers → Guards → Workers)
- Claim 3–5 Flower Patches nearby
- Upgrade Honey Storage to prevent waste
- Complete tutorial quest chain

**Threats:** NPC wasp scouts, resource depletion, honey decay

---

### 5.2 Mid Game (Days 8–30 | Queen Chamber L9–L18)
**Goal:** Expand territory, specialize army, engage in PvP/alliance warfare.

| Milestone | Requirements | Rewards |
|-----------|--------------|---------|
| **Queen Chamber L10** | All storage L8, 50k Honey | Unlock Royal Jelly Synth, Depth 2 |
| **First Queen Guard** | Queen Guard Sanctum L1, Royal Jelly 100 | Elite unit + Royal Decree |
| **Alliance War** | Alliance vs Alliance declaration | Territory control, season points |
| **Ancient Ruins Clear** | Co-op event (5+ players) | Permanent mutation (e.g., +10% Worker speed) |
| **Vespid Invasion Repel** | Seasonal event | Unique cosmetic, Royal Jelly |
| **League Promotion** | Reach Silver League | Better daily rewards, matchmaking |

**Key Activities:**
- Specialize: Raid build (Stingers) vs Defense build (Guards) vs Economy (Workers)
- Manage multiple foraging parties across biomes
- Trade surplus via alliance market
- Research mutations from Archive
- Participate in Co-op Events (weekly)

**Threats:** Rival player raids, Vespid patrols, pesticide events, resource wars

---

### 5.3 Late Game (Day 31+ | Queen Chamber L19–L25)
**Goal:** Server dominance, maxed colony, seasonal championships, meta mastery.

| Milestone | Requirements | Rewards |
|-----------|--------------|---------|
| **Queen Chamber L25 (Max)** | All buildings L20+, 1M Honey | Apex cosmetics, unique Queen skin |
| **All 4 Mutations Maxed** | Archive L5, 10+ Ruin clears | "Perfect Swarm" title, stat cap break |
| **Season Champion** | Rank 1 in League | Exclusive cosmetic, server-wide buff |
| **World Boss Kill** | Alliance raid Vespid Queen | Legendary mutation fragment |
| **Full Map Control** | Alliance holds 50%+ chunks | Passive resource tax from all |

**Key Activities:**
- Min-max troop compositions for current meta
- Manage multiple satellite hives (outposts)
- Political gameplay: diplomacy, betrayal, server politics
- Theorycraft mutation combos
- Mentor new players (veteran rewards)

**Threats:** Server-wide events, coordinated multi-alliance wars, balance patches

---

## 6. Colony Progression Systems

### 6.1 Building Upgrades
- **Cost:** Honey + Wax + Time (scales exponentially)
- **Queue:** 1 base + 1 per Pheromone Relay level
- **Instant Complete:** Royal Jelly (premium) or Gems (IAP)

### 6.2 Troop Upgrades (Barracks/Sanctum)
- **Tier 1–10** per unit type
- **Cost:** Pollen + Honey + Time
- **Effects:** +10% stats/tier, unlock ability tiers at T3/T6/T9
- **Visual:** Distinct sprite variants per tier

### 6.3 Buffs (Temporary)
| Buff | Source | Duration | Effect |
|------|--------|----------|--------|
| **Queen's Blessing** | Queen Chamber ability | 1–24h | +Production, +Training Speed |
| **Pheromone Surge** | Pheromone Relay | 30m | -50% Cooldowns |
| **Forager's Luck** | Scout Tower ability | 2h | +Event chance, +Rare drops |
| **Swarm Fury** | Win 3 raids in row | 1h | +25% Damage |
| **Honey Flow** | Daily login / Event | 24h | +50% Honey production |

### 6.4 Mutations (Permanent, from Ancient Ruins)
| Mutation | Effect | Rarity |
|----------|--------|--------|
| **Chitin Hardening** | All units +5% Armor | Common |
| **Metabolic Efficiency** | -10% Honey upkeep | Common |
| **Compound Eyes** | +1 Forager vision range | Uncommon |
| **Venom Sacs** | Stinger DoT +50% | Uncommon |
| **Royal Bloodline** | Queen Guard +1 max count | Rare |
| **Hive Mind** | Formation bonuses +20% | Rare |
| **Ancient Genetics** | Unlocks Tier 11 upgrades | Legendary |

---

## 7. Seasons & Live Operations

### 7.1 Season Structure (8 weeks)
| Phase | Weeks | Focus |
|-------|-------|-------|
| **Spring Awakening** | 1–2 | Expansion, new players, PvE |
| **Summer Bloom** | 3–4 | Peak PvP, territory wars |
| **Autumn Harvest** | 5–6 | Resource stockpiling, co-op bosses |
| **Winter Dormancy** | 7–8 | Defense, survival, season rewards |

### 7.2 Battle Pass (Free + Premium)
- **Tracks:** Forager, Warrior, Builder, Diplomat
- **Rewards:** Cosmetics, Resources, Speedups, Mutation Fragments, Queen Skins

### 7.3 Seasonal Events
| Event | Frequency | Mechanics |
|-------|-----------|-----------|
| **Vespid Invasion** | Bi-weekly | Server-wide boss; alliance coordination |
| **Great Migration** | Monthly | Map reshuffle; new biomes appear |
| **Pesticide Scare** | Random | Temporary -production; requires cleanse |
| **Beekeeper Blessing** | Weekly | Human structure POIs become friendly |
| **Solar Eclipse** | Seasonal | Night biome mechanics; rare POIs |

---

## 8. Monetization (F2P Friendly)

| System | Implementation |
|--------|----------------|
| **Gems (Premium Currency)** | Daily login, achievements, IAP; used for: instant complete, queue slots, cosmetics |
| **Battle Pass** | Seasonal; free track viable, premium = 2× rewards + exclusive cosmetics |
| **Cosmetics Only** | Queen skins, hive themes, particle effects, emotes — **no power** |
| **Ad Rewards** | Optional: 2× harvest, instant forage return, free daily gem |
| **IAP Packs** | Starter, Growth, War Chest — resources + speedups + cosmetics |
| **No Pay-to-Win** | All gameplay-affecting items earnable; premium only accelerates |

---

## 9. Technical Architecture Mapping

### 9.1 Existing Systems → Design Features

| Design Feature | Existing Implementation | Gap / To Build |
|----------------|------------------------|----------------|
| Hive Buildings | `ColonyComponents.cs` (ResourceComponent, ColonyState) | Building entities, upgrade logic, adjacency bonuses |
| Resource Production | `ResourceProductionSystem.cs` | 5-resource flow, decay, storage caps |
| Brood/Troop Training | `BroodDevelopmentSystem.cs` | Unit queues, training times, tier upgrades |
| World Map Hex Grid | `WorldMapComponents.cs` (WorldChunk, BiomeType, HexCoord) | Chunk generation, biome logic, POI spawning |
| Foragers | `ForagerUnit` component | AI behavior, stamina, event triggering |
| Fog of War | `FogOfWar` component | Vision propagation, alliance sharing |
| Combat Units | `CombatArchetypes.cs`, `CombatComponents.cs` | Auto-resolver, formation logic, ability system |
| Raids | `RaidSystem.cs`, backend `raid.ts` | Matchmaking, replay, resource transfer |
| Colony Sync | `SyncColonySystem.cs`, backend `economy.ts` | Full state serialization, conflict resolution |
| Alliance/Co-op | Backend `coop.ts`, `league.ts` | Chat, shared vision, co-op events, war system |
| Seasons/Events | Backend `season.ts`, `events.ts` | Calendar, rewards, leaderboards |
| Quests | Backend `quests.ts` | Tutorial chain, dailies, seasonals |
| Cosmetics | Backend `cosmetics.ts`, `CosmeticManager` | Skin system, preview, inventory |

### 9.2 Key Implementation Priorities
1. **Hive View UI** — Comb placement, building upgrade, resource display
2. **World Map View** — Hex rendering, fog, forager control, POI interaction
3. **Combat Resolver** — Deterministic simulation using existing archetypes
4. **Raid Pipeline** — Start → March → Resolve → Report (with events)
5. **Progression Loop** — Quest → Resource → Upgrade → Unlock → Repeat
6. **Alliance Features** — Chat, shared map, co-op events, war declarations

---

## 10. 1:1 Feature Parity Checklist (The Ants → Planet Bee)

| The Ants Feature | Bee Equivalent | Status |
|------------------|----------------|--------|
| Queen Ant | Queen Bee | ✅ Designed |
| Worker Ants | Worker Bees | ✅ Designed |
| Soldier Ants | Stinger Bees | ✅ Designed |
| Specialized Soldiers | Guard / Queen Guard | ✅ Designed |
| Underground Nest | Hive Comb Chambers | ✅ Designed |
| Mushroom/Fungus Farms | Nectar Refinery / Pollen Silo | ✅ Designed |
| Meat/Protein | Pollen | ✅ Designed |
| Water | Water (forager stamina) | ✅ Designed |
| Anthill Surface | Hive Entrance / World Map | ✅ Designed |
| Exploration (Map) | Foraging (World Map) | ✅ Designed |
| Resource Tiles (Food/Water) | Flower Patches / Water Sources | ✅ Designed |
| Enemy Creatures | Wasps, Spiders, Mites | ✅ Designed |
| Alliance System | Bee Alliance / Co-op | ✅ Backend ready |
| League/Ranking | Colony Power League | ✅ Backend ready |
| Seasonal Events | Seasonal Bloom/Invasion | ✅ Backend ready |
| Mutations/Evolution | Genetic Mutations | ✅ Designed |
| Hero Ants (Special) | Queen Guard (Elite) | ✅ Designed |
| Pheromone Trails | Pheromone Relay System | ✅ Designed |
| Raids/Attacks | Colony Raids | ✅ System exists |
| Scout/Intel | Forager Scout | ✅ Designed |
| Trade/Market | Alliance Trade | ✅ Backend ready |
| Daily Quests | Forager/Daily Quests | ✅ Backend ready |
| Battle Pass | Season Battle Pass | ✅ Backend ready |
| Cosmetics/Skins | Queen/Hive Skins | ✅ Backend ready |

---

## 11. Risks & Mitigations

| Risk | Likelihood | Impact | Mitigation |
|------|------------|--------|------------|
| Combat balance (RPS) feels unfair | High | High | Extensive sim testing; telemetry-driven patches |
| Late-game resource inflation | High | Medium | Sinks: mutations, cosmetics, alliance taxes |
| PvP toxicity / bullying | Medium | High | Shield system, matchmaking brackets, reporting |
| F2P frustration (time gates) | Medium | Medium | Generous free track; ad rewards; catch-up mechanics |
| Server performance (DOTS scale) | Low | High | Load testing; chunk streaming; interest management |
| Content cadence burnout | Medium | Medium | Modular event system; community-driven content |

---

## 12. Next Steps (Implementation Plan)

1. **Week 1–2:** Hive View MVP — Building placement, resource display, upgrade queue
2. **Week 3–4:** World Map MVP — Hex rendering, forager spawn/control, POI harvesting
3. **Week 5–6:** Combat Resolver — Deterministic sim, formations, abilities, raid pipeline
4. **Week 7–8:** Progression Loop — Quests, tutorials, unlocks, mutation system
5. **Week 9–10:** Alliance & Social — Chat, shared vision, co-op events, war system
6. **Week 11–12:** LiveOps — Seasons, battle pass, events, cosmetics, monetization
7. **Week 13–14:** Polish & Balance — Telemetry, A/B tests, soft launch prep

---

## 13. Appendix: Quick Reference Tables

### 13.1 Building Unlock Tree
```
Queen Chamber L1
├── Nursery L1 (L2)
├── Honey Storage L1 (Start)
├── Worker Quarters L1 (Start)
├── Hive Entrance L1 (L2)
├── Scout Tower L1 (L3)
├── Pollen Silo L1 (L3)
├── Guard Post L1 (L4)
├── Wax Glandery L1 (L4)
├── Nectar Refinery L1 (L5)
├── Stinger Barracks L1 (L5)
├── Pheromone Relay L1 (L6)
├── Royal Jelly Synth L1 (L8)
├── Depth 2 Unlock (L10)
├── Archive L1 (L10)
├── Queen Guard Sanctum L1 (L12 + RJ Synth L3)
└── Depth 3 Unlock (L15)
    └── Queen Chamber L25 (Max)
```

### 13.2 Resource Production Rates (Base/L1)
| Building | Output/Tick | Input | Upgrade Scaling |
|----------|-------------|-------|-----------------|
| Nectar Refinery | 10 Nectar → 8 Honey | Nectar | +20%/level |
| Wax Glandery | 50 Honey → 5 Wax | Honey | +15%/level |
| Royal Jelly Synth | 100 Honey + 50 Pollen → 1 RJ | Honey, Pollen | +10%/level |
| Forager (Flower Patch) | 20 Nectar + 15 Pollen/hr | — | +Skill, +Luck |

### 13.3 Troop Training Costs (Base/L1)
| Unit | Honey | Pollen | Wax | Royal Jelly | Time |
|------|-------|--------|-----|-------------|------|
| Worker | 10 | 5 | 0 | 0 | 30s |
| Guard | 20 | 20 | 5 | 0 | 2m |
| Stinger | 15 | 30 | 0 | 0 | 3m |
| Queen Guard | 100 | 50 | 20 | 10 | 30m |

---

**Document Status:** Ready for team review. Approve to proceed with implementation planning via `superpowers:writing-plans`.