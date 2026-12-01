using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmTractor
    {
        private readonly GameObject[] mowerExtensions = new GameObject[2], mowerEnds = new GameObject[3];
        private GameObject steeringLinkage, steeringAssist, wheelGrips, wrappedWheel;

        private static Transform EquipmentGroup(Transform parent, string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent,false);
            return group;
        }

        private static void AddCutterTooth(MeshDraft blades, float x, Color knife)
        {
            Color edge = FarmWorld.Hex(0xc3bfb3);
            Vector3 a = new Vector3(x-.049f,.022f,.086f), b = new Vector3(x+.049f,.022f,.086f);
            Vector3 tip = new Vector3(x,.007f,.233f);
            blades.Triangle(a,tip,b,knife);
            blades.Triangle(a,a-Vector3.up*.027f,tip,edge);
            blades.Triangle(tip,b-Vector3.up*.027f,b,edge*.88f);
            blades.Triangle(a-Vector3.up*.027f,b-Vector3.up*.027f,tip,Iron);
            blades.Bicone(new Vector3(x,.056f,.037f),Vector3.up*.009f,.019f,Iron*.82f);
        }

        private void BuildMowerEquipment(FarmWorld world)
        {
            const float extension = CutterHalfWidth * FarmProgress.MowerWidthStep;
            Color lighterSteel = FarmWorld.Hex(0x9d9e91);
            for (int rank = 0; rank <= 2; rank++)
            {
                Transform ends = EquipmentGroup(mower,"Cutter end guards " + rank);
                mowerEnds[rank] = ends.gameObject;
                float edge = 1.133f + rank*extension;
                foreach (float side in new[] {-1f,1f})
                {
                    var guard = world.Box(ends,"Red end guard",new Vector3(side*edge,.045f,.059f),
                        new Vector3(.119f,.126f,.263f),rank==2 ? ChippedEnamel : Enamel);
                    guard.localEulerAngles = new Vector3(-13f,0,side*14f);
                    world.Box(ends,"End guard wear strip",new Vector3(side*(edge+.015f),-.008f,.061f),
                        new Vector3(.106f,.024f,.247f),DarkEnamel);
                    if (rank == 2)
                        BuildCropDivider(world,ends,side*edge);
                }
                if (rank == 0)
                    continue;

                Transform section = EquipmentGroup(mower,"Bolted cutter extensions " + rank);
                mowerExtensions[rank-1] = section.gameObject;
                float seam = 1.165f + (rank-1)*extension;
                var blades = new MeshDraft();
                foreach (float side in new[] {-1f,1f})
                {
                    world.Box(section,"Extended cutter spine",new Vector3(side*(seam+extension*.5f),.021f,0),
                        new Vector3(extension,.081f,.13f),Iron);
                    world.Box(section,"Guide rail extension",new Vector3(side*(seam+extension*.5f),.006f,.071f),
                        new Vector3(extension,.025f,.075f),lighterSteel);
                    world.Box(section,"Bolted splice plate",new Vector3(side*seam,.069f,0),
                        new Vector3(.21f,.028f,.148f),rank==1 ? DarkEnamel : Enamel);
                    for (int tooth = 0; tooth < 2; tooth++)
                    {
                        AddCutterTooth(blades,side*(seam-.007f+tooth*.128f),lighterSteel);
                        blades.Bicone(new Vector3(side*(seam-.061f+tooth*.12f),.086f,-.020f),
                            Vector3.up*.012f,.026f,Brass);
                    }
                }
                world.ColoredMesh(section,"Additional knives and bolt heads",blades);
            }
        }

        private static void BuildCropDivider(FarmWorld world, Transform ends, float x)
        {
            Transform foot = world.Box(ends,"Curved skimmer base",new Vector3(x,-.027f,.137f),
                new Vector3(.09f,.033f,.30f),Iron);
            foot.localEulerAngles = new Vector3(-8f,0,0);
            var divider = new MeshDraft();
            Vector3 Guide(float t) => new Vector3(x,.04f+.34f*(1f-t)*(1f-t),.44f*t-.073f);
            divider.Tube(Guide,t=>new Vector2(Mathf.Lerp(.053f,.009f,t),Mathf.Lerp(.029f,.010f,t)),
                Vector3.right,16,8,ChippedEnamel);
            world.ColoredMesh(ends,"Raised crop divider",divider);
            world.Box(ends,"Divider heel and bracket",new Vector3(x,.14f,-.05f),new Vector3(.099f,.24f,.105f),DarkEnamel);
        }

        private void BuildSteeringEquipment(FarmWorld world)
        {
            Transform linkage = EquipmentGroup(Body,"Reinforced front steering linkage");
            steeringLinkage = linkage.gameObject;
            foreach (float side in new[] {-1f,1f})
            {
                world.Box(linkage,"Braced steering knuckle",new Vector3(side*.48f,.439f,.922f),
                    new Vector3(.098f,.137f,.16f),DarkEnamel);
                Transform collar = world.Primitive(PrimitiveType.Cylinder,linkage,"Bronze tie rod end",
                    new Vector3(side*.435f,.477f,.975f),new Vector3(.083f,.043f,.083f),Brass).transform;
                collar.localEulerAngles = Vector3.forward*18f*side;
            }
            var rod = new MeshDraft();
            rod.Tube(t=>new Vector3(Mathf.Lerp(-.45f,.45f,t),.475f+.030f*Mathf.Sin(t*Mathf.PI),.987f),
                t=>Vector2.one*.025f,Vector3.up,12,10,FarmWorld.Hex(0x8c8d7f));
            world.ColoredMesh(linkage,"Forged cross link and rod ends",rod);

            Transform assist = EquipmentGroup(Body,"Assisted steering and ballast");
            steeringAssist = assist.gameObject;
            Transform piston = world.Primitive(PrimitiveType.Cylinder,assist,"Steering assist cylinder",
                new Vector3(-.12f,.473f,1.05f),new Vector3(.097f,.18f,.097f),Iron).transform;
            piston.localEulerAngles = Vector3.forward*90f;
            Transform ram = world.Primitive(PrimitiveType.Cylinder,assist,"Bright actuator rod",
                new Vector3(.205f,.473f,1.05f),new Vector3(.045f,.151f,.045f),FarmWorld.Hex(0xa6a59a)).transform;
            ram.localEulerAngles = Vector3.forward*90f;
            var hoses = new MeshDraft();
            for (int hose = 0; hose < 2; hose++)
            {
                float x = -.16f-hose*.065f;
                hoses.Tube(t=>new Vector3(x-.11f*Mathf.Sin(t*Mathf.PI),.49f+.31f*t,1.06f-.26f*t),
                    t=>Vector2.one*.017f,Vector3.forward,16,8,Rubber);
            }
            world.ColoredMesh(assist,"Steering pump hoses",hoses);
            for (int i = -2; i <= 2; i++)
            {
                Color iron = FarmWorld.Hex(i % 2 == 0 ? 0x7d7054 : 0x71664e);
                world.Box(assist,"Stacked cast front counterweight",new Vector3(i*.114f,.55f,1.438f),
                    new Vector3(.107f,.205f,.118f),iron);
            }
            world.Box(assist,"Ballast retaining rail",new Vector3(0,.565f,1.504f),new Vector3(.58f,.036f,.029f),DarkEnamel);

            Transform grips = EquipmentGroup(steeringFace,"Leather steering grips");
            wheelGrips = grips.gameObject;
            var leather = new MeshDraft();
            for (int side = 0; side < 2; side++)
            {
                float start = -.54f + side*Mathf.PI;
                leather.Tube(t=>SteeringRim(start+t*1.08f,.184f,.003f),t=>new Vector2(.025f,.023f),
                    Vector3.up,18,10,FarmWorld.Hex(0x8b6246));
            }
            world.ColoredMesh(grips,"Pair of stitched grip panels",leather);
            Transform wrap = EquipmentGroup(steeringFace,"Full leather rim and brass collar");
            wrappedWheel = wrap.gameObject;
            var rim = new MeshDraft();
            rim.Tube(t=>SteeringRim(t*2f*Mathf.PI,.184f,.004f),t=>new Vector2(.027f,.024f),
                Vector3.up,48,10,FarmWorld.Hex(0x775641),true);
            for (int i = 0; i < 36; i++)
            {
                float a = i*Mathf.PI/18f;
                Vector3 stitch = SteeringRim(a,.168f,.023f);
                rim.Bicone(stitch,(SteeringRim(a+.023f,.168f,.025f)-stitch),.0037f,FarmWorld.Hex(0xc4a077));
            }
            world.ColoredMesh(wrap,"Leather rim with visible stitching",rim);
            world.Primitive(PrimitiveType.Cylinder,wrap,"Raised brass centre cap",
                Vector3.up*.034f,new Vector3(.106f,.009f,.106f),Brass);
        }

        private static Vector3 SteeringRim(float angle, float radius, float height) =>
            new Vector3(Mathf.Cos(angle)*radius,height,Mathf.Sin(angle)*radius);

        private void ShowMowerEquipment(int rank)
        {
            for (int i = 0; i < mowerExtensions.Length; i++)
                mowerExtensions[i].SetActive(i < rank);
            for (int i = 0; i < mowerEnds.Length; i++)
                mowerEnds[i].SetActive(i == rank);
        }

        private void ShowSteeringEquipment(int rank)
        {
            steeringLinkage.SetActive(rank >= 1);
            steeringAssist.SetActive(rank >= 2);
            wheelGrips.SetActive(rank == 1);
            wrappedWheel.SetActive(rank >= 2);
        }
    }
}
