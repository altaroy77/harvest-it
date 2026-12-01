using UnityEngine;

namespace WheatHarvest
{
    internal enum FarmAction
    {
        Letter, Store, Pack, Mill, Oven, Tie, Replant, Load, Send, Loose, Crate,
        Phone, Hideaway, Shed, Tractor, Catalog, Parcel, Notebook, Wheelbarrow, Ladder
    }

    internal sealed class FarmUse : MonoBehaviour
    {
        internal FarmAction Action;
        internal Product Product;
        internal int Plot;
        internal Rigidbody Body;
        internal LooseCrop Crop;
        internal FarmBox Box;
    }
}
