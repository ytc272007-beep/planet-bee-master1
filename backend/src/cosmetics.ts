import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware } from './auth';
import { getUserById } from './auth';

const router = express.Router();

// Cosmetic rarity tiers
export type CosmeticRarity = 'common' | 'uncommon' | 'rare' | 'epic' | 'legendary';

export interface CosmeticItem {
  cosmeticId: string;
  name: string;
  description: string;
  rarity: CosmeticRarity;
  type: CosmeticType;
  iconUrl: string;
  modelUrl?: string;
  requiresBattlePassTier?: number;
  season?: string;
}

export type CosmeticType = 'badge' | 'insignia' | 'outfit' | 'frame' | 'emote' | 'particle';

// In-memory cosmetic catalog (replace with Addressables/CDN in production)
const cosmeticCatalog: Map<string, CosmeticItem> = new Map();

// Initialize default cosmetics
function initDefaultCosmetics() {
  const defaultCosmetics: CosmeticItem[] = [
    // Badge cosmetics
    {
      cosmeticId: 'summer_badge',
      name: 'Summer Badge',
      description: 'Earned during the Summer Honey Harvest season',
      rarity: 'common',
      type: 'badge',
      iconUrl: '/cosmetics/badges/summer_badge.png',
      modelUrl: '/models/badges/summer_badge.glb',
    },
    {
      cosmeticId: 'queen_insignia',
      name: 'Queen Insignia',
      description: 'Awarded for reaching tier 5 of the battle pass',
      rarity: 'rare',
      type: 'insignia',
      iconUrl: '/cosmetics/insignia/queen_insignia.png',
      modelUrl: '/models/insignia/queen_insignia.glb',
    },
    {
      cosmeticId: 'harvest_badge',
      name: 'Harvest Badge',
      description: 'Reward for completing seasonal events',
      rarity: 'uncommon',
      type: 'badge',
      iconUrl: '/cosmetics/badges/harvest_badge.png',
      modelUrl: '/models/badges/harvest_badge.glb',
    },
    // Frame cosmetics
    {
      cosmeticId: 'hive_frame',
      name: 'Hive Frame',
      description: 'A decorative frame for your colony profile',
      rarity: 'common',
      type: 'frame',
      iconUrl: '/cosmetics/frames/hive_frame.png',
      modelUrl: '/models/frames/hive_frame.glb',
    },
    {
      cosmeticId: 'gold_frame',
      name: 'Gold Frame',
      description: 'Premium frame for elite players',
      rarity: 'epic',
      type: 'frame',
      iconUrl: '/cosmetics/frames/gold_frame.png',
      modelUrl: '/models/frames/gold_frame.glb',
    },
    // Emote cosmetics
    {
      cosmeticId: 'waggle_emote',
      name: 'Waggle Emote',
      description: 'Make your bee waggle dance',
      rarity: 'common',
      type: 'emote',
      iconUrl: '/cosmetics/emotes/waggle_emote.png',
    },
    {
      cosmeticId: 'royal_dance',
      name: 'Royal Dance',
      description: 'Exclusive royal waggle dance emote',
      rarity: 'legendary',
      type: 'emote',
      iconUrl: '/cosmetics/emotes/royal_dance.png',
    },
  ];

  defaultCosmetics.forEach(cosmetic => {
    cosmeticCatalog.set(cosmetic.cosmeticId, cosmetic);
  });
}

initDefaultCosmetics();

// GET /api/cosmetics - Get all available cosmetics
router.get('/', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;

  const cosmetics = Array.from(cosmeticCatalog.values());

  res.json({ cosmetics });
});

// GET /api/cosmetics/:cosmeticId - Get specific cosmetic
router.get('/:cosmeticId', authMiddleware, (req: Request, res: Response) => {
  const { cosmeticId } = req.params;
  const userId = (req as any).user.userId;

  const cosmetic = cosmeticCatalog.get(cosmeticId);

  if (!cosmetic) {
    return res.status(404).json({ error: 'Cosmetic not found' });
  }

  res.json({ cosmetic });
});

// POST /api/cosmetics/equip - Equip a cosmetic
router.post('/equip', authMiddleware, (req: Request, res: Response) => {
  const { cosmeticId } = req.body;
  const userId = (req as any).user.userId;

  const cosmetic = cosmeticCatalog.get(cosmeticId);

  if (!cosmetic) {
    return res.status(404).json({ error: 'Cosmetic not found' });
  }

  // In a full implementation, this would update the user's equipped cosmetics
  // For now, just acknowledge
  res.json({
    success: true,
    cosmetic,
    message: 'Cosmetic equipped successfully',
  });
});

// POST /api/cosmetics/claim - Claim a cosmetic reward
router.post('/claim', authMiddleware, (req: Request, res: Response) => {
  const { cosmeticId } = req.body;
  const userId = (req as any).user.userId;

  const cosmetic = cosmeticCatalog.get(cosmeticId);

  if (!cosmetic) {
    return res.status(404).json({ error: 'Cosmetic not found' });
  }

  // In a full implementation, this would check if the user owns/earned this cosmetic
  // and mark it as claimed/equipped. For now, just acknowledge.
  res.json({
    success: true,
    cosmetic,
    message: 'Cosmetic claimed successfully',
  });
});

export default router;