using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace WheatHarvest
{
    internal enum Crop : byte { Standing, Cut, Collected }
    internal enum Product { Wheat, Bundle, Flour, Bread }
    internal enum Purchase { Scythe, Twine, Mill, Bakery, Ridge, Wheelbarrow }
    internal enum MachineStage { Waiting, Ringing, Heard, BoxOpened, HasKey, Owned }
    internal enum ScytheDelivery { None, Ordered, AtDoor }

    [Serializable]
    internal sealed class LooseCrop
    {
        public Product product;
        public int units;
        public UnityEngine.Vector3 position;
        public UnityEngine.Quaternion rotation;

        internal bool IsValid() => (uint)product <= (uint)Product.Bread && units > 0
            && units <= (product == Product.Wheat ? FarmState.LegacyWheatLoadLimit : 8)
            && float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z)
            && float.IsFinite(rotation.x) && float.IsFinite(rotation.y)
            && float.IsFinite(rotation.z) && float.IsFinite(rotation.w);
    }

    [Serializable]
    internal sealed class FarmState
    {
        internal const int Version = 11;
        internal const int PlayerNameLimit = 24;
        private const int ProgressVersion = 7;
        private const int SingleItemHandsVersion = 8;
        private const int SmallerArmfulVersion = 9;
        private const int WheelbarrowVersion = 10;
        private const int PurchaseCount = (int)Purchase.Wheelbarrow + 1;
        internal const int Stowed = -1;
        internal const int MaxDrops = 256;
        internal const int CellsPerSite = 4;
        internal const int MaxHandCapacity = 4 * CellsPerSite;
        internal const int LegacyWheatLoadLimit = 58 * CellsPerSite;
        private const byte CollectedSite = 0xaa;
        internal static readonly int[] PlotSizes = { FieldLayout.Plots[0].Plants.Length, FieldLayout.Plots[1].Plants.Length };
        internal static readonly int[] Prices = { 2, 17, 15, 23 };
        private static readonly int[] Costs = { 48, 36, 140, 255, 110, 12 };

        public int version = Version;
        public string playerName = "";
        public int coins;
        public int carried;
        public int tool;
        public int[] stock = new int[4];
        public bool[] unlocked = new bool[PurchaseCount];
        public byte[] meadow = new byte[PlotSizes[0]];
        public byte[] ridge = new byte[PlotSizes[1]];
        public string meadowRuns, ridgeRuns;
        public int totalHarvested, totalBaked;
        public bool letterRead;
        public float leftBarnGateClosure, rightBarnGateClosure;
        public MachineStage machine;
        public int phoneHangUps, phoneResumeLine;
        public ScytheDelivery scytheDelivery;
        public bool tractorParked;
        public float tractorX, tractorZ, tractorYaw;
        public int packed;
        public Product packedProduct;
        public HandBox heldBox;
        public BoxPose cratePose, parcelPose;
        public BoxPose wheelbarrowPose;
        public int wheelbarrowWheat;
        public List<LooseCrop> drops = new List<LooseCrop>();
        public FarmDelivery delivery = new FarmDelivery();
        public FarmProgress progress = new FarmProgress();
        public bool hasPosition, onBarnLoft;
        public float x, z, yaw, pitch;

        internal int Capacity => (2 + progress.Rank(FarmSkill.Carry)) * CellsPerSite;
        internal bool HasGoods => carried > 0 || packed > 0;
        internal bool HasHandWheat => carried > 0 || (packed > 0 && packedProduct == Product.Wheat);
        internal bool CanPickUp => !HasGoods && heldBox == HandBox.None;
        internal bool CanGather => carried < Capacity && packed == 0 && heldBox == HandBox.None;
        internal bool Owns(Purchase purchase) => unlocked[(int)purchase];
        internal bool PlotOpen(int plot) => plot == 0 || Owns(Purchase.Ridge);
        internal static int Cost(Purchase purchase) => Costs[(int)purchase];
        internal int Stock(Product product) => stock[(int)product];
        internal byte[] Plot(int plot) => plot == 0 ? meadow : ridge;

        internal static string NormalizePlayerName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "";
            var clean = new StringBuilder();
            var elements = StringInfo.GetTextElementEnumerator(value.Trim());
            int length = 0;
            while (length < PlayerNameLimit && elements.MoveNext())
            {
                string element = elements.GetTextElement();
                UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(element,0);
                if (category is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.Surrogate)
                    continue;
                clean.Append(char.IsWhiteSpace(element,0) ? " " : element);
                length++;
            }
            return clean.ToString().Trim();
        }

        internal void Upgrade()
        {
            delivery ??= new FarmDelivery();
            drops ??= new List<LooseCrop>();
            if (version < 1 || version > Version)
                return;
            if (version <= 2)
            {
                int oldMeadow = version == 1 ? FieldLayout.OriginalSizes[0] : FieldLayout.Plots[0].LegacyCount;
                int oldRidge = version == 1 ? FieldLayout.OriginalSizes[1] : FieldLayout.Plots[1].LegacyCount;
                if (!ValidPlot(meadow, oldMeadow, true) || !ValidPlot(ridge, oldRidge, true))
                    return;
                Array.Resize(ref meadow, PlotSizes[0]);
                Array.Resize(ref ridge, PlotSizes[1]);
            }
            else if (meadowRuns != null || ridgeRuns != null)
            {
                meadow = Decode(meadowRuns, PlotSizes[0]);
                ridge = Decode(ridgeRuns, PlotSizes[1]);
                meadowRuns = ridgeRuns = null;
            }

            if (version >= 5)
            {
                FinishUpgrade();
                return;
            }
            if (!ValidPlot(meadow, PlotSizes[0], true) || !ValidPlot(ridge, PlotSizes[1], true)
                || stock == null || stock.Length != 4 || delivery.cargo == null || delivery.cargo.Length != 4)
                return;
            for (int i = 0; i < meadow.Length; i++)
                meadow[i] = (byte)(meadow[i] * 0x55);
            for (int i = 0; i < ridge.Length; i++)
                ridge[i] = (byte)(ridge[i] * 0x55);
            carried = ScaleOld(carried);
            totalHarvested = ScaleOld(totalHarvested);
            stock[0] = ScaleOld(stock[0]);
            delivery.cargo[0] = ScaleOld(delivery.cargo[0]);
            FinishUpgrade();
        }

        private void FinishUpgrade()
        {
            playerName = NormalizePlayerName(playerName);
            leftBarnGateClosure = BarnGateLeaf.NormalizeClosure(leftBarnGateClosure);
            rightBarnGateClosure = BarnGateLeaf.NormalizeClosure(rightBarnGateClosure);
            MigrateProgress();
            if (version < SingleItemHandsVersion && HasGoods)
                tool = Stowed;
            if (version < SmallerArmfulVersion)
                MigrateWheatLoad();
            if (version < WheelbarrowVersion && unlocked?.Length == PurchaseCount - 1)
                Array.Resize(ref unlocked,PurchaseCount);
            version = Version;
        }

        private void MigrateWheatLoad()
        {
            bool armful = carried > 0;
            int amount = armful ? carried : packedProduct == Product.Wheat ? packed : 0;
            if (amount <= 0 || amount > LegacyWheatLoadLimit || stock?.Length != 4
                || stock[0] < 0 || progress == null || !progress.IsValid(machine))
                return;
            int excess = amount - Capacity;
            if (excess <= 0 || excess > int.MaxValue - stock[0])
                return;
            stock[0] += excess;
            if (armful)
                carried -= excess;
            else
                packed -= excess;
        }

        private void MigrateProgress()
        {
            if (version >= ProgressVersion)
                return;
            progress = new FarmProgress();
            progress.Migrate(this);
        }

        private static int ScaleOld(int amount) => amount < 0 ? amount : (int)Math.Min(int.MaxValue, (long)amount * CellsPerSite);

        internal FarmState ForSave()
        {
            FarmState copy = (FarmState)MemberwiseClone();
            copy.meadowRuns = Encode(meadow);
            copy.ridgeRuns = Encode(ridge);
            copy.meadow = copy.ridge = null;
            return copy;
        }

        private static string Encode(byte[] plot)
        {
            List<byte> runs = new List<byte>();
            for (int start = 0; start < plot.Length;)
            {
                int end = start + 1;
                while (end < plot.Length && end - start < ushort.MaxValue && plot[end] == plot[start])
                    end++;
                int length = end - start;
                runs.Add(plot[start]);
                runs.Add((byte)length);
                runs.Add((byte)(length >> 8));
                start = end;
            }
            return Convert.ToBase64String(runs.ToArray());
        }

        private static byte[] Decode(string value, int size)
        {
            if (string.IsNullOrEmpty(value))
                return null;
            byte[] runs = Convert.FromBase64String(value);
            if (runs.Length % 3 != 0 || runs.Length > size * 3)
                return null;
            byte[] decoded = new byte[size];
            int position = 0;
            for (int i = 0; i < runs.Length; i += 3)
            {
                int length = runs[i + 1] | (runs[i + 2] << 8);
                if (length <= 0 || length > size - position)
                    return null;
                if (runs[i] != 0)
                    Array.Fill(decoded, runs[i], position, length);
                position += length;
            }
            return position == size ? decoded : null;
        }

        internal bool IsValid()
        {
            if (version != Version || coins < 0 || totalHarvested < 0 || totalBaked < 0
                || delivery == null || !delivery.IsValid()
                || (uint)machine > (uint)MachineStage.Owned || (uint)scytheDelivery > (uint)ScytheDelivery.AtDoor
                || progress == null || !progress.IsValid(machine)
                || (scytheDelivery != ScytheDelivery.None && unlocked != null && unlocked.Length > 0 && Owns(Purchase.Scythe))
                || (tractorParked && (machine != MachineStage.Owned || !float.IsFinite(tractorX)
                    || !float.IsFinite(tractorZ) || !float.IsFinite(tractorYaw)))
                || drops == null || drops.Count > MaxDrops || drops.Exists(drop => drop == null || !drop.IsValid())
                || (uint)heldBox > (uint)HandBox.ScytheParcel || (heldBox != HandBox.None && HasGoods)
                || (heldBox == HandBox.ScytheParcel && scytheDelivery != ScytheDelivery.AtDoor)
                || !cratePose.IsValid() || !parcelPose.IsValid()
                || packed < 0 || (uint)packedProduct > (uint)Product.Bread
                || packed > (packedProduct == Product.Wheat ? Capacity : 8) || (packed > 0 && carried > 0)
                || stock == null || stock.Length != 4 || Array.Exists(stock, count => count < 0)
                || unlocked == null || unlocked.Length != PurchaseCount
                || wheelbarrowWheat < 0 || wheelbarrowWheat > FarmWheelbarrow.Capacity || !wheelbarrowPose.IsValid()
                || (!Owns(Purchase.Wheelbarrow) && (wheelbarrowWheat != 0 || wheelbarrowPose.saved)))
                return false;
            return carried >= 0 && carried <= Capacity && tool >= Stowed && tool <= 1
                && (tool != 1 || Owns(Purchase.Scythe)) && (tool == Stowed || CanPickUp)
                && (!Owns(Purchase.Bakery) || Owns(Purchase.Mill))
                && ValidPlot(meadow, PlotSizes[0]) && ValidPlot(ridge, PlotSizes[1]);
        }

        private static bool ValidPlot(byte[] plot, int size, bool legacy = false) => plot != null && plot.Length == size
            && !Array.Exists(plot, value => legacy ? value > 2 : (value & (value >> 1) & 0x55) != 0);

        internal static Crop Cell(byte site, int cell) => (Crop)((site >> (cell * 2)) & 3);

        private void SetCell(int plot, int site, int cell, Crop crop)
        {
            byte[] data = Plot(plot);
            int shift = cell * 2;
            data[site] = (byte)((data[site] & ~(3 << shift)) | ((int)crop << shift));
        }

        internal static int CountCells(byte site, Crop crop)
        {
            int amount = 0;
            for (int cell = 0; cell < CellsPerSite; cell++)
                if (Cell(site, cell) == crop)
                    amount++;
            return amount;
        }

        internal static int Collected(byte[] plot)
        {
            int count = 0;
            foreach (byte site in plot)
                count += site == CollectedSite ? CellsPerSite : site == 0 || site == 0x55 ? 0 : CountCells(site, Crop.Collected);
            return count;
        }

        internal bool CheckPhone(int collected)
        {
            if (machine != MachineStage.Waiting || (long)collected * 5 < (meadow.Length + ridge.Length) * CellsPerSite)
                return false;
            machine = MachineStage.Ringing;
            return true;
        }

        internal bool OrderScythe()
        {
            if (Owns(Purchase.Scythe) || scytheDelivery != ScytheDelivery.None || coins < Cost(Purchase.Scythe))
                return false;
            coins -= Cost(Purchase.Scythe);
            scytheDelivery = ScytheDelivery.Ordered;
            return true;
        }

        internal bool ReceiveScythe()
        {
            if (scytheDelivery != ScytheDelivery.AtDoor)
                return false;
            scytheDelivery = ScytheDelivery.None;
            parcelPose = default;
            unlocked[(int)Purchase.Scythe] = true;
            return true;
        }

        internal bool Cut(int plot, int index, int cell)
        {
            if (!PlotOpen(plot) || Cell(Plot(plot)[index], cell) != Crop.Standing)
                return false;
            SetCell(plot, index, cell, Crop.Cut);
            return true;
        }

        internal bool Gather(int plot, int index, int cell, bool toTrailer = false)
        {
            if (!PlotOpen(plot) || !(toTrailer ? progress.CanFillTrailer : CanGather)
                || Cell(Plot(plot)[index], cell) != Crop.Cut)
                return false;
            SetCell(plot, index, cell, Crop.Collected);
            if (toTrailer)
                progress.trailerWheat++;
            else
            {
                carried++;
                tool = Stowed;
            }
            totalHarvested++;
            return true;
        }

        internal bool Pack(Product product)
        {
            if (!CanPickUp)
                return false;
            int index = (int)product;
            int amount = Math.Min(stock[index], product == Product.Wheat ? Capacity : 8);
            if (amount <= 0)
                return false;
            packedProduct = product;
            packed = amount;
            stock[index] -= amount;
            tool = Stowed;
            return true;
        }

        internal void Unpack()
        {
            stock[(int)packedProduct] += packed;
            packed = 0;
        }

        internal int Unload()
        {
            int amount = carried;
            carried = 0;
            stock[(int)Product.Wheat] += amount;
            if (amount > 0) progress.Mark(FarmMilestone.Stored);
            return amount;
        }

        internal void UnloadTrailer()
        {
            int amount = Math.Min(progress.trailerWheat, int.MaxValue - Stock(Product.Wheat));
            stock[(int)Product.Wheat] += amount;
            progress.trailerWheat -= amount;
            if (amount > 0) progress.Mark(FarmMilestone.Stored);
        }

        internal int LoadWheelbarrow()
        {
            if (!Owns(Purchase.Wheelbarrow) || !HasHandWheat)
                return 0;
            bool armful = carried > 0;
            int amount = Math.Min(armful ? carried : packed,FarmWheelbarrow.Capacity-wheelbarrowWheat);
            if (armful)
                carried -= amount;
            else
                packed -= amount;
            wheelbarrowWheat += amount;
            return amount;
        }

        internal int UnloadWheelbarrow()
        {
            if (!Owns(Purchase.Wheelbarrow))
                return 0;
            int amount = Math.Min(wheelbarrowWheat,int.MaxValue-Stock(Product.Wheat));
            wheelbarrowWheat -= amount;
            stock[(int)Product.Wheat] += amount;
            if (amount > 0)
                progress.Mark(FarmMilestone.Stored);
            return amount;
        }

        internal bool CanBuy(Purchase purchase) => purchase != Purchase.Scythe && !Owns(purchase) && coins >= Cost(purchase)
            && (purchase != Purchase.Bakery || Owns(Purchase.Mill));

        internal bool Buy(Purchase purchase)
        {
            if (!CanBuy(purchase))
                return false;
            coins -= Cost(purchase);
            unlocked[(int)purchase] = true;
            if (purchase == Purchase.Ridge) progress.Mark(FarmMilestone.Ridge);
            return true;
        }

        internal int Produce(Product output, bool all)
        {
            Product input;
            int quantity;
            switch (output)
            {
                case Product.Bundle when Owns(Purchase.Twine):
                    input = Product.Wheat;
                    quantity = 6 * CellsPerSite;
                    break;
                case Product.Flour when Owns(Purchase.Mill):
                    input = Product.Wheat;
                    quantity = 4 * CellsPerSite;
                    break;
                case Product.Bread when Owns(Purchase.Bakery):
                    input = Product.Flour;
                    quantity = 1;
                    break;
                default:
                    return 0;
            }

            int batches = stock[(int)input] / quantity;
            if (!all)
                batches = Math.Min(1, batches);
            stock[(int)input] -= batches * quantity;
            stock[(int)output] += batches;
            if (batches > 0)
                progress.Mark(output == Product.Bundle ? FarmMilestone.Tied :
                    output == Product.Flour ? FarmMilestone.Milled : FarmMilestone.Baked);
            if (output == Product.Bread)
                totalBaked += batches;
            return batches;
        }
    }
}
