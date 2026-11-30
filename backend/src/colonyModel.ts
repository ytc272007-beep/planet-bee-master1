// Planet Bee v1 colony economy. Pure functions, no express, so it is easy to test.
// Rates are per MINUTE at level 1. Numbers are v1 first-pass: tune in DEFS / RATES.

export type ResKey = 'nectar' | 'pollen' | 'honey' | 'wax' | 'royalJelly';
export type CostKey = 'honey' | 'pollen' | 'wax' | 'royalJelly';
export type Res = Record<ResKey, number>;
export type Cost = Record<CostKey, number>;

export interface Building { id: string; type: string; level: number }
export interface Colony { buildings: Building[]; res: Res; population: number; updatedAt: number }

export interface BuildingDef {
  type: string;
  maxLevel: number;
  unlockQueenLevel: number;   // v1 gates are compressed vs the GDD (no foraging yet)
  base: Partial<Cost>;        // cost of level 1; level N costs base * COST_GROWTH^(N-1)
  rateGrowth: number;         // production multiplier per level
}

export const COST_GROWTH = 1.6;
export const OFFLINE_CAP_SEC = 8 * 3600;
export const MAX_SLOTS = 7;
export const QUEEN_MAX_LEVEL = 5;

export const DEFS: BuildingDef[] = [
  { type: 'QueenChamber',          maxLevel: 5, unlockQueenLevel: 1, base: { honey: 150, wax: 60, pollen: 40 }, rateGrowth: 1 },
  { type: 'HoneyStorage',          maxLevel: 5, unlockQueenLevel: 1, base: { honey: 100, wax: 40 },             rateGrowth: 1 },
  { type: 'WorkerQuarters',        maxLevel: 5, unlockQueenLevel: 1, base: { honey: 80, wax: 30 },              rateGrowth: 1.15 },
  { type: 'NectarRefinery',        maxLevel: 5, unlockQueenLevel: 1, base: { honey: 120, wax: 60 },             rateGrowth: 1.2 },
  { type: 'WaxGlandery',           maxLevel: 5, unlockQueenLevel: 1, base: { honey: 180, wax: 40 },             rateGrowth: 1.15 },
  { type: 'PollenSilo',            maxLevel: 5, unlockQueenLevel: 1, base: { honey: 100, wax: 50 },             rateGrowth: 1.15 },
  { type: 'Nursery',               maxLevel: 5, unlockQueenLevel: 2, base: { honey: 150, wax: 60 },             rateGrowth: 1 },
  { type: 'GuardPost',             maxLevel: 5, unlockQueenLevel: 3, base: { honey: 200, wax: 80, pollen: 60 }, rateGrowth: 1 },
  { type: 'RoyalJellySynthesizer', maxLevel: 5, unlockQueenLevel: 4, base: { honey: 400, wax: 150, pollen: 150 }, rateGrowth: 1.1 },
];

export const START_BUILDINGS = ['QueenChamber', 'HoneyStorage', 'WorkerQuarters'];

const RATES = {
  nectarGather: 120,        // WorkerQuarters: nectar / min (placeholder for foraging)
  refineIn: 120, refineOut: 0.8,     // NectarRefinery: nectar -> honey
  waxIn: 60, waxOut: 0.2,            // WaxGlandery: honey -> wax
  pollenGather: 36,                  // PollenSilo: pollen / min (placeholder for foraging)
  rjUnits: 0.6, rjHoney: 100, rjPollen: 50, // RoyalJellySynthesizer: 100 honey + 50 pollen -> 1 RJ
  upkeepDiv: 20,                     // honey upkeep / min = population / 20
  nurseryGrowth: 6,                  // bees / min per Nursery level
};

export const RES_NAMES: Record<ResKey, string> = {
  nectar: 'Nectar', pollen: 'Pollen', honey: 'Honey', wax: 'Wax', royalJelly: 'Royal Jelly',
};

export const zeroCost = (): Cost => ({ honey: 0, pollen: 0, wax: 0, royalJelly: 0 });
export const defOf = (type: string): BuildingDef | undefined => DEFS.find(d => d.type === type);

