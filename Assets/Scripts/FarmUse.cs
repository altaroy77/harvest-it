using UnityEngine;

namespace WheatHarvest
{
    internal enum FarmAction
    {
        Letter, Store, Pack, Mill, Oven, Tie, Load, Send, Loose, Crate,
        Phone, Hideaway, Shed, Tractor, Catalog, Parcel, Notebook, Wheelbarrow, Ladder, BarnGate, LoadingShelf
    }

    internal sealed class FarmUse : MonoBehaviour
    {
        internal FarmAction Action;
        internal Product Product;
        internal Rigidbody Body;
        internal LooseCrop Crop;
        internal FarmBox Box;
        internal BarnGateLeaf Gate;
    }
}
