using UnityEngine;

namespace WheatHarvest
{
    public sealed partial class HarvestGame
    {
        private static readonly float[] DropAngles = { 0f, -39f, 39f, -78f, 78f, 180f };
        private const string ClearHandsHint = "G  Освободить руки";
        private string dropHint;
        private float dropHintUntil;

        private void SetTool(int tool)
        {
            if (farm.tool == tool || (tool == 1 && !farm.Owns(Purchase.Scythe)))
                return;
            if (!ReleaseHandLoad())
                return;
            dragged = null;
            farm.tool = tool;
            SyncHandTool();
            Save();
        }

        private void SyncHandTool()
        {
            handTool.Equip(farm.tool);
        }

        private void StowTool()
        {
            if (farm.tool == FarmState.Stowed)
                return;
            farm.tool = FarmState.Stowed;
            SyncHandTool();
        }

        private void BeginDrag(Rigidbody body)
        {
            if (body == null || !farm.CanPickUp)
                return;
            StowTool();
            dragged = body;
            body.WakeUp();
            Save();
        }

        private string BoxHint(FarmUse use)
        {
            if (farm.heldBox != HandBox.None)
                return null;
            if (!farm.CanPickUp)
                return ClearHandsHint;
            return use.Action == FarmAction.Parcel ? "E  Взять посылку    F  Потянуть" : "E  Взять ящик    F  Потянуть";
        }

        private bool TakeBox(FarmBox box)
        {
            if (box == null || !farm.CanPickUp || dragged != null
                || (box.Kind == HandBox.ScytheParcel && farm.scytheDelivery != ScytheDelivery.AtDoor))
                return false;
            StowTool();
            farm.heldBox = box.Kind;
            handTool.HoldBox(box);
            sound.Store(false);
            return true;
        }

        private void UnpackHandParcel()
        {
            if (farm.heldBox != HandBox.ScytheParcel || !farm.ReceiveScythe())
                return;
            world.SupplyRun.Parcel.RemoveFromHands();
            farm.heldBox = HandBox.None;
            sound.Store(false);
            SetTool(1);
        }

        private bool CanTakeLoose(LooseCrop crop) => crop != null
            && (crop.product == Product.Wheat ? farm.CanGather : farm.CanPickUp);

        private void GatherCrop(Vector3 ground)
        {
            if (world.Gather(ground) == 0)
                return;
            SyncHandTool();
            sound.Gather();
        }

        private void TakeCrop(FarmUse use)
        {
            LooseCrop crop = use.Crop;
            if (!CanTakeLoose(crop))
                return;
            StowTool();
            if (crop.product == Product.Wheat)
            {
                int amount = Mathf.Min(farm.Capacity-farm.carried,crop.units);
                farm.carried += amount;
                crop.units -= amount;
            }
            else
            {
                farm.packedProduct = crop.product;
                farm.packed = crop.units;
                crop.units = 0;
            }
            if (crop.units == 0)
                world.CollectCrop(use);
            else
                use.transform.localScale=Vector3.one*FarmWorld.LooseCropScale(crop);
            sound.Gather();
        }

        private void Drop()
        {
            if (dragged != null || (farm.CanPickUp && farm.tool == FarmState.Stowed) || !ReleaseHandLoad())
                return;
            StowTool();
            Save();
        }

        private bool CanReachLoadingShelf(Transform shelf) =>
            farm.heldBox == HandBox.Crate && (shelf.position-view.transform.position).sqrMagnitude <= 1.49f*1.49f;

        private bool SetCrateOnLoadingShelf(Transform shelf)
        {
            if (!CanReachLoadingShelf(shelf))
                return false;
            FarmBox box = world.HeldBox(HandBox.Crate);
            Vector3 position = shelf.position+Vector3.up*(box.HalfSize.y+.011f);
            if (Physics.CheckBox(position,box.HalfSize,shelf.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                return CannotDrop("Освободи полку");
            box.Release(position,shelf.rotation,Vector3.zero);
            farm.heldBox = HandBox.None;
            sound.Store(false);
            return true;
        }

        private bool ReleaseHandLoad()
        {
            dropHint = null;
            if (farm.heldBox != HandBox.None)
            {
                FarmBox box = world.HeldBox(farm.heldBox);
                if (!FindDropPose(box.HalfSize,out Vector3 position,out Quaternion rotation))
                    return CannotDrop("Найди место для ящика");
                box.Release(position,rotation,rotation*Vector3.forward*.18f);
                farm.heldBox = HandBox.None;
                sound.Store(false);
            }
            else if (farm.HasGoods)
            {
                Product product = farm.carried > 0 ? Product.Wheat : farm.packedProduct;
                if (farm.drops.Count >= FarmState.MaxDrops)
                    return CannotDrop("Подбери часть урожая с земли");
                var crop = new LooseCrop
                {
                    product = product,
                    units = farm.carried > 0 ? farm.carried : farm.packed
                };
                if (!FindDropPose(world.DropClearance(crop),out Vector3 position,out Quaternion rotation))
                    return CannotDrop("Найди место для урожая");
                crop.position = position;
                crop.rotation = rotation * (product==Product.Wheat ? Quaternion.Euler(9f,0f,7f) : Quaternion.Euler(29f,0f,17f));
                farm.carried = 0;
                farm.packed = 0;
                world.SpawnCrop(crop,true);
                sound.Gather();
            }
            return true;
        }

        private bool CannotDrop(string hint)
        {
            dropHint = hint;
            dropHintUntil = Time.unscaledTime+1.6f;
            return false;
        }

        private string ReticleHint(float now,out bool showDrop)
        {
            showDrop = false;
            if (dropHint != null && now < dropHintUntil)
                return dropHint;
            showDrop = dragged == null && !farm.CanPickUp;
            if (farm.heldBox == HandBox.ScytheParcel)
                return "E  Распаковать косу";
            return showDrop && prompt == ClearHandsHint ? null : prompt;
        }

        private bool FindDropPose(Vector3 halfSize,out Vector3 position,out Quaternion rotation)
        {
            Vector3 from = player.transform.position + Vector3.up*.83f;
            foreach (float angle in DropAngles)
            {
                rotation = Quaternion.Euler(0,yaw+angle,0);
                Vector3 direction = rotation * Vector3.forward;
                const float reach = .82f;
                position = from + direction * reach;
                if (Physics.Raycast(from,direction,reach,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    continue;
                if (!Physics.CheckBox(position,halfSize,rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    return true;
            }
            position = default;
            rotation = default;
            return false;
        }
    }
}
