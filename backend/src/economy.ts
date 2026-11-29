import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware } from './auth';
import { getUserById } from './auth';

const router = express.Router();

// Resource types
export type ResourceType = 'honey' | 'pollen' | 'wax' | 'nectar' | 'royal_jelly';

// Resource data structure
export interface ResourceData {
  honey: number;
  pollen: number;
  wax: number;
  nectar: number;
  royalJelly: number;
}

// Colony resources data
export interface ColonyResources {
  honey: number;
  pollen: number;
  wax: number;
  lastUpdated: string;
}

// Player progression data
export interface PlayerProgress {
  userId: string;
  username: string;
  level: number;
  experience: number;
  experienceToNextLevel: number;
  totalGamesPlayed: number;
  totalGamesWon: number;
  totalCoopEventsParticipated: number;
  totalLeaguesJoined: number;
  honey?: number;
  pollen?: number;
  wax?: number;
  lastUpdated?: string;
}

// Economy actions
export interface EconomyAction {
  type: 'resource_gain' | 'resource_spend' | 'experience_gain' | 'level_up';
  resourceType?: ResourceType;
  amount: number;
  timestamp: string;
}

// Economy storage and helpers
export const playerProgress: Map<string, PlayerProgress> = new Map();

// Grant experience to a player
export function grantExperience(userId: string, amount: number): PlayerProgress | null {
  const progress = playerProgress.get(userId);
  if (!progress) return null;

  progress.experience += amount;

  // Check for level up
  const levelUpThreshold = progress.level * 100;
  if (progress.experience >= levelUpThreshold) {
    progress.level++;
    progress.experience -= levelUpThreshold;
    progress.experienceToNextLevel = progress.level * 100;
  }

  return progress;
}

// Update resources for a player
export function updateResources(userId: string, honey?: number, pollen?: number, wax?: number): PlayerProgress | null {
  const progress = playerProgress.get(userId);
  if (!progress) return null;

  if (honey !== undefined) (progress as any).honey = honey;
  if (pollen !== undefined) (progress as any).pollen = pollen;
  if (wax !== undefined) (progress as any).wax = wax;

  return progress;
}

// In-memory economy storage (replace with DB in production)
// const playerProgress: Map<string, PlayerProgress> = new Map();

// Initialize some default progression data
function initDefaultProgress() {
  // Create sample players
  const sampleUsers = ['player1', 'player2', 'player3', 'player4', 'player5'];

  sampleUsers.forEach(username => {
    const progress: PlayerProgress = {
      userId: username,
      username,
      level: 1,
      experience: 0,
      experienceToNextLevel: 100,
      totalGamesPlayed: 0,
      totalGamesWon: 0,
      totalCoopEventsParticipated: 0,
      totalLeaguesJoined: 0,
    };
    playerProgress.set(username, progress);
  });
}

initDefaultProgress();

// GET /api/economy/state - Get player's economy state
router.get('/state', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;
  const progress = playerProgress.get(userId);

  if (!progress) {
    return res.status(404).json({ error: 'Player progress not found' });
  }

  res.json({ progress });
});

// POST /api/economy/resources - Update player resources
router.post('/resources', authMiddleware, (req: Request, res: Response) => {
  const { honey, pollen, wax } = req.body;
  const userId = (req as any).user.userId;
  const progress = playerProgress.get(userId);

  if (!progress) {
    return res.status(404).json({ error: 'Player progress not found' });
  }

  if (honey !== undefined) progress.honey = honey;
  if (pollen !== undefined) progress.pollen = pollen;
  if (wax !== undefined) progress.wax = wax;

  progress.lastUpdated = new Date().toISOString();

  res.json({ progress });
});

// POST /api/economy/experience - Grant experience to player
router.post('/experience', authMiddleware, (req: Request, res: Response) => {
  const { amount } = req.body;
  const userId = (req as any).user.userId;
  const progress = playerProgress.get(userId);

  if (!progress) {
    return res.status(404).json({ error: 'Player progress not found' });
  }

  if (amount <= 0) {
    return res.status(400).json({ error: 'Experience amount must be positive' });
  }

  progress.experience += amount;

  // Check for level up
  const levelUpThreshold = progress.level * 100;
  if (progress.experience >= levelUpThreshold) {
    progress.level++;
    progress.experience -= levelUpThreshold;
    progress.experienceToNextLevel = progress.level * 100;

    res.json({
      success: true,
      progress,
      leveledUp: true,
      newLevel: progress.level,
    });
  } else {
    res.json({
      success: true,
      progress,
      leveledUp: false,
    });
  }
});

// GET /api/economy/leaderboard - Get experience leaderboard
router.get('/leaderboard', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;

  const leaderboard = Array.from(playerProgress.values())
    .sort((a, b) => b.experience - a.experience)
    .slice(0, 10)
    .map(progress => ({
      username: progress.username,
      level: progress.level,
      experience: progress.experience,
    }));

  res.json({ leaderboard });
});

export default router;