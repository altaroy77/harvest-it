using System;
using UnityEngine;

namespace WheatHarvest
{
    internal enum VanPhase { Away, Approaching, Parked, Leaving, Delivering }

    [Serializable]
    internal sealed class FarmDelivery
    {
        internal const int Capacity = 72 * FarmState.CellsPerSite;
        internal const float ApproachTime = 16f;
        internal const float ExitTime = 13f;
        internal const float DeliveryTime = 18f;
        private const float Cooldown = 10f;

        public VanPhase phase;
        public float seconds;
        public int[] cargo = new int[4];
        public int partialCoin;

        internal int Units => cargo[0] + FarmState.CellsPerSite * (cargo[1] + cargo[2] + cargo[3]);
        internal int Quote => (cargo[0] + partialCoin) / 2 + cargo[1] * FarmState.Prices[1]
            + cargo[2] * FarmState.Prices[2] + cargo[3] * FarmState.Prices[3];

        internal bool IsValid()
        {
            if (cargo == null || cargo.Length != 4 || Array.Exists(cargo, count => count < 0 || count > Capacity)
                || Units > Capacity || partialCoin < 0 || partialCoin > 1 || !float.IsFinite(seconds) || seconds < 0f)
                return false;
            return phase switch
            {
                VanPhase.Away => Units == 0 && seconds <= Cooldown,
                VanPhase.Approaching => Units == 0 && seconds <= ApproachTime,
                VanPhase.Parked => seconds == 0f,
                VanPhase.Leaving => Units > 0 && seconds <= ExitTime,
                VanPhase.Delivering => Units > 0 && seconds <= DeliveryTime,
                _ => false
            };
        }

        internal int LoadPacked(FarmState state)
        {
            if (phase != VanPhase.Parked || state.packed == 0)
                return 0;
            int index = (int)state.packedProduct;
            int weight = index == 0 ? 1 : FarmState.CellsPerSite;
            int amount = Mathf.Min(state.packed, (Capacity - Units) / weight);
            state.packed -= amount;
            cargo[index] += amount;
            return amount;
        }

        internal bool Send()
        {
            if (phase != VanPhase.Parked || Units == 0)
                return false;
            Change(VanPhase.Leaving);
            return true;
        }

        internal int Tick(FarmState state, float delta, bool courierOnRoad = false)
        {
            if (phase == VanPhase.Parked)
                return 0;
            if (phase == VanPhase.Away)
            {
                seconds = Mathf.Max(0f, seconds - delta);
                if (seconds == 0f && !courierOnRoad && (state.packed > 0 || Array.Exists(state.stock, amount => amount > 0)))
                    Change(VanPhase.Approaching);
                return 0;
            }

            seconds += delta;
            if (phase == VanPhase.Approaching && seconds >= ApproachTime)
                Change(VanPhase.Parked);
            else if (phase == VanPhase.Leaving && seconds >= ExitTime)
                Change(VanPhase.Delivering);
            else if (phase == VanPhase.Delivering && seconds >= DeliveryTime)
            {
                int income = Math.Min(Quote, int.MaxValue - state.coins);
                state.coins += income;
                state.progress.Mark(FarmMilestone.Sold);
                if (Units == Capacity)
                    state.progress.Mark(FarmMilestone.FullVan);
                partialCoin = (cargo[0] + partialCoin) & 1;
                Array.Clear(cargo, 0, cargo.Length);
                Change(VanPhase.Away, Cooldown);
                return income;
            }
            return 0;
        }

        private void Change(VanPhase next, float time = 0f)
        {
            phase = next;
            seconds = time;
        }
    }
}
