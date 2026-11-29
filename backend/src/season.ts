import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware } from './auth';
import { getUserById } from './auth';

const router = express.Router();

// Season states
export type SeasonState = 'active' | 'upcoming' | 'completed' | ' paused';

export interface SeasonInfo {
  seasonId: string;
  name: string;
  description: string;
  startDate: string;
  endDate: string;
  currentTier: number;
  tierProgress: number; // 0-100
  rewards: SeasonReward[];
  isPremium: boolean;
}

export interface SeasonReward {
  tier: number;
  reward: {
    honey: number;
    pollen: number;
    wax: number;
    experience: number;
    cosmeticId?: string;
    battlePassToken?: boolean;
  };
  isClaimed: boolean;
}

// Current active seasons (replace with DB in production)
const seasons: Map<string, SeasonInfo> = new Map();

function initDefaultSeasons() {
  const currentSeason: SeasonInfo = {
    seasonId: 'season_summer_2026',
    name: 'Summer Honey Harvest',
    description: 'A season of abundance and gathering. Collect resources to earn exclusive rewards.',
    startDate: new Date(Date.now() - 30 * 24 * 60 * 60 * 1000).toISOString(), // 30 days ago
    endDate: new Date(Date.now() + 61 * 24 * 60 * 60 * 1000).toISOString(), // 61 days from now (~2 months)
    currentTier: 1,
    tierProgress: 0,
    rewards: [
      { tier: 1, reward: { honey: 100, pollen: 50, wax: 25, experience: 50 }, isClaimed: false },
      { tier: 2, reward: { honey: 150, pollen: 75, wax: 35, experience: 75 }, isClaimed: false },
      { tier: 3, reward: { honey: 200, pollen: 100, wax: 50, experience: 100, cosmeticId: 'summer_badge' }, isClaimed: false },
      { tier: 4, reward: { honey: 250, pollen: 125, wax: 60, experience: 125 }, isClaimed: false },
      { tier: 5, reward: { honey: 300, pollen: 150, wax: 75, experience: 150, cosmeticId: 'queen_insignia' }, isClaimed: false },
    ],
    isPremium: false,
  };

  seasons.set(currentSeason.seasonId, currentSeason);
}

initDefaultSeasons();

// GET /api/season/info - Get current season info
router.get('/info', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;
  const season = Array.from(seasons.values())[0];

  if (!season) {
    return res.status(404).json({ error: 'No seasons found' });
  }

  res.json({ season });
});

// GET /api/season/progress - Get season progress
router.get('/progress', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;
  const season = Array.from(seasons.values())[0];

  if (!season) {
    return res.status(404).json({ error: 'No seasons found' });
  }

  res.json({ season });
});

// POST /api/season/progress - Update season progress
router.post('/progress', authMiddleware, (req: Request, res: Response) => {
  const { tierProgress } = req.body;
  const userId = (req as any).user.userId;

  // In a full implementation, this would update the user's season progress
  // For now, just acknowledge
  res.json({ success: true, tierProgress });
});

// POST /api/season/reward/claim - Claim a season reward
router.post('/reward/claim', authMiddleware, (req: Request, res: Response) => {
  const { tier } = req.body;
  const userId = (req as any).user.userId;

  if (!tier) {
    return res.status(400).json({ error: 'tier is required' });
  }

  const season = Array.from(seasons.values())[0];

  if (!season) {
    return res.status(404).json({ error: 'No seasons found' });
  }

  const reward = season.rewards.find(r => r.tier === tier);

  if (!reward) {
    return res.status(404).json({ error: 'Reward not found' });
  }

  if (reward.isClaimed) {
    return res.status(400).json({ error: 'Reward already claimed' });
  }

  reward.isClaimed = true;

  res.json({
    success: true,
    reward,
    message: 'Reward claimed successfully',
  });
});

export default router;