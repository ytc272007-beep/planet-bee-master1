import express, { Request, Response } from 'express';
import { randomUUID } from 'crypto';
import { authMiddleware, getUserById } from './auth';
import * as M from './colonyModel';

const router = express.Router();
const colonies = new Map<string, M.Colony>();   // in-memory (replace with DB later)

function colonyFor(userId: string, now: number): M.Colony {
  let c = colonies.get(userId);
  if (!c) { c = M.newColony(now, () => randomUUID()); colonies.set(userId, c); }
  M.advance(c, now);
  return c;
}

const round = (r: M.Res): Record<M.ResKey, number> => ({
  nectar: Math.floor(r.nectar), pollen: Math.floor(r.pollen), honey: Math.floor(r.honey),
  wax: Math.floor(r.wax), royalJelly: Math.floor(r.royalJelly),
});

function view(userId: string, username: string, c: M.Colony, now: number) {
  const rates = M.ratesPerMin(c);
  const caps = M.capsOf(c);
  return {
    userId, username,
    colony: {
      name: `${username}'s Colony`,
      population: Math.floor(c.population),
      maxPopulation: M.maxPopulation(c),
      power: M.power(c),
      slots: M.MAX_SLOTS,
      serverTime: now,
      lastUpdated: new Date(now).toISOString(),
      resources: round(c.res),
      caps: { ...round(caps), nectar: 0 },   // 0 = no cap
      ratesPerMin: {
        nectar: Math.round(rates.nectar), pollen: Math.round(rates.pollen), honey: Math.round(rates.honey),
        wax: Math.round(rates.wax * 10) / 10, royalJelly: Math.round(rates.royalJelly * 10) / 10,
      },
      buildings: c.buildings.map(b => {
        const def = M.defOf(b.type)!;
        const chk = M.checkUpgrade(c, b);
        return {
          id: b.id, type: b.type, level: b.level, maxLevel: def.maxLevel,
          upgradeCost: b.level < def.maxLevel ? M.costFor(def, b.level + 1) : M.zeroCost(),
          canUpgrade: chk.ok, blockedReason: chk.reason,
          effect: M.effectOf(b.type, b.level),
          nextEffect: b.level < def.maxLevel ? M.effectOf(b.type, b.level + 1) : '',
        };
      }),
      buildOptions: M.DEFS.filter(d => M.levelOf(c, d.type) === 0).map(d => {
        const chk = M.checkBuild(c, d.type);
        return {
          type: d.type, cost: M.costFor(d, 1), unlockQueenLevel: d.unlockQueenLevel,
          canBuild: chk.ok, blockedReason: chk.reason, effect: M.effectOf(d.type, 1),
        };
      }),
    },
  };
}

function ctx(req: Request): { userId: string; username: string } | null {
  const userId = (req as any).user.userId as string;
  const user = getUserById(userId);
  return user ? { userId, username: user.username } : null;
}

router.get('/state', authMiddleware, (req: Request, res: Response) => {
  const u = ctx(req);
  if (!u) return res.status(404).json({ error: 'User not found' });
  const now = Date.now();
  return res.json(view(u.userId, u.username, colonyFor(u.userId, now), now));
});

router.post('/build', authMiddleware, (req: Request, res: Response) => {
  const u = ctx(req);
  if (!u) return res.status(404).json({ error: 'User not found' });
  const type = String(req.body?.type ?? '');
  const now = Date.now();
  const c = colonyFor(u.userId, now);
  const chk = M.checkBuild(c, type);
  if (!chk.ok) return res.status(400).json({ error: chk.reason });
  M.pay(c, M.costFor(M.defOf(type)!, 1));
  c.buildings.push({ id: randomUUID(), type, level: 1 });
  return res.json(view(u.userId, u.username, c, now));
});

router.post('/upgrade', authMiddleware, (req: Request, res: Response) => {
  const u = ctx(req);
  if (!u) return res.status(404).json({ error: 'User not found' });
  const id = String(req.body?.id ?? '');
  const now = Date.now();
  const c = colonyFor(u.userId, now);
  const b = c.buildings.find(x => x.id === id);
  if (!b) return res.status(404).json({ error: 'Building not found' });
  const chk = M.checkUpgrade(c, b);
  if (!chk.ok) return res.status(400).json({ error: chk.reason });
  M.pay(c, M.costFor(M.defOf(b.type)!, b.level + 1));
  b.level += 1;
  return res.json(view(u.userId, u.username, c, now));
});

export default router;
