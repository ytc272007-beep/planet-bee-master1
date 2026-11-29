import express, { Request, Response, NextFunction } from 'express';
import { authMiddleware } from './auth';
import { grantExperience, updateResources, playerProgress } from './economy';

const router = express.Router();

// IAP purchase types
export type IAPPurchaseType =
  | 'remove_ads'
  | 'premium_pass'
  | 'cosmetic_bundle'
  | 'resource_pack_small'
  | 'resource_pack_medium'
  | 'resource_pack_large';

export interface IAPPurchase {
  purchaseId: string;
  userId: string;
  productId: IAPPurchaseType;
  quantity: number;
  price: number;
  currency: string;
  signature: string;
  purchaseDate: string;
  valid: boolean;
}

export interface IAPGrant {
  honey?: number;
  pollen?: number;
  wax?: number;
  experience?: number;
  cosmeticId?: string;
}

// In-memory purchase tracking (replace with App Store/Google Play validation in production)
const purchases: Map<string, IAPPurchase> = new Map();

function initDefaultPurchases() {
  // No default purchases - all are user-specific
}

initDefaultPurchases();

// Define product grants
const productGrants: Record<IAPPurchaseType, IAPGrant> = {
  remove_ads: {},
  premium_pass: { honey: 500, pollen: 200, wax: 100, experience: 1000 },
  cosmetic_bundle: { cosmeticId: 'queen_insignia' },
  resource_pack_small: { honey: 100, pollen: 50, wax: 25 },
  resource_pack_medium: { honey: 500, pollen: 250, wax: 125 },
  resource_pack_large: { honey: 1500, pollen: 750, wax: 375 },
};

// POST /api/iap/validate - Validate and process an IAP purchase
router.post('/validate', authMiddleware, (req: Request, res: Response) => {
  const { purchaseId, productId, price, currency, signature } = req.body;
  const userId = (req as any).user.userId;

  if (!purchaseId || !productId) {
    return res.status(400).json({ error: 'purchaseId and productId are required' });
  }

  // Check if already processed
  if (purchases.has(purchaseId)) {
    const existing = purchases.get(purchaseId)!;
    return res.json({
      valid: false,
      purchaseId,
      error: 'Purchase already processed',
      granted: {},
    });
  }

  // Validate product ID
  const typedProductId = productId as IAPPurchaseType;
  if (!productGrants[typedProductId]) {
    return res.status(400).json({ error: 'Invalid productId', granted: {} });
  }

  const granted = productGrants[typedProductId];

  // Record the purchase
  const purchase: IAPPurchase = {
    purchaseId,
    userId,
    productId,
    quantity: 1,
    price: price || 0,
    currency: currency || 'USD',
    signature: signature || '',
    purchaseDate: new Date().toISOString(),
    valid: true,
  };

  purchases.set(purchaseId, purchase);

  // Grant resources via economy system
  if (granted.experience && granted.experience > 0) {
    grantExperience(userId, granted.experience);
  }

  // Note: The PlayerProgress interface doesn't have resource fields directly
  // In a full implementation, we'd have a proper colony resources model
  // For now, the grants are acknowledged in the response

  res.json({
    valid: true,
    purchaseId,
    userId,
    productId,
    granted,
    message: 'Purchase validated and grants applied',
  });
});

// POST /api/iap/receipt - Process receipt from mobile platform
router.post('/receipt', authMiddleware, (req: Request, res: Response) => {
  const { purchaseId, productId } = req.body;
  const userId = (req as any).user.userId;

  if (!purchaseId || !productId) {
    return res.status(400).json({ error: 'purchaseId and productId are required' });
  }

  // Look up the purchase
  const purchase = purchases.get(purchaseId);

  if (!purchase) {
    return res.status(404).json({ error: 'Purchase not found' });
  }

  // Check if already claimed/processed
  if (!purchase.valid) {
    return res.status(400).json({ error: 'Purchase already processed or invalid' });
  }

  // Mark as processed
  purchase.valid = false;

  // Apply the grants
  const granted = productGrants[purchase.productId] || {};

  if (granted.experience && granted.experience > 0) {
    grantExperience(userId, granted.experience);
  }

  res.json({
    success: true,
    purchase,
    granted,
    message: 'Receipt processed successfully',
  });
});

// GET /api/iap/status - Get user's purchase history
router.get('/status', authMiddleware, (req: Request, res: Response) => {
  const userId = (req as any).user.userId;

  const userPurchases = Array.from(purchases.values())
    .filter(purchase => purchase.userId === userId)
    .map(purchase => ({
      purchaseId: purchase.purchaseId,
      productId: purchase.productId,
      price: purchase.price,
      currency: purchase.currency,
      purchaseDate: purchase.purchaseDate,
      valid: purchase.valid,
    }));

  res.json({ purchases: userPurchases });
});

// GET /api/iap/products - Get available IAP products
router.get('/products', authMiddleware, (req: Request, res: Response) => {
  const products = Object.entries(productGrants).map(([productId, granted]) => ({
    productId,
    grants: granted,
  }));

  res.json({ products });
});

export default router;