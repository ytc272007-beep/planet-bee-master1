import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware, generateToken, validateUser, registerUser, getUserById } from './auth';
import { startRaid, resolveRaid, getRaidHistory } from './raid';
import coopRouter from './coop';
import leagueRouter from './league';
import economyRouter from './economy';
import battlepassRouter from './battlepass';
import seasonRouter from './season';
import eventsRouter from './events';
import questsRouter from './quests';
import cosmeticsRouter from './cosmetics';
import adsRouter from './ads';
import iapRouter from './iap';
import securityRouter from './security';

const app = express();
app.use(express.json());

app.post('/api/auth/login', (req: Request, res: Response) => {
  const { username, password } = req.body;

  if (!username || !password) {
    return res.status(400).json({ error: 'Username and password are required' });
  }

  const user = validateUser(username, password);
  if (!user) {
    return res.status(401).json({ error: 'Invalid credentials' });
  }

  const token = generateToken(user);
  return res.json({ token, user: { id: user.id, username: user.username } });
});

app.post('/api/auth/register', (req: Request, res: Response) => {
  const { username, password } = req.body;

  if (!username || !password) {
    return res.status(400).json({ error: 'Username and password are required' });
  }

  try {
    const user = registerUser(username, password);
    const token = generateToken(user);
    return res.status(201).json({ token, user: { id: user.id, username: user.username } });
  } catch (error) {
    return res.status(409).json({ error: (error as Error).message });
  }
});

app.get('/api/colony/state', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;
  const user = getUserById(userId);

  if (!user) {
    return res.status(404).json({ error: 'User not found' });
  }

  const colonyState = {
    userId: user.id,
    username: user.username,
    colony: {
      name: `${user.username}'s Colony`,
      population: 100,
      resources: {
        honey: 500,
        pollen: 300,
        wax: 100
      },
      buildings: [
        { type: 'queen_chamber', level: 1 },
        { type: 'nursery', level: 1 },
        { type: 'honey_storage', level: 1 }
      ],
      lastUpdated: new Date().toISOString()
    }
  };

  return res.json(colonyState);
});

app.get('/api/health', (_req: Request, res: Response) => {
  return res.json({ status: 'ok', timestamp: new Date().toISOString() });
});

// Raid endpoints
app.post('/api/raid/start', authMiddleware, (req: Request, res: Response) => {
  const { targetId, troops } = req.body;
  const attackerId = (req as any).user.userId;

  if (!targetId || !troops) {
    return res.status(400).json({ error: 'targetId and troops are required' });
  }

  // Fetch defender's troops (or use defaults if none exist)
  const defender = getUserById(targetId);
  if (!defender) {
    return res.status(404).json({ error: 'Defender not found' });
  }

  const defenderTroops = defender.troops ?? {
    worker: 5,
    stinger: 2,
    guard: 1,
    queenGuard: 0
  };

  const raid = startRaid(attackerId, targetId, troops, defenderTroops);
  if (!raid) {
    return res.status(400).json({ error: 'Already raiding this target' });
  }

  res.json({ raidId: raid.id, status: 'started' });
});

app.post('/api/raid/resolve', authMiddleware, (req: Request, res: Response) => {
  const { raidId } = req.body;

  if (!raidId) {
    return res.status(400).json({ error: 'raidId is required' });
  }

  const result = resolveRaid(raidId);
  if (!result) {
    return res.status(404).json({ error: 'Raid not found' });
  }

  res.json({ outcome: result.outcome, attackerCasualties: result.attackerCasualties, defenderCasualties: result.defenderCasualties });
});

app.get('/api/raid/history', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;
  const history = getRaidHistory(userId);
  res.json({ history });
});

// Co-op events endpoints
app.use('/api/coop', coopRouter);

// League rankings endpoints
app.use('/api/league', leagueRouter);

// Economy endpoints
app.use('/api/economy', economyRouter);

// Battle pass endpoints
app.use('/api/battlepass', battlepassRouter);

// Season endpoints
app.use('/api/season', seasonRouter);

// Seasonal events endpoints
app.use('/api/events', eventsRouter);

// Quests endpoints
app.use('/api/quests', questsRouter);

// Cosmetics endpoints
app.use('/api/cosmetics', cosmeticsRouter);

// F2P Monetization — Ads endpoints
app.use('/api/ads', adsRouter);

// F2P Monetization — IAP endpoints
app.use('/api/iap', iapRouter);

// Security & Hardening audit endpoints
app.use('/api/security', securityRouter);

app.use((err: Error, _req: Request, res: Response, _next: NextFunction) => {
  console.error(err.stack);
  return res.status(500).json({ error: 'Internal server error' });
});

const PORT = process.env.PORT || 3000;

if (require.main === module) {
  app.listen(PORT, () => {
    console.log(`Server running on port ${PORT}`);
  });
}

export { app };