export function costFor(def: BuildingDef, toLevel: number): Cost {
  const c = zeroCost();
  const k = Math.pow(COST_GROWTH, toLevel - 1);
  (Object.keys(def.base) as CostKey[]).forEach(key => { c[key] = Math.round((def.base[key] ?? 0) * k); });
  return c;
}

export function newColony(now: number, nextId: () => string): Colony {
  return {
    buildings: START_BUILDINGS.map(type => ({ id: nextId(), type, level: 1 })),
    res: { nectar: 100, pollen: 100, honey: 150, wax: 100, royalJelly: 0 },
    population: 40,
    updatedAt: now,
  };
}

export const levelOf = (c: Colony, type: string): number =>
  c.buildings.find(b => b.type === type)?.level ?? 0;

const mult = (type: string, level: number): number =>
  Math.pow(defOf(type)?.rateGrowth ?? 1, Math.max(0, level - 1));

export function capsOf(c: Colony): Res {
  const hs = levelOf(c, 'HoneyStorage');
  const silo = levelOf(c, 'PollenSilo');
  const rj = levelOf(c, 'RoyalJellySynthesizer');
  return {
    nectar: Number.MAX_SAFE_INTEGER,
    honey: 1000 + 750 * Math.max(0, hs - 1),
    wax: 500 + 400 * Math.max(0, hs - 1),
    pollen: 300 + 300 * silo,
    royalJelly: 50 + 50 * rj,
  };
}

export const maxPopulation = (c: Colony): number =>
  levelOf(c, 'QueenChamber') * 50 + levelOf(c, 'Nursery') * 10;

export const power = (c: Colony): number =>
  c.buildings.reduce((s, b) => s + b.level * 100, 0) + Math.floor(c.population) * 5;

/** Advance the simulation by dtSec (<= 60 recommended). Mutates c. */
export function step(c: Colony, dtSec: number): void {
  const f = dtSec / 60;
  const r = c.res;
  const caps = capsOf(c);
  const lvWorker = levelOf(c, 'WorkerQuarters');
  const lvRefine = levelOf(c, 'NectarRefinery');
  const lvWax = levelOf(c, 'WaxGlandery');
  const lvSilo = levelOf(c, 'PollenSilo');
  const lvRj = levelOf(c, 'RoyalJellySynthesizer');

  if (lvWorker > 0) r.nectar += RATES.nectarGather * mult('WorkerQuarters', lvWorker) * f;

  if (lvRefine > 0) {
    const room = Math.max(0, (caps.honey - r.honey) / RATES.refineOut);
    const used = Math.min(r.nectar, RATES.refineIn * mult('NectarRefinery', lvRefine) * f, room);
    r.nectar -= used; r.honey += used * RATES.refineOut;
  }
  if (lvWax > 0) {
    const room = Math.max(0, (caps.wax - r.wax) / RATES.waxOut);
    const used = Math.min(r.honey, RATES.waxIn * mult('WaxGlandery', lvWax) * f, room);
    r.honey -= used; r.wax += used * RATES.waxOut;
  }
  if (lvSilo > 0) r.pollen = Math.min(caps.pollen, r.pollen + RATES.pollenGather * mult('PollenSilo', lvSilo) * f);
  if (lvRj > 0) {
    const units = Math.min(
      RATES.rjUnits * mult('RoyalJellySynthesizer', lvRj) * f,
      r.honey / RATES.rjHoney, r.pollen / RATES.rjPollen, Math.max(0, caps.royalJelly - r.royalJelly));
    r.honey -= units * RATES.rjHoney; r.pollen -= units * RATES.rjPollen; r.royalJelly += units;
  }

  r.honey = Math.max(0, r.honey - (c.population / RATES.upkeepDiv) * f);
  const maxPop = maxPopulation(c);
  if (r.honey > 0 && c.population < maxPop) {
    c.population = Math.min(maxPop, c.population + RATES.nurseryGrowth * levelOf(c, 'Nursery') * f);
  }
}

