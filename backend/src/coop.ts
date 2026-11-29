import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware } from './auth';
import { getUserById } from './auth';

const router = express.Router();

// Co-op event types
export type CoopEventType = 'honey_harvest' | 'pollen_gathering' | 'defense_wave' | 'queen_protection' | 'resource_sharing';

export interface CoopEvent {
  id: string;
  type: CoopEventType;
  title: string;
  description: string;
  reward: {
    honey: number;
    pollen: number;
    wax: number;
    experience: number;
  };
  durationMinutes: number;
  maxParticipants: number;
  currentParticipants: number;
  isActive: boolean;
  startedAt?: string;
  endedAt?: string;
  lastUpdated?: string;
}

export interface CoopEventJoinRequest {
  eventId: string;
}

// In-memory co-op event storage (replace with DB in production)
const coopEvents: Map<string, CoopEvent> = new Map();

// Initialize some default co-op events
function initDefaultEvents() {
  const defaultEvents: CoopEvent[] = [
    {
      id: 'honey_harvest_001',
      type: 'honey_harvest',
      title: 'Honey Harvest',
      description: 'Work together to gather honey from nearby flowers. Boosted by guard units.',
      reward: { honey: 100, pollen: 20, wax: 10, experience: 50 },
      durationMinutes: 30,
      maxParticipants: 4,
      currentParticipants: 0,
      isActive: true,
    },
    {
      id: 'pollen_gathering_001',
      type: 'pollen_gathering',
      title: 'Pollen Gathering',
      description: 'Collect pollen from blooming crops. Requires worker units.',
      reward: { honey: 30, pollen: 150, wax: 20, experience: 40 },
      durationMinutes: 25,
      maxParticipants: 4,
      currentParticipants: 0,
      isActive: true,
    },
    {
      id: 'defense_wave_001',
      type: 'defense_wave',
      title: 'Defense Wave',
      description: 'Protect the colony from a wild bear attack. All hands on deck!',
      reward: { honey: 50, pollen: 30, wax: 15, experience: 75 },
      durationMinutes: 20,
      maxParticipants: 4,
      currentParticipants: 0,
      isActive: true,
    },
    {
      id: 'queen_protection_001',
      type: 'queen_protection',
      title: 'Queen Protection',
      description: 'Defend the queen chamber from intruders. Critical for colony survival.',
      reward: { honey: 75, pollen: 40, wax: 25, experience: 100 },
      durationMinutes: 35,
      maxParticipants: 4,
      currentParticipants: 0,
      isActive: true,
    },
    {
      id: 'resource_sharing_001',
      type: 'resource_sharing',
      title: 'Resource Sharing',
      description: 'Share resources with allies and gain bonus rewards for cooperation.',
      reward: { honey: 60, pollen: 35, wax: 20, experience: 60 },
      durationMinutes: 40,
      maxParticipants: 4,
      currentParticipants: 0,
      isActive: true,
    },
  ];

  defaultEvents.forEach(event => {
    coopEvents.set(event.id, event);
  });
}

initDefaultEvents();

// GET /api/coop/events - List all co-op events
router.get('/events', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;
  const events = Array.from(coopEvents.values()).map(event => ({
    ...event,
    participantCount: event.currentParticipants,
  }));
  res.json({ events });
});

// POST /api/coop/events/join - Join a co-op event
router.post('/events/join', authMiddleware, (req: Request, res: Response) => {
  const { eventId } = req.body;
  const userId = (req as any).user.userId;

  if (!eventId) {
    return res.status(400).json({ error: 'eventId is required' });
  }

  const event = coopEvents.get(eventId);
  if (!event) {
    return res.status(404).json({ error: 'Co-op event not found' });
  }

  if (!event.isActive) {
    return res.status(400).json({ error: 'Co-op event is not active' });
  }

  if (event.currentParticipants >= event.maxParticipants) {
    return res.status(400).json({ error: 'Co-op event is full' });
  }

  event.currentParticipants++;
  event.lastUpdated = new Date().toISOString();

  res.json({
    success: true,
    event: {
      ...event,
      participantCount: event.currentParticipants,
    },
    message: 'Joined co-op event successfully',
  });
});

// POST /api/coop/events/leave - Leave a co-op event
router.post('/events/leave', authMiddleware, (req: Request, res: Response) => {
  const { eventId } = req.body;
  const userId = (req as any).user.userId;

  if (!eventId) {
    return res.status(400).json({ error: 'eventId is required' });
  }

  const event = coopEvents.get(eventId);
  if (!event) {
    return res.status(404).json({ error: 'Co-op event not found' });
  }

  if (event.currentParticipants > 0) {
    event.currentParticipants--;
  }

  event.lastUpdated = new Date().toISOString();

  res.json({
    success: true,
    event: {
      ...event,
      participantCount: event.currentParticipants,
    },
    message: 'Left co-op event successfully',
  });
});

// GET /api/coop/events/:id - Get specific co-op event
router.get('/events/:id', authMiddleware, (req: Request, res: Response) => {
  const { id } = req.params;
  const event = coopEvents.get(id);

  if (!event) {
    return res.status(404).json({ error: 'Co-op event not found' });
  }

  res.json({ event });
});

export default router;