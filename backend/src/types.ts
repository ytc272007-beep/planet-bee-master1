export interface ColonyState {
    id: string;
    resources: {
        honey: number;
        pollen: number;
        wax: number;
        nectar: number;
        royalJelly: number;
    };
    troops: {
        worker: number;
        stinger: number;
        guard: number;
        queenGuard: number;
    };
    population: number;
    permanentUpgrades?: Array<{ type: string; value: number; timestamp: string }>;
    unitUpgrades?: Record<string, number>;
    temporaryBuffs?: Array<{ stat: string; multiplier: number; expiresAt: string }>;
    discoveredColonies?: string[];
}