/** Offline progress: simulate from updatedAt to now in 60s chunks (capped at 8h). */
export function advance(c: Colony, now: number): void {
  let remaining = Math.min(Math.max(0, (now - c.updatedAt) / 1000), OFFLINE_CAP_SEC);
  while (remaining > 0) {
    const dt = Math.min(60, remaining);
    step(c, dt);
    remaining -= dt;
  }
  c.updatedAt = now;
}

/** Net change per minute right now (used for the HUD "+x/m" labels). */
export function ratesPerMin(c: Colony): Res {
  const probe: Colony = JSON.parse(JSON.stringify(c));
  step(probe, 60);
  const out = {} as Res;
  (Object.keys(c.res) as ResKey[]).forEach(k => { out[k] = probe.res[k] - c.res[k]; });
  return out;
}

export function shortfall(c: Colony, cost: Cost): string {
  const lacking = (Object.keys(cost) as CostKey[]).filter(k => cost[k] > Math.floor(c.res[k]));
  return lacking.length ? 'Not enough ' + lacking.map(k => RES_NAMES[k]).join(' + ') : '';
}

export function pay(c: Colony, cost: Cost): void {
  (Object.keys(cost) as CostKey[]).forEach(k => { c.res[k] = Math.max(0, c.res[k] - cost[k]); });
}

const f1 = (n: number): string => (Math.round(n * 10) / 10).toString();

/** One-line description of what a building does at a level (shown in the UI). */
export function effectOf(type: string, level: number): string {
  const m = mult(type, level);
  switch (type) {
    case 'WorkerQuarters': return `Gathers ${f1(RATES.nectarGather * m)} nectar/min`;
    case 'NectarRefinery': return `Refines ${f1(RATES.refineIn * m)} nectar into ${f1(RATES.refineIn * m * RATES.refineOut)} honey/min`;
    case 'WaxGlandery':    return `Turns ${f1(RATES.waxIn * m)} honey into ${f1(RATES.waxIn * m * RATES.waxOut)} wax/min`;
    case 'PollenSilo':     return `Collects ${f1(RATES.pollenGather * m)} pollen/min, cap ${300 + 300 * level}`;
    case 'RoyalJellySynthesizer': return `Makes ${f1(RATES.rjUnits * m)} royal jelly/min from honey + pollen`;
    case 'HoneyStorage':   return `Honey cap ${1000 + 750 * (level - 1)}, wax cap ${500 + 400 * (level - 1)}`;
    case 'Nursery':        return `+${RATES.nurseryGrowth * level} bees/min, max population +${10 * level}`;
    case 'QueenChamber':   return `Max population +${50 * level}, unlocks new chambers`;
    case 'GuardPost':      return 'Trains guards (troops come in a later update)';
    default:               return '';
  }
}

export interface BuildCheck { ok: boolean; reason: string }

export function checkUpgrade(c: Colony, b: Building): BuildCheck {
  const def = defOf(b.type);
  if (!def) return { ok: false, reason: 'Unknown building' };
  if (b.level >= def.maxLevel) return { ok: false, reason: 'Max level' };
  const qc = levelOf(c, 'QueenChamber');
  if (b.type !== 'QueenChamber' && b.level >= qc) return { ok: false, reason: `Needs Queen Chamber Lv.${b.level + 1}` };
  const lack = shortfall(c, costFor(def, b.level + 1));
  return lack ? { ok: false, reason: lack } : { ok: true, reason: '' };
}

export function checkBuild(c: Colony, type: string): BuildCheck {
  const def = defOf(type);
  if (!def) return { ok: false, reason: 'Unknown building' };
  if (levelOf(c, type) > 0) return { ok: false, reason: 'Already built' };
  if (c.buildings.length >= MAX_SLOTS) return { ok: false, reason: 'Hive is full' };
  const qc = levelOf(c, 'QueenChamber');
  if (qc < def.unlockQueenLevel) return { ok: false, reason: `Needs Queen Chamber Lv.${def.unlockQueenLevel}` };
  const lack = shortfall(c, costFor(def, 1));
  return lack ? { ok: false, reason: lack } : { ok: true, reason: '' };
}
