using Unity.Entities;

namespace PlanetBee.ECS.Hive
{
    public enum ColonyStatus
    {
        Active,
        Inactive,
        UnderAttack
    }

    public enum BroodStage
    {
        Egg,
        Larva,
        Pupa
    }

    public struct ResourceComponent : IComponentData
    {
        public int Nectar;
        public int Pollen;
        public int Honey;
        public int Wax;
        public int RoyalJelly;
    }

    public struct ColonyState : IComponentData
    {
        public ColonyStatus Status;
        public int Population;
        public int BroodCount;
    }

    public struct BroodComponent : IComponentData
    {
        public float Age;
        public BroodStage Stage;
        public float DevelopmentProgress;
    }
}
