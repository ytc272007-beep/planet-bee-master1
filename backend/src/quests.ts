import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware } from './auth';
import { getUserById } from './auth';

const router = express.Router();

// Quest types
export type QuestType = 'daily' | 'weekly' | 'seasonal';

export interface QuestObjective {
  id: string;
  description: string;
  target: number;
  current: number;
  completed: boolean;
}

export interface QuestReward {
  honey: number;
  pollen: number;
  wax: number;
  experience: number;
  cosmeticId?: string;
}

export interface Quest {
  questId: string;
  type: QuestType;
  title: string;
  description: string;
  objectives: QuestObjective[];
  reward: QuestReward;
  isClaimed: boolean;
  expiresAt?: string;
  progress: number; // 0-100
}

// In-memory quest storage (replace with DB in production)
const dailyQuests: Map<string, Quest> = new Map();
const weeklyQuests: Map<string, Quest> = new Map();

// Initialize default quests
function initDefaultQuests() {
  // Daily quests
  const dailyQuestsData: Quest[] = [
    {
      questId: 'daily_collect_honey',
      type: 'daily',
      title: 'Collect Honey',
      description: 'Collect 50 honey from your colony.',
      objectives: [
        { id: 'objective_1', description: 'Collect 50 honey', target: 50, current: 0, completed: false },
      ],
      reward: { honey: 100, pollen: 25, wax: 10, experience: 50 },
      isClaimed: false,
      progress: 0,
    },
    {
      questId: 'daily_build_upgrade',
      type: 'daily',
      title: 'Building Upgrade',
      description: 'Upgrade 1 building in your colony.',
      objectives: [
        { id: 'objective_1', description: 'Upgrade 1 building', target: 1, current: 0, completed: false },
      ],
      reward: { honey: 50, pollen: 10, wax: 20, experience: 30 },
      isClaimed: false,
      progress: 0,
    },
    {
      questId: 'daily_raid_complete',
      type: 'daily',
      title: 'Raid Complete',
      description: 'Complete 1 raid (PvE or PvP).',
      objectives: [
        { id: 'objective_1', description: 'Complete 1 raid', target: 1, current: 0, completed: false },
      ],
      reward: { honey: 200, pollen: 100, wax: 50, experience: 100 },
      isClaimed: false,
      progress: 0,
    },
  ];

  dailyQuestsData.forEach(quest => {
    dailyQuests.set(quest.questId, quest);
  });

  // Weekly quests
  const weeklyQuestsData: Quest[] = [
    {
      questId: 'weekly_wins',
      type: 'weekly',
      title: 'Weekly Wins',
      description: 'Win 5 raids this week.',
      objectives: [
        { id: 'objective_1', description: 'Win 5 raids', target: 5, current: 0, completed: false },
      ],
      reward: { honey: 500, pollen: 250, wax: 100, experience: 200 },
      isClaimed: false,
      progress: 0,
    },
    {
      questId: 'weekly_coop',
      type: 'weekly',
      title: 'Co-op Participation',
      description: 'Participate in 3 co-op events this week.',
      objectives: [
        { id: 'objective_1', description: 'Participate in 3 co-op events', target: 3, current: 0, completed: false },
      ],
      reward: { honey: 300, pollen: 150, wax: 75, experience: 150 },
      isClaimed: false,
      progress: 0,
    },
    {
      questId: 'weekly_resource_gather',
      type: 'weekly',
      title: 'Resource Gathering',
      description: 'Collect 2000 total resources this week.',
      objectives: [
        { id: 'objective_1', description: 'Collect 2000 resources', target: 2000, current: 0, completed: false },
      ],
      reward: { honey: 400, pollen: 200, wax: 150, experience: 180 },
      isClaimed: false,
      progress: 0,
    },
  ];

  weeklyQuestsData.forEach(quest => {
    weeklyQuests.set(quest.questId, quest);
  });
}

initDefaultQuests();

// GET /api/quests/daily - Get daily quests
router.get('/daily', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;

  const dailyQuestsArray = Array.from(dailyQuests.values());

  res.json({ quests: dailyQuestsArray });
});

// GET /api/quests/weekly - Get weekly quests
router.get('/weekly', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;

  const weeklyQuestsArray = Array.from(weeklyQuests.values());

  res.json({ quests: weeklyQuestsArray });
});

// GET /api/quests/:type/:questId - Get specific quest
router.get('/:type/:questId', authMiddleware, (req: Request, res: Response) => {
  const { type, questId } = req.params;
  const userId = (req as any).user.userId;

  let quests: Map<string, Quest>;

  if (type === 'daily') {
    quests = dailyQuests;
  } else if (type === 'weekly') {
    quests = weeklyQuests;
  } else {
    return res.status(400).json({ error: 'Invalid quest type' });
  }

  const quest = quests.get(questId);

  if (!quest) {
    return res.status(404).json({ error: 'Quest not found' });
  }

  res.json({ quest });
});

// POST /api/quests/:type/:questId/claim - Claim quest reward
router.post('/:type/:questId/claim', authMiddleware, (req: Request, res: Response) => {
  const { type, questId } = req.params;
  const userId = (req as any).user.userId;

  let quests: Map<string, Quest>;

  if (type === 'daily') {
    quests = dailyQuests;
  } else if (type === 'weekly') {
    quests = weeklyQuests;
  } else {
    return res.status(400).json({ error: 'Invalid quest type' });
  }

  const quest = quests.get(questId);

  if (!quest) {
    return res.status(404).json({ error: 'Quest not found' });
  }

  if (quest.isClaimed) {
    return res.status(400).json({ error: 'Quest already claimed' });
  }

  // Check if objectives are completed
  const allCompleted = quest.objectives.every(o => o.completed);

  if (!allCompleted) {
    return res.status(400).json({ error: 'Not all objectives completed' });
  }

  quest.isClaimed = true;

  res.json({
    success: true,
    quest,
    reward: quest.reward,
    message: 'Quest reward claimed successfully',
  });
});

// POST /api/quests/:type/:questId/progress - Update quest progress
router.post('/:type/:questId/progress', authMiddleware, (req: Request, res: Response) => {
  const { type, questId } = req.params;
  const { progress } = req.body;
  const userId = (req as any).user.userId;

  let quests: Map<string, Quest>;

  if (type === 'daily') {
    quests = dailyQuests;
  } else if (type === 'weekly') {
    quests = weeklyQuests;
  } else {
    return res.status(400).json({ error: 'Invalid quest type' });
  }

  const quest = quests.get(questId);

  if (!quest) {
    return res.status(404).json({ error: 'Quest not found' });
  }

  quest.progress = progress;

  // Mark objectives as completed based on progress
  if (progress >= 100) {
    quest.objectives.forEach(obj => {
      if (obj.current >= obj.target) {
        obj.completed = true;
      }
    });
  }

  res.json({
    success: true,
    quest,
    message: 'Quest progress updated',
  });
});

export default router;