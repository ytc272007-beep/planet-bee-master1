import { db } from './db';
import { ColonyState } from './types';
import { getUserById } from './auth';

// Narrative raid event types (mirrors CombatComponents.RaidEventType)
export enum RaidEventType {
    None = 'None',
    PyrrhicVictory = 'PyrrhicVictory',      // Won but heavy losses - reduced resources gained
    ScoutIntel = 'ScoutIntel',              // Reveals attacker's colony location
    VengefulSwarm = 'VengefulSwarm',        // Defender gets buff for next battle
    ResourceCache = 'ResourceCache',        // Bonus resources found
    AncientRuins = 'AncientRuins',          // Permanent colony upgrade chance
    FriendlyTrader = 'FriendlyTrader',      // Trade resources for rare items
    QueenBlessing = 'QueenBlessing',        // Temporary stat boost for colony
    SwarmMutation = 'SwarmMutation'         // Random unit type gets permanent upgrade
}

export interface RaidEvent {
    type: RaidEventType;
    severity: number; // 1-5
    description: string;
    resourceChanges: Record<string, number>;
    permanentEffect?: string;
    temporaryBuff?: { stat: string; multiplier: number; durationHours: number };
}

export interface Raid {
  id: string;
  attackerId: string;
  defenderId: string;
  attackerTroops: any;
  defenderTroops: any;
  state: 'pending' | 'in_progress' | 'completed';
  result?: 'attacker_wins' | 'defender_wins' | 'draw';
  attackerCasualties?: number;
  defenderCasualties?: number;
  shieldExpiry?: string;
  createdAt: string;
  // New: Narrative event that occurred during raid
  narrativeEvent?: RaidEvent;
}

export interface RaidHistoryEntry {
  id: string;
  attackerUsername: string;
  defenderUsername: string;
  result: 'attacker_wins' | 'defender_wins' | 'draw';
  timestamp: string;
  shieldGained: boolean;
  narrativeEvent?: RaidEvent;
}

export const raiding: Record<string, boolean> = {};

export function startRaid(attackerId: string, defenderId: string, attackerTroops: any, defenderTroops: any): Raid | null {
  // Prevent double-raids
  const raidKey = `${attackerId}-${defenderId}`;
  if (raiding[raidKey]) {
    return null;
  }
  raiding[raidKey] = true;

  const raidId = `raid-${Date.now()}-${Math.random().toString(36).slice(2, 9)}`;

  const raid: Raid = {
    id: raidId,
    attackerId,
    defenderId,
    attackerTroops,
    defenderTroops,
    state: 'pending',
    createdAt: new Date().toISOString(),
  };

  // Store raid in DB
  db.raids?.push(raid);

  // Schedule auto-resolve after 30 seconds (simulated)
  setTimeout(() => {
    resolveRaid(raidId);
    // Grant shield to defender if they successfully defended
    const defender = getUserById(defenderId);
    if (defender) {
      // Set 24-hour shield
      defender.shieldExpiry = new Date(Date.now() + 24 * 60 * 60 * 1000).toISOString();
    }
    delete raiding[raidKey];
  }, 30000);

  return raid;
}

export function resolveRaid(raidId: string): { outcome: string; attackerCasualties: number; defenderCasualties: number; narrativeEvent?: RaidEvent } | null {
  const raid = db.raids?.find(r => r.id === raidId);
  if (!raid) return null;

  // Use CombatSystem resolution logic
  const attackerEffectiveness = combatEffectiveness(raid.attackerTroops, raid.defenderTroops);
  const defenderEffectiveness = combatEffectiveness(raid.defenderTroops, raid.attackerTroops);

  let attackerPower = 0;
  let defenderPower = 0;

  // Calculate power from troop counts
  const troopPower: Record<string, { damage: number; hp: number }> = {
    worker: { damage: 5, hp: 50 },
    stinger: { damage: 15, hp: 80 },
    guard: { damage: 10, hp: 120 },
    queenGuard: { damage: 25, hp: 200 },
  };

  for (const [type, count] of Object.entries(raid.attackerTroops)) {
    const power = (troopPower[type as keyof typeof troopPower]?.damage ?? 5) * (count as number);
    attackerPower += power;
  }

  for (const [type, count] of Object.entries(raid.defenderTroops)) {
    const power = (troopPower[type as keyof typeof troopPower]?.damage ?? 5) * (count as number);
    defenderPower += power;
  }

  // Apply type effectiveness
  attackerPower *= attackerEffectiveness;
  defenderPower *= defenderEffectiveness;

  let outcome: string;
  let attackerCasualties = 0;
  let defenderCasualties = 0;

  if (attackerPower > defenderPower) {
    outcome = 'attacker_wins';
    // Defender loses units based on power ratio
    defenderCasualties = Math.max(1, Math.floor(defenderPower / 50));
  } else if (defenderPower > attackerPower) {
    outcome = 'defender_wins';
    // Attacker loses units based on power ratio
    attackerCasualties = Math.max(1, Math.floor(attackerPower / 50));
  } else {
    outcome = 'draw';
    attackerCasualties = 1;
    defenderCasualties = 1;
  }

  // Generate narrative event based on outcome and casualties
  const narrativeEvent = generateRaidNarrativeEvent(outcome, attackerCasualties, defenderCasualties, raid.attackerTroops, raid.defenderTroops);

  raid.state = 'completed';
  raid.result = outcome as any;
  raid.attackerCasualties = attackerCasualties;
  raid.defenderCasualties = defenderCasualties;
  raid.narrativeEvent = narrativeEvent;

  const raidInDb = db.raids?.find(r => r.id === raidId);
  if (raidInDb) {
    raidInDb.result = outcome as any;
    raidInDb.attackerCasualties = attackerCasualties;
    raidInDb.defenderCasualties = defenderCasualties;
    raidInDb.narrativeEvent = narrativeEvent;
  }

  // Apply narrative event effects to colonies
  applyNarrativeEventEffects(raid, narrativeEvent);

  return { outcome, attackerCasualties, defenderCasualties, narrativeEvent };
}

