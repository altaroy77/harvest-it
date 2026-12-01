using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal enum HandBox { None, Crate, ScytheParcel }

    [Serializable]
    internal struct BoxPose
    {
        public bool saved;
        public Vector3 position;
        public Quaternion rotation;

        internal bool IsValid() => !saved || (FarmPlan.Playable(position) && float.IsFinite(position.y)
            && float.IsFinite(rotation.x) && float.IsFinite(rotation.y)
            && float.IsFinite(rotation.z) && float.IsFinite(rotation.w)
            && Quaternion.Dot(rotation,rotation) > .5f && Quaternion.Dot(rotation,rotation) < 1.5f);
    }

    internal sealed class FarmBox
    {
        private readonly Rigidbody body;
        private readonly BoxCollider collider;
        private readonly Transform worldParent;
        private readonly Transform[] parts;
        private readonly Renderer[] renderers;
        private readonly CollisionDetectionMode collisionMode;
        private readonly RigidbodyInterpolation interpolation;

        internal HandBox Kind { get; }
        internal Vector3 HalfSize { get; }

        internal FarmBox(Rigidbody body, BoxCollider collider, HandBox kind)
        {
            this.body = body;
            this.collider = collider;
            worldParent = body.transform.parent;
            parts = body.GetComponentsInChildren<Transform>();
            renderers = body.GetComponentsInChildren<Renderer>();
            collisionMode = body.collisionDetectionMode;
            interpolation = body.interpolation;
            Kind = kind;
            HalfSize = collider.size * .5f;
            var use = body.gameObject.AddComponent<FarmUse>();
            use.Action = kind == HandBox.Crate ? FarmAction.Crate : FarmAction.Parcel;
            use.Body = body;
            use.Box = this;
        }

        internal void Hold(Transform anchor)
        {
            body.collisionDetectionMode = CollisionDetectionMode.Discrete;
            body.interpolation = RigidbodyInterpolation.None;
            body.detectCollisions = false;
            collider.enabled = false;
            body.isKinematic = true;
            body.transform.SetParent(anchor,false);
            body.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
            SetPresentation(true);
        }

        internal void Release(Vector3 position, Quaternion rotation, Vector3 velocity)
        {
            body.transform.SetParent(worldParent,false);
            body.transform.SetPositionAndRotation(position,rotation);
            body.isKinematic = false;
            body.position = position;
            body.rotation = rotation;
            body.detectCollisions = true;
            collider.enabled = true;
            body.collisionDetectionMode = collisionMode;
            body.interpolation = interpolation;
            body.linearVelocity = velocity;
            body.angularVelocity = Vector3.zero;
            SetPresentation(false);
            body.WakeUp();
        }

        internal void RemoveFromHands()
        {
            body.gameObject.SetActive(false);
            body.transform.SetParent(worldParent,false);
            SetPresentation(false);
        }

        private void SetPresentation(bool held)
        {
            foreach (Transform part in parts)
                part.gameObject.layer = held ? HarvestTool.OverlayLayer : 0;
            foreach (Renderer part in renderers)
            {
                part.shadowCastingMode = held ? ShadowCastingMode.Off : ShadowCastingMode.On;
                part.receiveShadows = !held;
            }
        }

        internal BoxPose CapturePose()
        {
            Vector3 position = body.position;
            if (!FarmPlan.Playable(position) || position.y < FarmLandscape.Height(position.x,position.z)-4f)
            {
                var at = new Vector3(Mathf.Clamp(position.x,-476f,468f),0,Mathf.Clamp(position.z,-222f,741f));
                position = FarmLandscape.OnGround(at,.65f);
                Release(position,Quaternion.identity,Vector3.zero);
            }
            return new BoxPose { saved=true, position=position, rotation=body.rotation };
        }

        internal void Restore(BoxPose pose)
        {
            if (pose.saved)
                Release(pose.position,pose.rotation,Vector3.zero);
        }
    }
}
