using System;

namespace WheatHarvest
{
    internal enum FarmSkill { Carry, Tie, Mower, Trailer, Steering }
    internal enum FarmMilestone { Stored, Sold, FullVan, Tied, Milled, Baked, CutByTractor, Ridge, Harvested = 9, HalfHarvested }

    [Serializable]
    internal sealed class FarmProgress
    {
        internal static readonly (FarmMilestone Milestone, string Title, int Points)[] Milestones =
        {
            (FarmMilestone.Stored, "Сложить первую пшеницу в амбаре", 1),
            (FarmMilestone.Sold, "Получить оплату за первый рейс", 1),
            (FarmMilestone.FullVan, "Получить оплату за полный фургон", 2),
            (FarmMilestone.Tied, "Связать первый сноп", 1),
            (FarmMilestone.Milled, "Смолоть первую партию муки", 2),
            (FarmMilestone.Baked, "Испечь первый хлеб", 2),
            (FarmMilestone.CutByTractor, "Скосить первую полосу трактором", 2),
            (FarmMilestone.Ridge, "Открыть дальнее поле", 1),
            (FarmMilestone.Harvested, "Собрать 5% урожая карты", 2),
            (FarmMilestone.HalfHarvested, "Собрать половину урожая карты", 1)
        };

        private const int SkillCount = 5;
        // The retired milestone and its replacement share one point so old saves keep their skill budget.
        private const int LegacySowingCredit = 1 << 8;
        internal const float MowerWidthStep = .22f;
        public int milestones;
        public int[] ranks = new int[SkillCount];
        public int trailerWheat;

        internal int Rank(FarmSkill skill) => ranks[(int)skill];
        internal bool Has(FarmMilestone milestone) => (milestones & (1 << (int)milestone)) != 0;
        internal void Mark(FarmMilestone milestone) => milestones |= 1 << (int)milestone;
        internal int Cost(FarmSkill skill) => Rank(skill) + 1;
        internal int TrailerCapacity => Rank(FarmSkill.Trailer) * FarmDelivery.Capacity;
        internal bool CanFillTrailer => trailerWheat < TrailerCapacity;
        internal float TieInterval => Rank(FarmSkill.Tie) switch { 1 => .65f, 2 => .42f, _ => 1f };
        internal float MowerWidth => 1f + Rank(FarmSkill.Mower) * MowerWidthStep;
        internal float SteeringResponse => 1f + Rank(FarmSkill.Steering) * .20f;

        internal int Points
        {
            get
            {
                int points = (milestones & LegacySowingCredit) != 0 && !Has(FarmMilestone.HalfHarvested) ? 1 : 0;
                foreach (var entry in Milestones)
                    if (Has(entry.Milestone))
                        points += entry.Points;
                foreach (int rank in ranks)
                    points -= rank * (rank + 1) / 2;
                return points;
            }
        }

        internal static bool IsTractorSkill(FarmSkill skill) => skill >= FarmSkill.Mower;

        internal bool Learn(FarmSkill skill, MachineStage machine)
        {
            if ((uint)skill >= SkillCount || Rank(skill) >= 2 || Points < Cost(skill)
                || (IsTractorSkill(skill) && machine != MachineStage.Owned))
                return false;
            ranks[(int)skill]++;
            return true;
        }

        internal bool IsValid(MachineStage machine) =>
            milestones >= 0 && milestones < (1 << ((int)FarmMilestone.HalfHarvested + 1))
            && ranks != null && ranks.Length == SkillCount && !Array.Exists(ranks, rank => rank < 0 || rank > 2)
            && (machine == MachineStage.Owned || (Rank(FarmSkill.Mower) | Rank(FarmSkill.Trailer) | Rank(FarmSkill.Steering)) == 0)
            && trailerWheat >= 0 && trailerWheat <= TrailerCapacity && Points >= 0;

        internal void Migrate(FarmState state)
        {
            bool tied = HasProduct(Product.Bundle);
            bool baked = HasProduct(Product.Bread) || state.totalBaked > 0;
            bool milled = baked || HasProduct(Product.Flour);
            if (state.coins > 0) Mark(FarmMilestone.Sold);
            if (state.coins > 0 || HasProduct(Product.Wheat) || tied || milled) Mark(FarmMilestone.Stored);
            if (tied) Mark(FarmMilestone.Tied);
            if (milled) Mark(FarmMilestone.Milled);
            if (baked) Mark(FarmMilestone.Baked);
            if (state.unlocked != null && state.unlocked.Length > (int)Purchase.Ridge && state.Owns(Purchase.Ridge))
                Mark(FarmMilestone.Ridge);
            if (state.machine != MachineStage.Waiting) Mark(FarmMilestone.Harvested);

            bool HasProduct(Product product)
            {
                int index = (int)product;
                return (state.stock?.Length == 4 && state.stock[index] > 0)
                    || (state.delivery.cargo?.Length == 4 && state.delivery.cargo[index] > 0)
                    || (state.packed > 0 && state.packedProduct == product)
                    || (state.drops != null && state.drops.Exists(drop => drop != null && drop.product == product));
            }
        }
    }
}
