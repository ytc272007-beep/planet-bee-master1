import jwt from 'jsonwebtoken';
import bcrypt from 'bcryptjs';
import type { ColonyState } from './types';

const JWT_SECRET = process.env.JWT_SECRET ?? (() => { throw new Error('JWT_SECRET environment variable is required'); })();
const JWT_EXPIRES_IN = '24h';

export interface User {
  id: string;
  username: string;
  passwordHash: string;
  shieldExpiry?: string;
  troops?: any;
  colony?: ColonyState;
}

export interface TokenPayload {
  userId: string;
  username: string;
}

const users: Map<string, User> = new Map();

export function registerUser(username: string, password: string): User {
  const existingUser = Array.from(users.values()).find(u => u.username === username);
  if (existingUser) {
    throw new Error('User already exists');
  }

  const passwordHash = bcrypt.hashSync(password, 10);
  const user: User = {
    id: crypto.randomUUID(),
    username,
    passwordHash
  };
  users.set(user.id, user);
  return user;
}

export function validateUser(username: string, password: string): User | null {
  const user = Array.from(users.values()).find(u => u.username === username);
  if (!user) {
    return null;
  }

  const isValid = bcrypt.compareSync(password, user.passwordHash);
  if (!isValid) {
    return null;
  }

  return user;
}

export function generateToken(user: User): string {
  const payload: TokenPayload = {
    userId: user.id,
    username: user.username
  };
  return jwt.sign(payload, JWT_SECRET, { expiresIn: JWT_EXPIRES_IN });
}

export function verifyToken(token: string): TokenPayload | null {
  try {
    return jwt.verify(token, JWT_SECRET) as TokenPayload;
  } catch {
    return null;
  }
}

export function authMiddleware(req: any, res: any, next: any): void {
  const authHeader = req.headers.authorization;
  if (!authHeader || !authHeader.startsWith('Bearer ')) {
    res.status(401).json({ error: 'Missing or invalid authorization header' });
    return;
  }

  const token = authHeader.slice(7);
  const payload = verifyToken(token);
  if (!payload) {
    res.status(401).json({ error: 'Invalid or expired token' });
    return;
  }

  req.user = payload;
  next();
}

export function getUserById(userId: string): User | undefined {
  return users.get(userId);
}

export { users };
