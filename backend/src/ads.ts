import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware } from './auth';
import { getUserById } from './auth';

const router = express.Router();

// Ad types
export type AdType = 'rewarded' | 'interstitial';

export interface AdConfig {
  adType: AdType;
  adUnitId: string;
  label: string;
  reward: {
    honey: number;
    pollen: number;
    wax: number;
    experience: number;
  };
}

// In-memory ad configuration (replace with Unity Ads dashboard in production)
const adConfigs: Map<AdType, AdConfig> = new Map();

function initDefaultAds() {
  const defaultAds: { adType: AdType; adUnitId: string; label: string; reward: AdConfig['reward'] }[] = [
    {
      adType: 'rewarded',
      adUnitId: 'rewarded_video_honey',
      label: 'Watch rewarded video for honey',
      reward: { honey: 50, pollen: 10, wax: 5, experience: 25 },
    },
    {
      adType: 'rewarded',
      adUnitId: 'rewarded_video_pollen',
      label: 'Watch rewarded video for pollen',
      reward: { honey: 10, pollen: 50, wax: 5, experience: 20 },
    },
    {
      adType: 'interstitial',
      adUnitId: 'interstitial_between_raids',
      label: 'Interstitial ad between raids',
      reward: { honey: 25, pollen: 15, wax: 10, experience: 15 },
    },
  ];

  defaultAds.forEach(ad => {
    adConfigs.set(ad.adType, ad);
  });
}

initDefaultAds();

// GET /api/ads/config - Get ad configuration
router.get('/config', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;

  const config = {
    rewarded: adConfigs.get('rewarded'),
    interstitial: adConfigs.get('interstitial'),
  };

  res.json({ config });
});

// POST /api/ads/rewarded/claim - Claim ad reward
router.post('/rewarded/claim', authMiddleware, (req: Request, res: Response) => {
  const { adUnitId } = req.body;
  const userId = (req as any).user.userId;

  if (!adUnitId) {
    return res.status(400).json({ error: 'adUnitId is required' });
  }

  // Look up the ad config
  const adConfig = Array.from(adConfigs.values()).find(
    ad => ad.adType === 'rewarded' && ad.adUnitId === adUnitId
  );

  if (!adConfig) {
    return res.status(404).json({ error: 'Ad config not found' });
  }

  // In a full implementation, this would:
  // 1. Verify the user watched the full ad
  // 2. Grant the rewards via the economy endpoint
  // 3. Track ad viewing for frequency capping
  // For now, acknowledge the reward request
  res.json({
    success: true,
    adConfig,
    message: 'Ad reward ready to be granted',
  });
});

// POST /api/ads/view - Track ad view
router.post('/view', authMiddleware, (req: Request, res: Response) => {
  const { adType, adUnitId } = req.body;
  const userId = (req as any).user.userId;

  if (!adType || !adUnitId) {
    return res.status(400).json({ error: 'adType and adUnitId are required' });
  }

  // In a full implementation, this would track the ad view for
  // frequency capping, analytics, and reward eligibility.
  // For now, just acknowledge.
  res.json({
    success: true,
    message: 'Ad view tracked successfully',
  });
});

export default router;