function generateRaidNarrativeEvent(outcome: string, attackerCasualties: number, defenderCasualties: number, attackerTroops: any, defenderTroops: any): RaidEvent {
  const random = Math.random();
  const totalCasualties = attackerCasualties + defenderCasualties;
  const casualtyRatio = totalCasualties > 0 ? Math.max(attackerCasualties, defenderCasualties) / totalCasualties : 0;

  let eventType: RaidEventType;
  let severity: number;
  let resourceChanges: Record<string, number> = {};
  let description = '';
  let permanentEffect: string | undefined;
  let temporaryBuff: { stat: string; multiplier: number; durationHours: number } | undefined;

  // Determine event based on outcome and battle intensity
  if (outcome === 'attacker_wins') {
    if (casualtyRatio > 0.7) {
      // Pyrrhic victory - heavy losses
      eventType = RaidEventType.PyrrhicVictory;
      severity = Math.ceil(casualtyRatio * 5);
      description = 'Victory came at a terrible cost. Your forces are battered and resource gains are reduced.';
      resourceChanges = { honey: -20, nectar: -15 };
    } else if (random < 0.3) {
      // Scout intel - reveal attacker location
      eventType = RaidEventType.ScoutIntel;
      severity = 2;
      description = 'Your scouts gathered intelligence on the enemy colony location.';
      resourceChanges = { pollen: 10 };
      permanentEffect = 'enemy_colony_revealed';
    } else if (random < 0.5) {
      // Resource cache found
      eventType = RaidEventType.ResourceCache;
      severity = Math.ceil(random * 3) + 1;
      description = 'Your foragers discovered a hidden resource cache in the conquered territory!';
      resourceChanges = { honey: 30 * severity, nectar: 20 * severity, pollen: 15 * severity };
    } else {
      // Ancient ruins - chance for permanent upgrade
      eventType = RaidEventType.AncientRuins;
      severity = 3;
      description = 'Ancient ruins were uncovered! A chance for a permanent colony upgrade.';
      resourceChanges = { royalJelly: 5, wax: 10 };
      permanentEffect = 'colony_upgrade_chance';
    }
  } else if (outcome === 'defender_wins') {
    if (random < 0.35) {
      // Vengeful swarm - defender gets buff
      eventType = RaidEventType.VengefulSwarm;
      severity = Math.ceil(random * 3) + 2;
      description = 'The hive is enraged! Your bees fight with renewed fury in the next battle.';
      temporaryBuff = { stat: 'damage', multiplier: 1.15 + severity * 0.05, durationHours: 24 };
    } else if (random < 0.6) {
      // Queen's blessing
      eventType = RaidEventType.QueenBlessing;
      severity = Math.ceil(random * 3) + 1;
      description = 'The Queen bestows her blessing! Colony production soars.';
      temporaryBuff = { stat: 'production', multiplier: 1.25 + severity * 0.05, durationHours: 48 };
      resourceChanges = { royalJelly: 10 };
    } else if (random < 0.8) {
      // Swarm mutation - random unit upgrade
      eventType = RaidEventType.SwarmMutation;
      severity = 3;
      description = 'Radiation from the battle caused a beneficial mutation in your swarm!';
      permanentEffect = 'unit_type_upgrade';
      resourceChanges = { royalJelly: 15 };
    } else {
      // Friendly trader
      eventType = RaidEventType.FriendlyTrader;
      severity = 2;
      description = 'A wandering merchant bee offers rare goods in exchange for resources.';
      resourceChanges = { honey: -50, royalJelly: 20, wax: 15 };
    }
  } else {
    // Draw outcomes
    if (random < 0.5) {
      eventType = RaidEventType.ResourceCache;
      severity = 2;
      description = 'Both sides retreat, but your scouts found a small resource cache.';
      resourceChanges = { honey: 15, nectar: 10, pollen: 10 };
    } else {
      eventType = RaidEventType.ScoutIntel;
      severity = 1;
      description = 'The stalemate revealed enemy positions.';
      permanentEffect = 'enemy_colony_revealed';
    }
  }

  return {
    type: eventType,
    severity,
    description,
    resourceChanges,
    permanentEffect,
    temporaryBuff
  };
}

