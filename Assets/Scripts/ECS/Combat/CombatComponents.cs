using Unity.Entities;
using Unity.Mathematics;
using Unity.Collections;

namespace PlanetBee.ECS.Combat
{
    public enum UnitType
    {
        Worker,
        Stinger,
        Guard,
        QueenGuard
    }

    public enum Formation
    {
        Line,
        Wedge,
        Circle,
        Scatter
    }

    public enum CombatOutcome
    {
        AttackerWins,
        DefenderWins,
        Draw
    }

    public enum UnitAbility
    {
        None,
        HoneyDrop,       // Worker: Heals nearby allies
        DiveBomb,        // Stinger: First-strike bonus damage
        Taunt,           // Guard: Forces enemy to target this unit
        RoyalDecree,     // QueenGuard: Buffs all allied units
        SwarmTactics,    // Worker: Bonus damage when outnumbering enemy
        VenomSting,      // Stinger: Applies damage-over-time
        ShieldWall,      // Guard: Reduces damage taken for formation
        QueenPresence    // QueenGuard: Prevents enemy retreat
    }

    public enum RaidEventType
    {
        None,
        PyrrhicVictory,      // Won but heavy losses - reduced resources gained
        ScoutIntel,          // Reveals attacker's colony location
        VengefulSwarm,       // Defender gets buff for next battle
        ResourceCache,       // Bonus resources found
        AncientRuins,        // Permanent colony upgrade chance
        FriendlyTrader,      // Trade resources for rare items
        QueenBlessing,       // Temporary stat boost for colony
        SwarmMutation        // Random unit type gets permanent upgrade
    }

    public struct CombatUnit : IComponentData
    {
        public UnitType Type;
        public float MaxHp;
        public float CurrentHp;
        public float Damage;
        public float Armor;
        public float Speed;
        public float Range;
        public float AttackCooldown;
        public float AttackTimer;
        public UnitAbility Ability;
        public float AbilityCooldown;
        public float AbilityTimer;
        public bool AbilityUsedThisCombat;
    }

    public struct CombatSquad : IComponentData, IBufferElementData
    {
        public Entity SquadEntity;
        public UnitType UnitType;
        public int UnitCount;
        public Formation Formation;
        public float3 Position;
        public float3 TargetPosition;
        public bool IsAttacking;
        public Entity TargetEntity;
    }

    public struct CombatTarget : IComponentData
    {
        public Entity Target;
        public float Distance;
        public bool IsValid;
    }

    public struct CombatResult : IComponentData
    {
        public CombatOutcome Outcome;
        public int AttackerCasualties;
        public int DefenderCasualties;
        public float DamageDealt;
        public float DamageReceived;
        public bool IsResolved;
    }

    public struct CombatStats : IComponentData
    {
        public float BaseHp;
        public float BaseDamage;
        public float BaseArmor;
        public float BaseSpeed;
        public float BaseRange;
        public float BaseAttackCooldown;
    }

    public struct GridPosition : IComponentData
    {
        public int2 Cell;
        public float3 WorldPosition;
    }

    public struct CombatTag : IComponentData { }
}