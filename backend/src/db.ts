import type { RaidEvent } from './raid';

export interface Raid {
  id: string;
  attackerId: string;
  defenderId: string;
  attackerTroops: any;
  defenderTroops: any;
  state: 'pending' | 'in_progress' | 'completed';
  result?: 'attacker_wins' | 'defender_wins' | 'draw';
  attackerCasualties?: number;
  defenderCasualties?: number;
  shieldExpiry?: string;
  createdAt: string;
  narrativeEvent?: RaidEvent;
}

export const db: {
  raids: Raid[];
} = {
  raids: [],
};
