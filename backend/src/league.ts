import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware } from './auth';
import { getUserById } from './auth';

const router = express.Router();

// League rank tiers
export type LeagueTier = 'Bronze' | 'Silver' | 'Gold' | 'Platinum' | 'Diamond' | 'Champion';

// League participant data
export interface LeagueParticipant {
  userId: string;
  username: string;
  trophies: number;
  rank: LeagueTier;
  gamesPlayed: number;
  gamesWon: number;
  leagueChangeCooldown?: Date;
}

export interface LeagueRanking {
  leagueId: string;
  name: string;
  description: string;
  tierRequirements: Record<LeagueTier, number>;
  participants: LeagueParticipant[];
  lastUpdated: string;
}

// In-memory league storage (replace with DB in production)
const leagues: Map<string, LeagueRanking> = new Map();

// Initialize default leagues
function initDefaultLeagues() {
  const defaultLeagues: LeagueRanking[] = [
    {
      leagueId: 'league_bronze',
      name: 'Bronze League',
      description: 'Starting tier for new players',
      tierRequirements: {
        Bronze: 0,
        Silver: 1000,
        Gold: 3000,
        Platinum: 8000,
        Diamond: 15000,
        Champion: 30000,
      },
      participants: [],
      lastUpdated: new Date().toISOString(),
    },
    {
      leagueId: 'league_silver',
      name: 'Silver League',
      description: 'Mid-tier competition for developing players',
      tierRequirements: {
        Bronze: 0,
        Silver: 1000,
        Gold: 3000,
        Platinum: 8000,
        Diamond: 15000,
        Champion: 30000,
      },
      participants: [],
      lastUpdated: new Date().toISOString(),
    },
    {
      leagueId: 'league_gold',
      name: 'Gold League',
      description: 'High-level competition for skilled players',
      tierRequirements: {
        Bronze: 0,
        Silver: 1000,
        Gold: 3000,
        Platinum: 8000,
        Diamond: 15000,
        Champion: 30000,
      },
      participants: [],
      lastUpdated: new Date().toISOString(),
    },
  ];

  defaultLeagues.forEach(league => {
    leagues.set(league.leagueId, league);
  });
}

initDefaultLeagues();

// GET /api/league/rankings - Get all league rankings
router.get('/rankings', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;
  const rankings = Array.from(leagues.values()).map(ranking => ({
    ...ranking,
    participantCount: ranking.participants.length,
  }));
  res.json({ rankings });
});

// POST /api/league/rankings/join - Join a league
router.post('/rankings/join', authMiddleware, (req: Request, res: Response) => {
  const { leagueId } = req.body;
  const userId = (req as any).user.userId;
  const user = getUserById(userId);

  if (!leagueId) {
    return res.status(400).json({ error: 'leagueId is required' });
  }

  const league = leagues.get(leagueId);
  if (!league) {
    return res.status(404).json({ error: 'League not found' });
  }

  // Check if user already in a league
  const existingParticipant = league.participants.find(p => p.userId === userId);
  if (existingParticipant) {
    return res.status(400).json({ error: 'Already in a league' });
  }

  // Add participant
  const participant: LeagueParticipant = {
    userId,
    username: user?.username || 'Unknown',
    trophies: 0,
    rank: 'Bronze',
    gamesPlayed: 0,
    gamesWon: 0,
  };

  league.participants.push(participant);
  league.lastUpdated = new Date().toISOString();

  res.json({
    success: true,
    participant,
    message: 'Joined league successfully',
  });
});

// POST /api/league/rankings/leave - Leave a league
router.post('/rankings/leave', authMiddleware, (req: Request, res: Response) => {
  const { leagueId } = req.body;
  const userId = (req as any).user.userId;

  if (!leagueId) {
    return res.status(400).json({ error: 'leagueId is required' });
  }

  const league = leagues.get(leagueId);
  if (!league) {
    return res.status(404).json({ error: 'League not found' });
  }

  // Remove participant
  league.participants = league.participants.filter(p => p.userId !== userId);
  league.lastUpdated = new Date().toISOString();

  res.json({
    success: true,
    message: 'Left league successfully',
  });
});

// GET /api/league/rankings/:id - Get specific league ranking
router.get('/rankings/:id', authMiddleware, (req: Request, res: Response) => {
  const { id } = req.params;
  const league = leagues.get(id);

  if (!league) {
    return res.status(404).json({ error: 'League not found' });
  }

  res.json({ league });
});

// GET /api/league/rankings/:id/participants - Get league participants
router.get('/rankings/:id/participants', authMiddleware, (req: Request, res: Response) => {
  const { id } = req.params;
  const league = leagues.get(id);

  if (!league) {
    return res.status(404).json({ error: 'League not found' });
  }

  res.json({ participants: league.participants });
});

export default router;