function applyNarrativeEventEffects(raid: Raid, event: RaidEvent): void {
  // Apply resource changes to both attacker and defender colonies
  const attacker = getUserById(raid.attackerId);
  const defender = getUserById(raid.defenderId);

  if (attacker && attacker.colony) {
    applyResourceChanges(attacker.colony, event.resourceChanges);
    applyPermanentEffect(attacker.colony, event.permanentEffect);
    applyTemporaryBuff(attacker.colony, event.temporaryBuff);
  }

  if (defender && defender.colony) {
    // Defender gets inverted effects for some events
    const defenderChanges = { ...event.resourceChanges };
    if (event.type === RaidEventType.PyrrhicVictory || event.type === RaidEventType.VengefulSwarm) {
      // Defender benefits from attacker's pyrrhic victory or vengeful swarm
      for (const key of Object.keys(defenderChanges)) {
        defenderChanges[key] = -defenderChanges[key];
      }
    }
    applyResourceChanges(defender.colony, defenderChanges);
    applyPermanentEffect(defender.colony, event.permanentEffect);
    applyTemporaryBuff(defender.colony, event.temporaryBuff);
  }
}

function applyResourceChanges(colony: ColonyState, changes: Record<string, number>): void {
  for (const [resource, amount] of Object.entries(changes)) {
    const current = colony.resources[resource as keyof typeof colony.resources] ?? 0;
    colony.resources[resource as keyof typeof colony.resources] = Math.max(0, current + amount);
  }
}

function applyPermanentEffect(colony: ColonyState, effect?: string): void {
  if (!effect) return;

  switch (effect) {
    case 'enemy_colony_revealed':
      colony.discoveredColonies = colony.discoveredColonies ?? [];
      // Would add the enemy colony ID here
      break;
    case 'colony_upgrade_chance':
      // 30% chance for permanent upgrade
      if (Math.random() < 0.3) {
        colony.permanentUpgrades = colony.permanentUpgrades ?? [];
        colony.permanentUpgrades.push({ type: 'production_bonus', value: 0.1, timestamp: new Date().toISOString() });
      }
      break;
    case 'unit_type_upgrade':
      // Random unit type gets permanent stat boost
      const unitTypes = ['worker', 'stinger', 'guard', 'queenGuard'];
      const upgradedType = unitTypes[Math.floor(Math.random() * unitTypes.length)];
      colony.unitUpgrades = colony.unitUpgrades ?? {};
      colony.unitUpgrades[upgradedType] = (colony.unitUpgrades[upgradedType] ?? 0) + 0.1;
      break;
  }
}

function applyTemporaryBuff(colony: ColonyState, buff?: { stat: string; multiplier: number; durationHours: number }): void {
  if (!buff) return;

  colony.temporaryBuffs = colony.temporaryBuffs ?? [];
  colony.temporaryBuffs.push({
    stat: buff.stat,
    multiplier: buff.multiplier,
    expiresAt: new Date(Date.now() + buff.durationHours * 60 * 60 * 1000).toISOString()
  });
}

export function getRaidHistory(userId: string): RaidHistoryEntry[] {
  return db.raids
    .filter(r => r.attackerId === userId || r.defenderId === userId)
    .map(r => ({
      id: r.id,
      attackerUsername: getUserById(r.attackerId)?.username ?? 'Unknown',
      defenderUsername: getUserById(r.defenderId)?.username ?? 'Unknown',
      result: r.result ?? 'draw',
      timestamp: r.createdAt,
      shieldGained: !!r.shieldExpiry,
      narrativeEvent: r.narrativeEvent
    }));
}

// Export the combat effectiveness function for use by other modules
export { combatEffectiveness };

function combatEffectiveness(attacking: any, defending: any): number {
  const typeEffectiveness: Record<string, Record<string, number>> = {
    worker: { worker: 1.0, stinger: 0.4, guard: 2.5, queenGuard: 0.75 },
    stinger: { worker: 2.5, stinger: 1.0, guard: 0.4, queenGuard: 0.5 },
    guard: { worker: 0.4, stinger: 2.5, guard: 1.0, queenGuard: 1.5 },
    queenGuard: { worker: 1.5, stinger: 1.5, guard: 1.5, queenGuard: 1.0 },
  };

  const attackTypes = Object.keys(attacking).filter(k => (attacking as any)[k] > 0);
  const defendTypes = Object.keys(defending).filter(k => (defending as any)[k] > 0);

  const attackType = attackTypes[0] || 'worker';
  const defendType = defendTypes[0] || 'worker';

  return (typeEffectiveness[attackType]?.[defendType] ?? 1.0);
}