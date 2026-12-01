using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private const float BarnEave = 4.52f, BarnPeak = 7.94f, BarnGateHeight = 3.32f;
        private static readonly Color BarnRed = Hex(0xa35443), BarnRedShade = Hex(0x774638);
        private static readonly Color BarnTrim = Hex(0xdcd3bd), BarnIron = Hex(0x414442);
        private static readonly Color BarnTimber = Hex(0x795b43), BarnBoards = Hex(0xa8835f);
        private float barnFloorY;
        private MeshCollider barnRamp;

        private void Barn()
        {
            Vector3 foundation = FarmLandscape.OnGround(FarmPlan.Barn, FarmPlan.BarnBaseOffset);
            Transform barn = Group(root, "Red board-and-batten barn", foundation);
            barnFloorY = foundation.y + FarmPlan.BarnFloor;
            float left = FarmPlan.BarnLeft, right = FarmPlan.BarnRight;
            float back = FarmPlan.BarnBack, front = FarmPlan.BarnFront, mid = FarmPlan.BarnMid;
            float low = FarmPlan.BarnFloor, depth = front - back, width = right - left;
            float gateLeft = mid - FarmPlan.BarnGateHalf, gateRight = mid + FarmPlan.BarnGateHalf;

            float lowest = foundation.y;
            foreach (float x in new[] { left, right, mid })
                foreach (float z in new[] { back, front, (back + front) * .5f })
                    lowest = Mathf.Min(lowest, FarmLandscape.Height(foundation.x + x, foundation.z + z));
            float footing = lowest - foundation.y - .28f;
            BuildingBox(barn, "Stone plinth", new Vector3(mid, (low + footing - .006f) * .5f, (back + front) * .5f),
                new Vector3(width + .05f, low - footing - .006f, depth + .02f), Hex(0x9a8b73), BuildingFinish.Stone, true);
            BarnDecking(barn,left,right,back,front,low + .006f,.046f,43,511);

            BuildBarnCladding(barn,gateLeft,gateRight);
            foreach (float x in new[] { left, right })
                foreach (float z in new[] { back, front })
                {
                    float sx = x == left ? -1f : 1f, sz = z == back ? -1f : 1f;
                    float y = (BarnEave + low) * .5f;
                    ShapedBarnTimber(barn, "Painted corner post", new Vector3(x + sx*.045f, y, z + sz*.045f),
                        new Vector3(.24f, BarnEave - low, .24f), BarnTrim, BuildingFinish.BarnPaint);
                    ShapedBarnTimber(barn, "Interior corner timber", new Vector3(x - sx*.154f, y, z - sz*.154f),
                        new Vector3(.178f,BarnEave-low,.178f), BarnTimber, BuildingFinish.BarnWood);
                }

            BarnEntrance(barn, gateLeft, gateRight);
            BarnRoof(barn);
            BarnLoft(barn);
            DressBarnStructure(barn);
            DressBarnStorage(barn);
            DressBarnFamilyStorage(barn);
            BuildBarnPackingCorner(barn);
            BarnWork(barn, BarnTimber, BarnBoards);
            BuildFarmHub(barn);
        }

        internal BoxPose RaiseBarnProp(BoxPose pose, float clearance)
        {
            if (pose.saved && TryBarnSupport(pose.position,out float ground))
                pose.position.y = Mathf.Max(pose.position.y, ground + clearance);
            return pose;
        }

        private bool TryBarnSupport(Vector3 position, out float height)
        {
            height = barnFloorY;
            if (FarmPlan.InBarn(position))
                return true;
            if (barnRamp == null || !FarmPlan.OnBarnRamp(position))
                return false;
            Physics.SyncTransforms();
            var ray = new Ray(new Vector3(position.x,barnFloorY + .48f,position.z),Vector3.down);
            if (!barnRamp.Raycast(ray,out RaycastHit ramp,1.8f))
                return false;
            height = ramp.point.y;
            return true;
        }

        internal Vector3 ParkedTractorPosition(Vector3 position, Vector3 bay, out bool relocated)
        {
            relocated = false;
            if (!FarmPlan.InBarn(position,.95f) && !FarmPlan.OnBarnRamp(position))
                return FarmLandscape.OnGround(position);
            position.y = TryBarnSupport(position,out float ground) ? ground : FarmLandscape.Height(position.x,position.z);
            Physics.SyncTransforms();
            relocated = Physics.CheckCapsule(position + Vector3.up*.92f,position + Vector3.up*.98f,.85f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            return relocated ? FarmLandscape.OnGround(bay) : position;
        }

        private void BarnGateSiding(Transform gate,float width,int seed)
        {
            int count = Mathf.CeilToInt(width/.31f);
            float pitch = width/count, height = BarnGateLeafHeight;
            for (int i = 0; i < count; i++)
            {
                float x = -width*.5f+(i+.5f)*pitch;
                float profile = Mathf.Round(9f * WheatField.Noise(i, seed)) / 9f;
                Color paint = Color.Lerp(BarnRed, BarnRedShade, profile * .38f);
                ShapedBarnTimber(gate,"Painted vertical siding",new Vector3(x,height*.5f,0),
                    new Vector3(pitch,height,.16f),paint,BuildingFinish.BarnPaint);
            }
            BoxCollider barrier = gate.gameObject.AddComponent<BoxCollider>();
            barrier.center = Vector3.up*(height*.5f);
            barrier.size = new Vector3(width,height,.16f);
        }

        private void BarnSideWindow(Transform west, float center, float height, float opening)
        {
            float half = opening * .5f;
            Transform frame = Group(west, "West daylight window", new Vector3(center, height, 0));
            foreach (float x in new[] { -.689f, .689f })
                ShapedBarnTimber(frame, "Window jamb", new Vector3(x, 0, 0), new Vector3(.137f, opening+.075f, .24f),
                    BarnTrim, BuildingFinish.BarnPaint, true);
            ShapedBarnTimber(frame, "Drip cap", Vector3.up * (half+.022f), new Vector3(1.58f, .10f, .31f),
                BarnTrim, BuildingFinish.BarnPaint, true);
            ShapedBarnTimber(frame, "Weathered sill", -Vector3.up * (half+.004f), new Vector3(1.61f, .108f, .40f),
                BarnTrim, BuildingFinish.BarnPaint, true);
            foreach (float x in new[] { -.235f, .235f })
                BuildingBox(frame, "Narrow mullion", new Vector3(x, 0, .033f), new Vector3(.052f, opening-.05f, .10f),
                    BarnTrim, BuildingFinish.Timber, true);
            BuildingBox(frame, "Sash rail", new Vector3(0, .021f, .033f), new Vector3(1.32f, .063f, .10f),
                BarnTrim, BuildingFinish.Timber);
            foreach (float x in new[] { -.587f, .59f })
                Box(frame, "Old sash fixture", new Vector3(x, -.078f, .098f), new Vector3(.094f, .045f, .022f), BarnIron);
        }

        private void BarnEntrance(Transform barn, float left, float right)
        {
            float front = FarmPlan.BarnFront, mid = FarmPlan.BarnMid, low = FarmPlan.BarnFloor;
            float panel = FarmPlan.BarnGateHalf;
            foreach (int side in new[] { -1, 1 })
            {
                float jamb = side < 0 ? left : right;
                ShapedBarnTimber(barn, "Cream gate jamb", new Vector3(jamb + side * .06f, (BarnGateHeight + low) * .5f, front + .09f),
                    new Vector3(.14f, BarnGateHeight - low, .15f), BarnTrim, BuildingFinish.BarnPaint);
                Transform leaf = Group(barn, "Open sliding gate",
                    new Vector3(jamb + side * (panel * .5f + FarmPlan.BarnGateLeafGap), low + .044f, front + .19f));
                BarnGateSiding(leaf,panel,763+side);
                BarnGateFrame(leaf,panel,side);
                if (side > 0)
                    BuildBarnLetter(leaf);
            }
            ShapedBarnTimber(barn, "Gate lintel", new Vector3(mid, BarnGateHeight + .066f, front + .052f),
                new Vector3(right - left + .33f, .186f, .27f), BarnTrim, BuildingFinish.BarnPaint);
            BuildingBox(barn, "Sliding iron rail", new Vector3(mid, BarnGateHeight + .043f, front + .36f),
                new Vector3((right - left) * 2f + .56f, .056f, .06f), BarnIron,BuildingFinish.BarnIron);

            BuildBarnRamp(barn);
        }

        private void BarnRoof(Transform barn)
        {
            float left = FarmPlan.BarnLeft, right = FarmPlan.BarnRight, mid = FarmPlan.BarnMid;
            float back = FarmPlan.BarnBack, front = FarmPlan.BarnFront, ridgeY = BarnPeak;
            float half = (right - left) * .5f, fall = (ridgeY - BarnEave) / half;
            float overhang = .55f, reach = half + overhang;
            float roofZ = (back + front) * .5f, roofDepth = front - back + 1.08f;
            Color roofEdge = Hex(0x3e3d3c);
            foreach (int side in new[] { -1, 1 })
            {
                Transform slope = Group(barn, "Pitched roof", new Vector3(mid, ridgeY, roofZ));
                slope.localRotation = Quaternion.Euler(0, 0, -side * Mathf.Atan(fall) * Mathf.Rad2Deg);
                float span = reach * Mathf.Sqrt(1f + fall * fall);
                BuildingBox(slope, "Dark timber roof deck", new Vector3(side * span * .5f, 0, 0),
                    new Vector3(span, .17f, roofDepth), Hex(0x655549), BuildingFinish.Timber, true);
                BarnShingleCourses(slope,side,span,roofDepth);
                foreach (float end in new[] { -roofDepth * .5f, roofDepth * .5f })
                    ShapedBarnTimber(slope, "Cream bargeboard", new Vector3(side * span * .499f, -.041f, end),
                        new Vector3(span + .021f, .218f, .122f), BarnTrim, BuildingFinish.BarnPaint);
                ShapedBarnTimber(slope, "Eave fascia", new Vector3(side * (span - .034f), -.084f, 0),
                    new Vector3(.119f, .232f, roofDepth), BarnTrim, BuildingFinish.BarnPaint);
            }
            BarnRidgeCap(barn,new Vector3(mid,ridgeY,roofZ),roofDepth,roofEdge);

            BarnGableWindow(barn, new Vector3(mid, 5.85f, front + .107f));
            BarnGableWindow(barn, new Vector3(mid, 5.85f, back - .107f), true);
        }

        private void BarnGableWindow(Transform barn, Vector3 position, bool reverse = false)
        {
            Transform vent = Group(barn, "Louvered hayloft vent", position);
            if (reverse)
                vent.localRotation = Quaternion.Euler(0, 180f, 0);
            foreach (float y in new[] { -.65f, .65f })
                BuildingBox(vent, "Wide cream casing", new Vector3(0, y, .056f), new Vector3(1.62f, .108f, .158f),
                    BarnTrim, BuildingFinish.Timber);
            foreach (float x in new[] { -.73f, .73f, 0f })
                BuildingBox(vent, "Vertical cream casing", new Vector3(x, 0, .057f), new Vector3(.10f, 1.25f, .129f),
                    BarnTrim, BuildingFinish.Timber);
            for (int i = 0; i < 8; i++)
            {
                Transform louver = BuildingBox(vent, "Angled wooden louver", new Vector3(0, (i - 3.5f) * .145f, .029f),
                    new Vector3(1.37f, .091f, .061f), Hex(0x9d8d71), BuildingFinish.Timber);
                louver.localRotation = Quaternion.Euler(27f, 0, 0);
            }
        }

        private void BarnLoft(Transform barn)
        {
            float mid = FarmPlan.BarnMid, left = FarmPlan.BarnLeft, right = FarmPlan.BarnRight;
            float back = FarmPlan.BarnBack, front = FarmPlan.BarnFront, peak = BarnPeak;
            float loftMid = (back + LoftEdge) * .5f;
            foreach (float z in new[] { back + .28f, loftMid, LoftEdge, front - .28f })
            {
                bool raised = z <= LoftEdge;
                float tie = raised ? 5.69f : 4.32f;
                float span = raised ? (right-left)*(peak-tie)/(peak-BarnEave) : right-left-.14f;
                ShapedBarnTimber(barn, "Timber tie beam", new Vector3(mid, tie, z), new Vector3(span, .25f, .25f),
                    BarnTimber, BuildingFinish.BarnWood, true);
                BarnBeam(barn,"King post",new Vector3(mid,tie,z),new Vector3(mid,peak-.21f,z),.23f,BarnOldWood);
                foreach (float x in new[] { left + .16f, right - .16f })
                {
                    BarnBeam(barn, "Principal rafter", new Vector3(x, BarnEave - .058f, z), new Vector3(mid, peak - .13f, z),
                        .24f,BarnTimber);
                    BarnBeam(barn, "Truss brace", new Vector3(mid, tie+.17f, z),
                        new Vector3(Mathf.Lerp(x, mid, raised ? .69f : .45f), raised ? 6.78f : 5.94f, z),
                        .17f, BarnTimber);
                }
            }

            const float edge = LoftEdge, deck = LoftSurface - .07f;
            float depth = edge - back;
            BoxCollider floor = barn.gameObject.AddComponent<BoxCollider>();
            floor.center = new Vector3(mid,deck,loftMid);
            floor.size = new Vector3(right-left-.18f,.14f,depth);
            ShapedBarnTimber(barn,"Heavy loft rim joist",new Vector3(mid,deck-.15f,edge),new Vector3(right-left-.20f,.29f,.20f),
                BarnTimber,BuildingFinish.BarnWood,true);
            BarnDecking(barn,left+.18f,right-.18f,back,edge,LoftSurface,.14f,33,850);
            for (int i = 0; i < 14; i++)
                ShapedBarnTimber(barn, "Joist beneath the loft", new Vector3(left + .46f + i * 1.01f, deck - .11f, loftMid),
                    new Vector3(.112f, .192f, depth), BarnTimber, BuildingFinish.BarnWood);
            foreach (float z in new[] { loftMid, edge - .19f })
            {
                const float beamHeight = .26f;
                float beamY = deck - .206f - beamHeight * .5f;
                ShapedBarnTimber(barn,"Crossbeam beneath the loft",new Vector3(mid,beamY,z),
                    new Vector3(right-left-.20f,beamHeight,.29f),BarnTimber,BuildingFinish.BarnWood,true);
                float postHeight = beamY - beamHeight * .5f - FarmPlan.BarnFloor;
                ShapedBarnTimber(barn,"Left loft bearing post",new Vector3(-9.76f,FarmPlan.BarnFloor+postHeight*.5f,z),
                    new Vector3(.235f,postHeight,.23f),BarnTimber,BuildingFinish.BarnWood,true);
                ShapedBarnTimber(barn,"Right loft bearing post",new Vector3(2.85f,FarmPlan.BarnFloor+postHeight*.5f,z),
                    new Vector3(.235f,postHeight,.23f),BarnTimber,BuildingFinish.BarnWood,true);
                if (z > loftMid)
                    ShapedBarnTimber(barn,"Loft rim bearing post",new Vector3(-.58f,FarmPlan.BarnFloor+postHeight*.5f,z),
                        new Vector3(.235f,postHeight,.23f),BarnTimber,BuildingFinish.BarnWood,true);
            }
            BuildLoftLadder(barn);
            FurnishLoft(barn);

            BuildBarnHoist(barn,new Vector3(mid,5.65f,edge+.25f));
        }

        private void DressBarnStorage(Transform barn)
        {
            Transform skids = Group(barn,"Empty shipping skids against the back wall",new Vector3(-5.1f,FarmPlan.BarnFloor,-8.14f));
            skids.localRotation = Quaternion.Euler(0,8f,0);
            for (int tier = 0; tier < 3; tier++)
            {
                float y = .123f * tier;
                foreach (float z in new[] { -.42f, .42f })
                    BuildingBox(skids,"Skid runner",new Vector3(0,y+.045f,z),new Vector3(1.30f,.09f,.12f),
                        BarnTimber,BuildingFinish.Timber);
                for (int i = 0; i < 6; i++)
                    BuildingBox(skids,"Skid slat",new Vector3(-.55f+i*.22f,y+.106f,0),
                        new Vector3(.184f,.043f,1.04f),BarnBoards,BuildingFinish.Timber);
            }
            BoxCollider stack = skids.gameObject.AddComponent<BoxCollider>();
            stack.center = new Vector3(0,.18f,0);
            stack.size = new Vector3(1.3f,.37f,1.04f);
            foreach (float z in new[] { -7.66f, -8.37f })
            {
                Transform crate = Group(barn,"Stacked empty produce boxes",new Vector3(2.42f,FarmPlan.BarnFloor,z));
                crate.localRotation = Quaternion.Euler(0,z < -8f ? -6f : 5f,0);
                float height = z < -8f ? .71f : .45f;
                BuildingBox(crate,"Box bottom",new Vector3(0,.041f,0),new Vector3(.88f,.076f,.60f),
                    BarnTimber,BuildingFinish.Timber);
                for (int side = -1; side <= 1; side += 2)
                    for (int row = 0; row < 3; row++)
                    {
                        float y = (row + .5f) * height / 3f;
                        BuildingBox(crate,"Side slat",new Vector3(side*.43f,y,0),new Vector3(.047f,height/3f-.016f,.60f),
                            BarnBoards,BuildingFinish.Timber,true);
                        BuildingBox(crate,"End slat",new Vector3(0,y,side*.285f),new Vector3(.87f,height/3f-.016f,.044f),
                            BarnBoards,BuildingFinish.Timber,true);
                    }
            }
        }
    }
}
