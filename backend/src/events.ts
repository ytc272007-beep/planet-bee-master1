import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware } from './auth';
import { getUserById } from './auth';

const router = express.Router();

// Seasonal event types
export type SeasonalEventType = 'honey_harvest' | 'pollen_gathering' | 'defense_wave' | 'queen_protection' | 'resource_sharing' | 'winter_preparation' | 'spring_blossom' | 'summer_festival';

// Seasonal event data structure
export interface SeasonalEvent {
  eventId: string;
  type: SeasonalEventType;
  title: string;
  description: string;
  startDate: string;
  endDate: string;
  durationHours: number;
  objectives: SeasonalEventObjective[];
  rewards: SeasonalEventReward;
  isActive: boolean;
  participants: number;
  maxParticipants: number;
}

export interface SeasonalEventObjective {
  id: string;
  description: string;
  target: number;
  current: number;
  completed: boolean;
}

export interface SeasonalEventReward {
  honey: number;
  pollen: number;
  wax: number;
  experience: number;
  cosmeticId?: string;
}

// In-memory seasonal event storage (replace with DB in production)
const seasonalEvents: Map<string, SeasonalEvent> = new Map();

// Initialize default seasonal events
function initDefaultSeasonalEvents() {
  const defaultEvents: SeasonalEvent[] = [
    {
      eventId: 'event_honey_harvest',
      type: 'honey_harvest',
      title: 'Honey Harvest',
      description: 'Collect honey from your colony to contribute to the seasonal harvest.',
      startDate: new Date(Date.now() - 24 * 60 * 60 * 1000).toISOString(),
      endDate: new Date(Date.now() + 168 * 60 * 60 * 1000).toISOString(), // 7 days from now
      durationHours: 168, // 7 days
      objectives: [
        { id: 'objective_1', description: 'Collect 100 honey', target: 100, current: 0, completed: false },
        { id: 'objective_2', description: 'Upgrade 2 buildings', target: 2, current: 0, completed: false },
      ],
      rewards: { honey: 500, pollen: 200, wax: 100, experience: 500, cosmeticId: 'harvest_badge' },
      isActive: true,
      participants: 12,
      maxParticipants: 50,
    },
    {
      eventId: 'event_pollen_gathering',
      type: 'pollen_gathering',
      title: 'Pollen Gathering',
      description: 'Gather pollen from flowers to support colony reproduction.',
      startDate: new Date(Date.now() - 24 * 60 * 60 * 1000).toISOString(),
      endDate: new Date(Date.now() + 168 * 60 * 60 * 1000).toISOString(),
      durationHours: 168,
      objectives: [
        { id: 'objective_1', description: 'Collect 50 pollen', target: 50, current: 0, completed: false },
        { id: 'objective_2', description: 'Visit 10 flowers', target: 10, current: 0, completed: false },
      ],
      rewards: { honey: 100, pollen: 300, wax: 50, experience: 300 },
      isActive: true,
      participants: 8,
      maxParticipants: 30,
    },
    {
      eventId: 'event_defense_wave',
      type: 'defense_wave',
      title: 'Defense Wave',
      description: 'Defend the colony from incoming wasp attacks.',
      startDate: new Date(Date.now() - 24 * 60 * 60 * 1000).toISOString(),
      endDate: new Date(Date.now() + 168 * 60 * 60 * 1000).toISOString(),
      durationHours: 168,
      objectives: [
        { id: 'objective_1', description: 'Defeat 5 wasp waves', target: 5, current: 0, completed: false },
        { id: 'objective_2', description: 'Lose fewer than 10 workers', target: 10, current: 0, completed: false },
      ],
      rewards: { honey: 200, pollen: 100, wax: 250, experience: 800 },
      isActive: true,
      participants: 6,
      maxParticipants: 20,
    },
  ];

  defaultEvents.forEach(event => {
    seasonalEvents.set(event.eventId, event);
  });
}

initDefaultSeasonalEvents();

// GET /api/events/active - Get active seasonal events
router.get('/active', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;

  const activeEvents = Array.from(seasonalEvents.values()).filter(event => event.isActive);

  res.json({ events: activeEvents });
});

// GET /api/events/:eventId - Get event details
router.get('/:eventId', authMiddleware, (req: Request, res: Response) => {
  const { eventId } = req.params;
  const userId = (req as any).user.userId;

  const event = seasonalEvents.get(eventId);

  if (!event) {
    return res.status(404).json({ error: 'Event not found' });
  }

  res.json({ event });
});

// POST /api/events/:eventId/join - Join an event
router.post('/:eventId/join', authMiddleware, (req: Request, res: Response) => {
  const { eventId } = req.params;
  const userId = (req as any).user.userId;

  const event = seasonalEvents.get(eventId);

  if (!event) {
    return res.status(404).json({ error: 'Event not found' });
  }

  if (!event.isActive) {
    return res.status(400).json({ error: 'Event is not active' });
  }

  if (event.participants >= event.maxParticipants) {
    return res.status(400).json({ error: 'Event is at maximum capacity' });
  }

  event.participants++;

  res.json({
    success: true,
    event,
    message: 'Joined event successfully',
  });
});

// POST /api/events/:eventId/leave - Leave an event
router.post('/:eventId/leave', authMiddleware, (req: Request, res: Response) => {
  const { eventId } = req.params;
  const userId = (req as any).user.userId;

  const event = seasonalEvents.get(eventId);

  if (!event) {
    return res.status(404).json({ error: 'Event not found' });
  }

  if (event.participants > 0) {
    event.participants--;
  }

  res.json({
    success: true,
    event,
    message: 'Left event successfully',
  });
});

// POST /api/events/:eventId/objective/complete - Complete an objective
router.post('/:eventId/objective/complete', authMiddleware, (req: Request, res: Response) => {
  const { eventId, objectiveId } = req.params;
  const userId = (req as any).user.userId;

  const event = seasonalEvents.get(eventId);

  if (!event) {
    return res.status(404).json({ error: 'Event not found' });
  }

  const objective = event.objectives.find(o => o.id === objectiveId);

  if (!objective) {
    return res.status(404).json({ error: 'Objective not found' });
  }

  if (objective.completed) {
    return res.status(400).json({ error: 'Objective already completed' });
  }

  objective.current++;

  if (objective.current >= objective.target) {
    objective.completed = true;
  }

  res.json({
    success: true,
    event,
    objective,
    message: 'Objective progress updated',
  });
});

export default router;