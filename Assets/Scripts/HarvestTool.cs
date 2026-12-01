using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal sealed class HarvestTool
    {
        private readonly Camera camera;
        private readonly Transform eye;
        private readonly Transform pivot;
        private readonly Transform boxAnchor;
        private static readonly Quaternion CrateYaw = Quaternion.Euler(0f,-7f,0f);
        private static readonly Quaternion ParcelTilt = Quaternion.Euler(12f,-7f,0f);
        private const float SickleReadyPhase = .20f, SickleDrawEnd = .66f;
        private const float SickleContactPhase = (SickleReadyPhase + SickleDrawEnd) * .5f;
        private const float ScytheContactPhase = .40f / .98f;
        internal const int OverlayLayer = 30;
        private readonly GameObject sickle, scythe;
        private readonly Transform[] held = new Transform[4];
        private readonly Mesh[] wheatArmfuls;
        private readonly MeshFilter heldWheat;
        private float heldScale;
        private float swingElapsed, swingDuration;
        private Vector2 toolSway;
        private int equipped = FarmState.Stowed;
        internal Camera OverlayCamera => camera;

        internal HarvestTool(Camera worldCamera, FarmWorld world)
        {
            worldCamera.cullingMask &= ~(1 << OverlayLayer);
            eye = worldCamera.transform;
            GameObject cameraObject = new GameObject("Tool camera");
            cameraObject.transform.SetParent(eye, false);
            camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Depth;
            camera.depth = worldCamera.depth + 1;
            camera.nearClipPlane = .03f;
            camera.farClipPlane = 4;
            camera.cullingMask = 1 << OverlayLayer;
            camera.allowHDR = false;
            pivot = new GameObject("Tool pivot").transform;
            pivot.SetParent(cameraObject.transform, false);
            boxAnchor = new GameObject("Held box position").transform;
            boxAnchor.SetParent(cameraObject.transform,false);
            boxAnchor.SetLocalPositionAndRotation(new Vector3(0,-.415f,1.14f),ParcelTilt);

            sickle = new GameObject("Sickle");
            sickle.transform.SetParent(pivot, false);
            world.Craft.Sickle(sickle.transform);

            scythe = new GameObject("Scythe");
            scythe.transform.SetParent(pivot, false);
            scythe.transform.localScale = Vector3.one * 1.30f;
            world.Craft.Scythe(scythe.transform);
            wheatArmfuls = world.WheatArmfuls;
            for (int i=0;i<held.Length;i++)
            {
                held[i]=world.ParcelModel(cameraObject.transform,(Product)i,"Carried crop");
                held[i].localPosition=new Vector3(-.25f,-.41f,.84f);
                held[i].localRotation=Quaternion.Euler(18f,-13f,19f);
                foreach(Transform part in held[i].GetComponentsInChildren<Transform>(true))
                    part.gameObject.layer=OverlayLayer;
                foreach(Renderer part in held[i].GetComponentsInChildren<Renderer>(true))
                {
                    part.shadowCastingMode=ShadowCastingMode.Off;
                    part.receiveShadows=false;
                }
                held[i].gameObject.SetActive(false);
            }
            heldWheat=held[(int)Product.Wheat].GetComponent<MeshFilter>();
            heldWheat.sharedMesh=wheatArmfuls[0];
            heldWheat.transform.localRotation=Quaternion.Euler(17f,-12f,16f);

            foreach (Transform part in pivot.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = OverlayLayer;
            foreach (Renderer part in pivot.GetComponentsInChildren<Renderer>(true))
            {
                part.shadowCastingMode = ShadowCastingMode.Off;
                part.receiveShadows = false;
            }
            Equip(0);
        }

        internal void Equip(int tool)
        {
            if (equipped == tool)
                return;
            equipped = tool;
            sickle.SetActive(tool == 0);
            scythe.SetActive(tool == 1);
            camera.fieldOfView = tool == 1 ? 70f : 50f;
            CancelSwing();
        }

        internal void ShowOverlay(bool visible) => camera.enabled = visible;

        internal void MatchWorldProjection(Camera view,bool inspection) =>
            camera.fieldOfView = inspection ? view.fieldOfView : equipped == 1 ? 70f : 50f;

        internal void HoldBox(FarmBox box)
        {
            if (box.Kind == HandBox.Crate)
                KeepCrateLevel();
            else
                boxAnchor.localRotation = ParcelTilt;
            box.Hold(boxAnchor);
        }

        internal void KeepCrateLevel() => boxAnchor.rotation = eye.parent.rotation * CrateYaw;

        internal void Swing(float duration)
        {
            swingElapsed = 0f;
            swingDuration = duration;
        }

        internal void CancelSwing()
        {
            swingDuration = 0f;
            PoseTool(0f);
        }

        internal bool Pose(float seconds, float delta, bool walking, Vector3 localVelocity, bool grounded)
        {
            float phase = 0f;
            bool contact = false;
            if (swingDuration > 0f)
            {
                float previous = swingElapsed / swingDuration;
                swingElapsed += delta;
                phase = Mathf.Clamp01(swingElapsed / swingDuration);
                float contactPhase = equipped == 0 ? SickleContactPhase : ScytheContactPhase;
                contact = previous < contactPhase && phase >= contactPhase;
                if (phase == 1f)
                    swingDuration = 0f;
            }
            float step = walking ? Mathf.Sin(seconds * 10f) * .009f : Mathf.Sin(seconds * 1.4f) * .003f;
            boxAnchor.localPosition = new Vector3(0,-.415f+step*.84f,1.14f);
            float air = grounded ? 0f : Mathf.Clamp(localVelocity.y / 5.45f, -1f, 1f);
            float side = Mathf.Clamp(localVelocity.x, -5.35f, 5.35f);
            Vector2 drift = new Vector2(step * 1.65f - side * .004f + air * .009f, step * .64f - air * .023f);
            toolSway = Vector2.Lerp(toolSway, drift, 1f - Mathf.Exp(-14f * delta));
            PoseTool(phase);
            return contact;
        }

        private void PoseTool(float phase)
        {
            if (equipped == 0)
                SicklePose(phase);
            else if (equipped == 1)
                ScythePose(phase);
        }

        private void SicklePose(float phase)
        {
            Vector3 rest = new Vector3(.365f,-.245f,.69f);
            Quaternion resting = Quaternion.Euler(62f,24f,-13f);
            Vector3 ready = new Vector3(.439f,-.230f,.846f);
            Quaternion reaching = Quaternion.Euler(66f,32f,-9f);
            Vector3 release = new Vector3(-.233f,-.271f,.775f);
            Quaternion drawn = Quaternion.Euler(70f,-28f,-33f);
            Vector3 position;
            Quaternion rotation;
            if (phase < SickleReadyPhase)
            {
                float t = Mathf.SmoothStep(0f,1f,phase/SickleReadyPhase);
                position = Vector3.Lerp(rest,ready,t);
                rotation = Quaternion.Slerp(resting,reaching,t);
            }
            else if (phase < SickleDrawEnd)
            {
                float t = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(SickleReadyPhase,SickleDrawEnd,phase));
                position = Vector3.Lerp(ready,release,t) + new Vector3(0f,-.059f,.082f) * Mathf.Sin(t*Mathf.PI);
                rotation = Quaternion.Slerp(reaching,drawn,t);
            }
            else
            {
                float t = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(SickleDrawEnd,1f,phase));
                position = Vector3.Lerp(release,rest,t);
                rotation = Quaternion.Slerp(drawn,resting,t);
            }
            pivot.SetLocalPositionAndRotation(position + (Vector3)toolSway,
                rotation * Quaternion.Euler(0f,0f,-toolSway.x*72f));
        }

        private void ScythePose(float phase)
        {
            const float rest = 15f, ready = 38f, finish = -35f;
            float angle, height, radius;
            if (phase < .18f)
            {
                float t = Mathf.SmoothStep(0f,1f,phase/.18f);
                angle = Mathf.Lerp(rest,ready,t);
                height = Mathf.Lerp(-1.07f,-1.11f,t);
                radius = Mathf.Lerp(1.93f,1.98f,t);
            }
            else if (phase < .68f)
            {
                float t = Mathf.SmoothStep(0f,1f,(phase-.18f)/.50f);
                float reach = Mathf.Sin(t * Mathf.PI);
                angle = Mathf.Lerp(ready,finish,t);
                height = -1.11f - reach * .12f;
                radius = 1.98f + reach * .14f;
            }
            else
            {
                float t = Mathf.SmoothStep(0f,1f,(phase-.68f)/.32f);
                angle = Mathf.Lerp(finish,rest,t);
                height = Mathf.Lerp(-1.11f,-1.07f,t);
                radius = Mathf.Lerp(1.98f,1.93f,t);
            }
            Quaternion arc = Quaternion.AngleAxis(angle + toolSway.x * 64f, Vector3.up);
            Quaternion bodyToView = Quaternion.Inverse(eye.localRotation);
            Vector3 position = arc * new Vector3(.08f, height + toolSway.y * .57f, radius);
            pivot.SetLocalPositionAndRotation(bodyToView * position,
                bodyToView * arc * Quaternion.Euler(114f,0f,3.5f));
        }

        internal void ShowCargo(FarmState state,float seconds,float delta,bool walking)
        {
            int product = state.carried > 0 ? (int)Product.Wheat : state.packed > 0 ? (int)state.packedProduct : -1;
            int units = state.carried > 0 ? state.carried : state.packed;
            for(int i=0;i<held.Length;i++)
                if(held[i].gameObject.activeSelf!=(product==i))
                    held[i].gameObject.SetActive(product==i);
            float bob = walking ? Mathf.Sin(seconds*10f)*.012f : 0f;
            if (product == (int)Product.Wheat)
            {
                Mesh shape = wheatArmfuls[Mathf.Clamp(units,1,wheatArmfuls.Length)-1];
                if (heldWheat.sharedMesh != shape)
                    heldWheat.sharedMesh = shape;
                float narrowView = Mathf.InverseLerp(16f/9f,4f/3f,camera.aspect);
                heldWheat.transform.localPosition = new Vector3(-.228f+.064f*narrowView,-.372f+bob,1.04f+.071f*narrowView);
                heldScale = 0f;
                return;
            }

            float fullness = Mathf.Sqrt(Mathf.Clamp01(units/8f));
            float scale = product < 0 ? 0f : Mathf.Lerp(.43f,1.17f,fullness);
            if (heldScale <= 0f && product >= 0)
                heldScale=scale*.7f;
            heldScale=Mathf.Lerp(heldScale,scale,1f-Mathf.Exp(-18f*delta));
            if(product>=0)
            {
                held[product].localScale=Vector3.one*heldScale;
                held[product].localPosition=new Vector3(-.25f-fullness*.055f,Mathf.Lerp(-.275f,-.405f,fullness)+bob,.87f);
            }
        }
    }
}
