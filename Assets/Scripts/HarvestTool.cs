using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal sealed class HarvestTool
    {
        private readonly Transform pivot;
        private readonly Transform boxAnchor;
        internal const int OverlayLayer = 30;
        private readonly GameObject sickle, scythe;
        private readonly Transform[] held = new Transform[4];
        private float heldScale;
        private float timeLeft, swingDuration;
        private int equipped;

        internal HarvestTool(Camera worldCamera, FarmWorld world)
        {
            worldCamera.cullingMask &= ~(1 << OverlayLayer);
            GameObject cameraObject = new GameObject("Tool camera");
            cameraObject.transform.SetParent(worldCamera.transform, false);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Depth;
            camera.depth = worldCamera.depth + 1;
            camera.fieldOfView = 50;
            camera.nearClipPlane = .03f;
            camera.farClipPlane = 4;
            camera.cullingMask = 1 << OverlayLayer;
            camera.allowHDR = false;
            pivot = new GameObject("Tool pivot").transform;
            pivot.SetParent(cameraObject.transform, false);
            boxAnchor = new GameObject("Held box position").transform;
            boxAnchor.SetParent(cameraObject.transform,false);
            boxAnchor.SetLocalPositionAndRotation(new Vector3(0,-.415f,1.14f),Quaternion.Euler(12f,-7f,0f));

            sickle = new GameObject("Sickle");
            sickle.transform.SetParent(pivot, false);
            world.Craft.Sickle(sickle.transform);
            

            scythe = new GameObject("Scythe");
            scythe.transform.SetParent(pivot, false);
            world.Craft.Scythe(scythe.transform);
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

            foreach (Transform part in pivot.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer = OverlayLayer;
            foreach (Renderer part in pivot.GetComponentsInChildren<Renderer>(true))
            {
                part.shadowCastingMode = ShadowCastingMode.Off;
                part.receiveShadows = false;
            }
            Equip(0);
            Pose(0, 0, false);
        }

        internal void Equip(int tool)
        {
            if (equipped != tool)
                timeLeft = 0f;
            equipped = tool;
            sickle.SetActive(tool == 0);
            scythe.SetActive(tool == 1);
        }

        internal void ShowOverlay(bool visible) => pivot.parent.GetComponent<Camera>().enabled = visible;
        internal void HoldBox(FarmBox box) => box.Hold(boxAnchor);

        internal void Swing(float duration)
        {
            swingDuration = duration;
            timeLeft = duration;
        }

        internal void Pose(float seconds, float delta, bool walking)
        {
            timeLeft = Mathf.Max(0f, timeLeft - delta);
            float phase = timeLeft > 0 ? 1f - timeLeft / swingDuration : 0f;
            float step = walking ? Mathf.Sin(seconds * 10f) * .009f : Mathf.Sin(seconds * 1.4f) * .003f;
            boxAnchor.localPosition = new Vector3(0,-.415f+step*.84f,1.14f);
            if (equipped == 0)
                SicklePose(phase, step);
            else if (equipped == 1)
                ScythePose(phase, step);
        }

        private void SicklePose(float phase,float step)
        {
            Vector3 rest = new Vector3(.365f,-.245f,.69f);
            Vector3 ready = new Vector3(.64f,-.355f,.92f);
            Vector3 release = new Vector3(-.065f,-.438f,.73f);
            Quaternion resting = Quaternion.Euler(62f,24f,-13f);
            Quaternion reaching = Quaternion.Euler(76f,30f,-20f);
            Quaternion cutting = Quaternion.Euler(78f,15f,-37f);
            if (phase < .22f)
            {
                float t = Mathf.SmoothStep(0f,1f,phase/.22f);
                pivot.localPosition = Vector3.Lerp(rest,ready,t) + Vector3.up*step;
                pivot.localRotation = Quaternion.Slerp(resting,reaching,t);
            }
            else if (phase < .64f)
            {
                float t = Mathf.SmoothStep(0f,1f,(phase-.22f)/.42f);
                Vector3 move = Vector3.Lerp(ready,release,t);
                move.z += Mathf.Sin(t*Mathf.PI)*.17f;
                move.y -= Mathf.Sin(t*Mathf.PI)*.074f;
                pivot.localPosition = move;
                pivot.localRotation = Quaternion.Slerp(reaching,cutting,t);
            }
            else
            {
                float t = Mathf.SmoothStep(0f,1f,(phase-.64f)/.36f);
                pivot.localPosition = Vector3.Lerp(release,rest,t) + Vector3.up * (.085f*Mathf.Sin(t*Mathf.PI)+step);
                pivot.localRotation = Quaternion.Slerp(cutting,resting,t);
            }
        }

        private void ScythePose(float phase,float step)
        {
            float reach = Mathf.Sin(phase*Mathf.PI);
            float sweep = Mathf.Sin(phase*Mathf.PI*2f)*reach;
            pivot.localPosition=new Vector3(.67f-reach*.51f+sweep*.14f,-.59f+step-reach*.07f,1.15f+reach*.24f);
            pivot.localRotation=Quaternion.Euler(11f+reach*45f,-8f-sweep*47f,-13f+reach*28f);
        }

        internal void ShowCargo(FarmState state,float seconds,float delta,bool walking)
        {
            int product = state.carried > 0 ? 0 : state.packed > 0 ? (int)state.packedProduct : -1;
            int units = state.carried > 0 ? state.carried : state.packed;
            float fullness = Mathf.Sqrt(Mathf.Clamp01(units/(float)(product==0?FarmState.MaxHandCapacity:8)));
            float scale = product < 0 ? 0f : Mathf.Lerp(.43f,1.17f,fullness);
            if (heldScale <= 0f && product >= 0)
                heldScale=scale*.7f;
            heldScale=Mathf.Lerp(heldScale,scale,1f-Mathf.Exp(-18f*delta));
            for(int i=0;i<held.Length;i++)
                if(held[i].gameObject.activeSelf!=(product==i))
                    held[i].gameObject.SetActive(product==i);
            if(product>=0)
            {
                held[product].localScale=Vector3.one*heldScale;
                float bob = walking ? Mathf.Sin(seconds*10f)*.012f : 0f;
                held[product].localPosition=new Vector3(-.25f-fullness*.055f,Mathf.Lerp(-.275f,-.405f,fullness)+bob,.87f);
            }
        }
    }
}
