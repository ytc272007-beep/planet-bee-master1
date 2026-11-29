import { Server, Socket } from 'socket.io';
import { jwtVerify } from 'jose';
import { startRaid, resolveRaid, raiding, getRaidHistory } from './raid';
import { db } from './db';
import { ColonyState } from './types';
import { getUserById } from './auth';
import express, { Express } from 'express';

export interface WebSocketServer {
  server: Server;
  initialize: (expressApp: Express.Application) => void;
}

let io: Server | null = null;
let jwtSecretKey: Uint8Array | null = null;

function getJwtSecretKey(): Uint8Array {
  if (jwtSecretKey) return jwtSecretKey;
  const secret = process.env.JWT_SECRET;
  if (!secret) {
    throw new Error('JWT_SECRET environment variable is required but not set');
  }
  jwtSecretKey = new TextEncoder().encode(secret);
  return jwtSecretKey;
}

export function initializeIo(httpServer: any): void {
  if (io) {
    console.warn('Socket.IO already initialized');
    return;
  }

  io = new Server(httpServer, {
    cors: {
      origin: process.env.CORS_ORIGIN || 'http://localhost:3000',
      methods: ['GET', 'POST'],
      credentials: true,
    },
  });

  io.use(async (socket: any, next: any) => {
    try {
      const token = socket.handshake.auth.token || socket.handshake.headers.token;
      if (!token) {
        return next(new Error('Authentication error: No token provided'));
      }

      let payload: any;
      try {
        // Verify JWT token
        const secretKey = getJwtSecretKey();
        payload = await jwtVerify(token, secretKey);
      } catch (err) {
        return next(new Error('Authentication error: Invalid token'));
      }

      socket.data.userId = payload.sub;
      socket.data.username = payload.username;
      next();
    } catch (err) {
      next(err);
    }
  });

  io.on('connection', (socket: any) => {
    const userId = socket.data.userId;
    const username = socket.data.username;

    console.log(`User connected: ${username} (${userId})`);

    // Join user's personal room
    socket.join(`user:${userId}`);

    // Handle raid-related events
    socket.on('raid:start', async (data: { targetId: string; troops: any }, callback: any) => {
      try {
        // Check if already raiding this target
        if (raiding[`${userId}-${data.targetId}`]) {
          callback?.({ success: false, error: 'Already raiding this target' });
          return;
        }

        const defender = getUserById(data.targetId);
        if (!defender) {
          callback?.({ success: false, error: 'Target not found' });
          return;
        }

        const raid = startRaid(userId, data.targetId, data.troops, defender.troops);
        if (!raid) {
          callback?.({ success: false, error: 'Already raiding this target' });
          return;
        }

        // Broadcast raid start to defender and onlookers
        socket.emit('raid:created', { raidId: raid.id, status: 'started' });
        socket.to(`user:${data.targetId}`).emit('raid:update', {
          raidId: raid.id,
          type: 'start',
          message: `${username} started a raid on your colony!`,
        });

        callback?.({ success: true, raidId: raid.id });
      } catch (err) {
        console.error('Raid start error:', err);
        callback?.({ success: false, error: 'Failed to start raid' });
      }
    });

    socket.on('raid:resolve', async (raidId: string, callback: any) => {
      try {
        const result = resolveRaid(raidId);
        if (!result) {
          callback?.({ success: false, error: 'Raid not found' });
          return;
        }

        const raid = db.raids?.find(r => r.id === raidId);
        if (!raid) {
          callback?.({ success: false, error: 'Raid not found in database' });
          return;
        }

        // Notify both parties
        socket.emit('raid:result', {
          raidId,
          outcome: result.outcome,
          attackerCasualties: result.attackerCasualties,
          defenderCasualties: result.defenderCasualties,
        });

        socket.to(`user:${raid.defenderId}`).emit('raid:result', {
          raidId,
          outcome: result.outcome,
          attackerCasualties: result.attackerCasualties,
          defenderCasualties: result.defenderCasualties,
          shieldGained: !!raid.shieldExpiry,
        });

        callback?.({ success: true, result });
      } catch (err) {
        console.error('Raid resolve error:', err);
        callback?.({ success: false, error: 'Failed to resolve raid' });
      }
    });

    socket.on('raid:history', async (callback: any) => {
      try {
        const userId = socket.data.userId;
        const history = getRaidHistory(userId);
        callback?.({ success: true, history });
      } catch (err) {
        console.error('Raid history error:', err);
        callback?.({ success: false, error: 'Failed to get raid history' });
      }
    });

    socket.on('disconnect', () => {
      console.log(`User disconnected: ${username} (${userId})`);
    });
  });
}

export function getIo(): Server {
  if (!io) {
    throw new Error('Socket.IO not initialized');
  }
  return io;
}