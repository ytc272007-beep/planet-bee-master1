import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware } from './auth';
import { getUserById } from './auth';

const router = express.Router();

// Battle pass tiers and levels
export type BattlePassTier = 'Free' | 'Premium';

export interface BattlePassTierData {
  tier: number;
  title: string;
  description: string;
  reward: {
    honey: number;
    pollen: number;
    wax: number;
    experience: number;
    cosmeticId?: string;
  };
  isUnlocked: boolean;
}

export interface BattlePassProgress {
  userId: string;
  username: string;
  tier: BattlePassTier;
  currentTier: number;
  currentTierProgress: number; // progress within current tier (0-100)
  totalTierProgress: number; // total progress across all tiers
  completedTiers: number[];
  rewardsClaimed: Set<string>;
  isPremium: boolean;
  seasonStartDate: string;
  seasonEndDate: string;
}

export interface BattlePassClaimRequest {
  tier: number;
  rewardIndex: number;
}

// In-memory battle pass storage (replace with DB in production)
const battlePassProgress: Map<string, BattlePassProgress> = new Map();

// Initialize default battle pass progress
function initDefaultBattlePass() {
  const sampleUsers = ['player1', 'player2', 'player3'];

  sampleUsers.forEach(username => {
    const progress: BattlePassProgress = {
      userId: username,
      username,
      tier: 'Free',
      currentTier: 1,
      currentTierProgress: 0,
      totalTierProgress: 0,
      completedTiers: [],
      rewardsClaimed: new Set(),
      isPremium: false,
      seasonStartDate: new Date(Date.now() - 7 * 24 * 60 * 60 * 1000).toISOString(), // 7 days ago
      seasonEndDate: new Date(Date.now() + 91 * 24 * 60 * 60 * 1000).toISOString(), // 13 weeks from now
    };
    battlePassProgress.set(username, progress);
  });
}

initDefaultBattlePass();

// GET /api/battlepass/progress - Get battle pass progress
router.get('/progress', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;
  const progress = battlePassProgress.get(userId);

  if (!progress) {
    return res.status(404).json({ error: 'Battle pass progress not found' });
  }

  res.json({ progress });
});

// GET /api/battlepass/tiers - Get all battle pass tiers
router.get('/tiers', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;
  const progress = battlePassProgress.get(userId);

  if (!progress) {
    return res.status(404).json({ error: 'Battle pass progress not found' });
  }

  // Generate tier data based on progress
  const totalTiers = 13; // 13-week battle pass
  const tiers: BattlePassTierData[] = [];

  for (let i = 1; i <= totalTiers; i++) {
    const isCompleted = progress.completedTiers.includes(i - 1);
    const isCurrent = progress.currentTier === i;
    const isUnlocked = i <= progress.currentTier || isCompleted;

    // Determine reward based on tier
    let reward: any = null;
    if (isUnlocked) {
      const tierIndex = (i - 1) % 5; // cycle through reward types
      const rewardTypes = [
        { honey: 50, pollen: 10, wax: 5, experience: 25 },
        { honey: 20, pollen: 80, wax: 15, experience: 20 },
        { honey: 30, pollen: 20, wax: 10, experience: 30, cosmeticId: 'hive_badge_01' },
        { honey: 10, pollen: 30, wax: 5, experience: 15 },
        { honey: 40, pollen: 15, wax: 8, experience: 35 },
      ];
      reward = rewardTypes[tierIndex];
    }

    tiers.push({
      tier: i,
      title: `Tier ${i}`,
      description: `Complete tasks and earn rewards`,
      reward,
      isUnlocked,
    });
  }

  res.json({ tiers });
});

// POST /api/battlepass/claim - Claim a reward
router.post('/claim', authMiddleware, (req: Request, res: Response) => {
  const { tier, rewardIndex } = req.body;
  const userId = (req as any).user.userId;
  const progress = battlePassProgress.get(userId);

  if (!progress) {
    return res.status(404).json({ error: 'Battle pass progress not found' });
  }

  if (!tier || tier < 1 || tier > 13) {
    return res.status(400).json({ error: 'Invalid tier number' });
  }

  if (rewardIndex === undefined || rewardIndex < 0) {
    return res.status(400).json({ error: 'Invalid reward index' });
  }

  // Check if tier is completed
  const tierIndex = tier - 1; // 0-based
  if (!progress.completedTiers.includes(tierIndex)) {
    return res.status(400).json({ error: 'Tier not completed yet' });
  }

  // Check if reward already claimed
  const claimKey = `tier${tier}_reward${rewardIndex}`;
  if (progress.rewardsClaimed.has(claimKey)) {
    return res.status(400).json({ error: 'Reward already claimed' });
  }

  // Mark reward as claimed
  progress.rewardsClaimed.add(claimKey);

  // Update tier progress
  if (!progress.completedTiers.includes(tierIndex)) {
    progress.completedTiers.push(tierIndex);
  }

  progress.currentTierProgress = progress.completedTiers.length * 100; // 100 per tier

  res.json({
    success: true,
    progress,
    rewardClaimed: {
      tier,
      rewardIndex,
    },
  });
});

// POST /api/battlepass/upgrade - Upgrade to premium
router.post('/upgrade', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;
  const progress = battlePassProgress.get(userId);

  if (!progress) {
    return res.status(404).json({ error: 'Battle pass progress not found' });
  }

  progress.tier = 'Premium';
  progress.isPremium = true;

  res.json({
    success: true,
    progress,
    message: 'Upgraded to Premium Battle Pass',
  });
});

export default router;