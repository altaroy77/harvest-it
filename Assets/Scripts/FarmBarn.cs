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

            BarnSiding(barn, left, gateLeft, low, BarnEave, front, 521);
            BarnSiding(barn, gateRight, right, low, BarnEave, front, 587);
            BarnSiding(barn, gateLeft, gateRight, BarnGateHeight, BarnEave, front, 613);
            BarnSiding(barn, left, right, low, BarnEave, back, 645, -1);
            Transform west = Group(barn, "West wall", new Vector3(left, 0, 0));
            Transform east = Group(barn, "Workshop wall", new Vector3(right, 0, 0));
            west.localRotation = east.localRotation = Quaternion.Euler(0, -90f, 0);
            BarnSiding(west, back, -8.13f, low, BarnEave, 0, 661);
            BarnSiding(west, -8.13f, -6.75f, low, 3.64f, 0, 663);
            BarnSiding(west, -8.13f, -6.75f, 4.38f, BarnEave, 0, 665);
            BarnSiding(west, -6.75f, -4.18f, low, BarnEave, 0, 669);
            BarnSiding(west, -4.18f, -2.80f, low, 1.99f, 0, 683);
            BarnSiding(west, -4.18f, -2.80f, 2.95f, BarnEave, 0, 691);
            BarnSiding(west, -2.80f, front, low, BarnEave, 0, 699);
            BarnSideWindow(west, -3.49f, 2.47f, .96f);
            BarnSideWindow(west, -7.44f, 4.01f, .74f);
            float hallLeft = FarmPlan.WorkshopJoin - FarmPlan.WorkshopPassage;
            float hallRight = FarmPlan.WorkshopJoin + FarmPlan.WorkshopPassage;
            BarnSiding(east, back, hallLeft, low, BarnEave, 0, 703, -1);
            BarnSiding(east, hallRight, front, low, BarnEave, 0, 727, -1);
            BarnSiding(east, hallLeft, hallRight, 2.26f, BarnEave, 0, 743, -1);
            foreach (float x in new[] { left, right })
                foreach (float z in new[] { back, front })
                {
                    float sx = x == left ? -1f : 1f, sz = z == back ? -1f : 1f;
                    float y = (BarnEave + low) * .5f;
                    BuildingBox(barn, "Painted corner post", new Vector3(x + sx*.045f, y, z + sz*.045f),
                        new Vector3(.24f, BarnEave - low, .24f), BarnTrim, BuildingFinish.BarnPaint);
                    BuildingBox(barn, "Interior corner timber", new Vector3(x - sx*.154f, y, z - sz*.154f),
                        new Vector3(.178f,BarnEave-low,.178f), BarnTimber, BuildingFinish.Timber);
                }

            BarnEntrance(barn, gateLeft, gateRight);
            BarnRoof(barn);
            BarnLoft(barn);
            DressBarnStructure(barn);
            DressBarnStorage(barn);
            DressBarnFamilyStorage(barn);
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
            if (!FarmPlan.OnBarnRamp(position))
                return false;
            Physics.SyncTransforms();
            if (!Physics.Raycast(new Vector3(position.x,barnFloorY + .36f,position.z), Vector3.down,
                out RaycastHit ramp, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            height = ramp.point.y;
            return true;
        }

        internal Vector3 ParkedTractorPosition(Vector3 position, Vector3 bay, out bool relocated)
        {
            relocated = false;
            if (!FarmPlan.InBarn(position,.95f))
                return FarmLandscape.OnGround(position);
            position.y = TryBarnSupport(position,out float ground) ? ground : FarmLandscape.Height(position.x,position.z);
            Physics.SyncTransforms();
            relocated = Physics.CheckCapsule(position + Vector3.up*.92f,position + Vector3.up*.98f,.85f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            return relocated ? FarmLandscape.OnGround(bay) : position;
        }

        private void BarnSiding(Transform wall, float start, float end, float bottom, float top, float face, int seed, int outward = 1,
            bool interior = true)
        {
            int count = Mathf.CeilToInt((end - start) / .31f);
            float pitch = (end - start) / count, height = top - bottom, center = (bottom + top) * .5f;
            for (int i = 0; i < count; i++)
            {
                float x = start + (i + .5f) * pitch;
                float profile = Mathf.Round(9f * WheatField.Noise(i, seed)) / 9f;
                Color paint = Color.Lerp(BarnRed, BarnRedShade, profile * .38f);
                bool splice = interior && height > 2.4f && WheatField.Noise(i,seed+164) > .91f;
                if (splice)
                {
                    float split = height * (.20f + WheatField.Noise(i,seed+27) * .18f);
                    BuildingBox(wall,"Scarf-repaired siding foot",new Vector3(x,bottom + split*.5f,face),
                        new Vector3(pitch,split-.008f,.16f),Color.Lerp(paint,Hex(0x92644c),.46f),BuildingFinish.BarnPaint);
                    BuildingBox(wall,"Old siding above the splice",new Vector3(x,bottom + (height+split)*.5f,face),
                        new Vector3(pitch,height-split-.004f,.16f),paint,BuildingFinish.BarnPaint);
                }
                else
                    BuildingBox(wall, "Painted vertical siding", new Vector3(x, center, face),
                        new Vector3(pitch, height, .16f), paint, BuildingFinish.BarnPaint);
                if (i > 0)
                    BuildingBox(wall, "Raised seam batten", new Vector3(x - pitch * .5f, center, face + outward * .085f),
                        new Vector3(.045f, height, .031f), Color.Lerp(paint, BarnRedShade, .19f), BuildingFinish.BarnPaint);
                if (interior)
                    BuildingBox(wall,"Unpainted inner face of the siding",new Vector3(x,center,face-outward*.086f),
                        new Vector3(pitch-.006f,height,.019f),Color.Lerp(BarnInnerBoard,BarnOldWood,profile*.55f),BuildingFinish.BarnWood);
            }
            BoxCollider barrier = wall.gameObject.AddComponent<BoxCollider>();
            barrier.center = new Vector3((start + end) * .5f, center, face);
            barrier.size = new Vector3(end - start, height, .16f);
        }

        private void BarnSideWindow(Transform west, float center, float height, float opening)
        {
            float half = opening * .5f;
            Transform frame = Group(west, "West daylight window", new Vector3(center, height, 0));
            foreach (float x in new[] { -.689f, .689f })
                BuildingBox(frame, "Window jamb", new Vector3(x, 0, 0), new Vector3(.137f, opening+.075f, .24f),
                    BarnTrim, BuildingFinish.Timber, true);
            BuildingBox(frame, "Drip cap", Vector3.up * (half+.022f), new Vector3(1.58f, .10f, .31f),
                BarnTrim, BuildingFinish.Timber, true);
            BuildingBox(frame, "Weathered sill", -Vector3.up * (half+.004f), new Vector3(1.61f, .108f, .40f),
                BarnTrim, BuildingFinish.Timber, true);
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
                BuildingBox(barn, "Cream gate jamb", new Vector3(jamb + side * .06f, (BarnGateHeight + low) * .5f, front + .09f),
                    new Vector3(.14f, BarnGateHeight - low, .15f), BarnTrim, BuildingFinish.Timber);
                Transform leaf = Group(barn, "Open sliding gate", new Vector3(jamb + side * (panel * .5f + .11f), low + .044f, front + .19f));
                BarnSiding(leaf, -panel * .5f, panel * .5f, 0, 3.13f, 0, 763 + side, interior:false);
                foreach (float x in new[] { -panel * .5f + .049f, panel * .5f - .049f })
                {
                    BuildingBox(leaf, "Gate stile", new Vector3(x, 1.57f, .093f), new Vector3(.097f, 3.14f, .073f),
                        BarnTrim, BuildingFinish.BarnPaint);
                    BarnGateHanger(leaf,x);
                }
                foreach (float y in new[] { .052f, 1.58f, 3.08f })
                    BuildingBox(leaf, "Gate rail", new Vector3(0, y, .096f), new Vector3(panel, .103f, .074f),
                        BarnTrim, BuildingFinish.BarnPaint);
                for (int i = 0; i < 2; i++)
                {
                    float y = .10f + i * 1.52f;
                    BarnBeam(leaf,"Diagonal gate brace",new Vector3(-panel * .45f,y,.099f),
                        new Vector3(panel * .45f,y+1.43f,.099f),.076f,BarnTrim,BuildingFinish.BarnPaint);
                    BarnBeam(leaf,"Diagonal gate brace",new Vector3(panel * .45f,y,.099f),
                        new Vector3(-panel * .45f,y+1.43f,.099f),.076f,BarnTrim,BuildingFinish.BarnPaint);
                }
                BarnGatePull(leaf,-side*.89f);
            }
            BuildingBox(barn, "Gate lintel", new Vector3(mid, BarnGateHeight + .066f, front + .052f),
                new Vector3(right - left + .33f, .186f, .27f), BarnTrim, BuildingFinish.Timber);
            BuildingBox(barn, "Sliding iron rail", new Vector3(mid, BarnGateHeight + .043f, front + .36f),
                new Vector3((right - left) * 2f + .56f, .056f, .06f), BarnIron,BuildingFinish.BarnIron);

            float outerZ = FarmPlan.BarnRampEnd;
            float soil = FarmLandscape.Height(barn.position.x + mid, barn.position.z + outerZ) - barn.position.y;
            var inner = new Vector3(mid, low - .056f, front - .03f);
            var outer = new Vector3(mid, soil - .035f, outerZ);
            Transform pivot = Group(barn, "Loading ramp", (inner + outer) * .5f);
            pivot.localRotation = Quaternion.LookRotation(outer - inner);
            float length = Vector3.Distance(inner, outer), width = 2f * FarmPlan.BarnGateHalf;
            BuildingBox(pivot, "Ramp backing", Vector3.zero, new Vector3(width, .1f, length),
                BarnTimber, BuildingFinish.Timber, true);
            for (int i = 0; i < 16; i++)
                BuildingBox(pivot, "Weathered ramp plank", new Vector3((i - 7.5f) * width / 16f, .035f, 0),
                    new Vector3(width / 16f - .009f, .043f, length),
                    Color.Lerp(BarnBoards, BarnTimber, WheatField.Noise(i, 790) * .60f), BuildingFinish.BarnWood);
        }

        private void BarnRoof(Transform barn)
        {
            float left = FarmPlan.BarnLeft, right = FarmPlan.BarnRight, mid = FarmPlan.BarnMid;
            float back = FarmPlan.BarnBack, front = FarmPlan.BarnFront, ridgeY = BarnPeak;
            float half = (right - left) * .5f, fall = (ridgeY - BarnEave) / half;
            float overhang = .55f, reach = half + overhang;
            float roofZ = (back + front) * .5f, roofDepth = front - back + 1.08f;
            Color roof = Hex(0x544e4c), roofEdge = Hex(0x3e3d3c);
            var gables = new MeshDraft();
            var innerGables = new MeshDraft();
            foreach (float face in new[] { back, front })
            {
                float direction = face == front ? 1f : -1f;
                float z = face + direction*.083f;
                for (int i = 0; i < 48; i++)
                {
                    float a = Mathf.Lerp(left, right, i / 48f), b = Mathf.Lerp(left, right, (i + 1) / 48f);
                    float heightA = ridgeY - Mathf.Abs(a - mid) * fall, heightB = ridgeY - Mathf.Abs(b - mid) * fall;
                    Color paint = Color.Lerp(BarnRed, BarnRedShade, WheatField.Noise(i, face == front ? 807 : 810) * .41f);
                    void Board(float bottom,float topA,float topB)
                    {
                        Vector3 lowerA = new Vector3(a,bottom,z), lowerB = new Vector3(b,bottom,z);
                        Vector3 upperA = new Vector3(a,topA,z), upperB = new Vector3(b,topB,z);
                        if (face == front)
                            gables.Quad(lowerA,lowerB,upperB,upperA,paint);
                        else
                            gables.Quad(lowerB,lowerA,upperA,upperB,paint);
                        Vector3 inner = Vector3.back*(direction*.148f);
                        Color bare = Color.Lerp(BarnInnerBoard,BarnOldWood,WheatField.Noise(i,819)*.66f);
                        if (face == front)
                            innerGables.Quad(lowerB+inner,lowerA+inner,upperA+inner,upperB+inner,bare);
                        else
                            innerGables.Quad(lowerA+inner,lowerB+inner,upperB+inner,upperA+inner,bare);
                    }
                    if (i>=22 && i<26)
                    {
                        Board(BarnEave-.025f,5.235f,5.235f);
                        Board(6.465f,heightA,heightB);
                    }
                    else
                        Board(BarnEave-.025f,heightA,heightB);
                }
            }
            Paint(ColoredMesh(barn, "Painted gable boards", gables),Color.white,BuildingFinish.BarnPaint,true);
            Paint(ColoredMesh(barn,"Bare inner gable boards",innerGables),Color.white,BuildingFinish.BarnWood,true);

            foreach (int side in new[] { -1, 1 })
            {
                Transform slope = Group(barn, "Pitched roof", new Vector3(mid, ridgeY, roofZ));
                slope.localRotation = Quaternion.Euler(0, 0, -side * Mathf.Atan(fall) * Mathf.Rad2Deg);
                float span = reach * Mathf.Sqrt(1f + fall * fall);
                BuildingBox(slope, "Dark timber roof deck", new Vector3(side * span * .5f, 0, 0),
                    new Vector3(span, .17f, roofDepth), Hex(0x655549), BuildingFinish.Timber, true);
                for (int i = 0; i < 11; i++)
                {
                    float pitch = span / 11f;
                    BuildingBox(slope, "Lapped roofing course", new Vector3(side * (i + .5f) * pitch, .084f, 0),
                        new Vector3(pitch + .011f, .052f, roofDepth - .012f),
                        Color.Lerp(roof, roofEdge, WheatField.Noise(i + 11 * side, 829) * .38f), BuildingFinish.Shingles);
                }
                foreach (float end in new[] { -roofDepth * .5f, roofDepth * .5f })
                    BuildingBox(slope, "Cream bargeboard", new Vector3(side * span * .499f, -.041f, end),
                        new Vector3(span + .021f, .218f, .122f), BarnTrim, BuildingFinish.Timber);
                BuildingBox(slope, "Eave fascia", new Vector3(side * (span - .034f), -.084f, 0),
                    new Vector3(.119f, .232f, roofDepth), BarnTrim, BuildingFinish.Timber);
            }
            Box(barn, "Folded ridge cap", new Vector3(mid, ridgeY + .082f, roofZ), new Vector3(.30f, .13f, roofDepth + .11f), roofEdge);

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
            foreach (float z in new[] { back + .28f, LoftEdge, -1.32f, front - .28f })
            {
                bool raised = z <= LoftEdge;
                float tie = raised ? 5.69f : 4.32f;
                float span = raised ? (right-left)*(peak-tie)/(peak-BarnEave) : right-left-.14f;
                BuildingBox(barn, "Timber tie beam", new Vector3(mid, tie, z), new Vector3(span, .25f, .25f),
                    BarnTimber, BuildingFinish.Timber, true);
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
            floor.center = new Vector3(mid,deck,(edge+back)*.5f);
            floor.size = new Vector3(right-left-.18f,.14f,depth);
            BuildingBox(barn,"Heavy loft rim joist",new Vector3(mid,deck-.15f,edge),new Vector3(right-left-.20f,.29f,.20f),
                BarnTimber,BuildingFinish.BarnWood,true);
            BarnDecking(barn,left+.18f,right-.18f,back,edge,LoftSurface,.14f,33,850);
            for (int i = 0; i < 14; i++)
                BuildingBox(barn, "Joist beneath the loft", new Vector3(left + .46f + i * 1.01f, deck - .11f, (edge + back) * .5f),
                    new Vector3(.112f, .192f, depth), BarnTimber, BuildingFinish.Timber);
            foreach (float x in new[] { -9.76f, -.58f, 2.85f })
                BuildingBox(barn, "Loft bearing post", new Vector3(x, 1.69f, edge - .19f), new Vector3(.235f, 3.19f, .23f),
                    BarnTimber, BuildingFinish.Timber, true);
            BuildLoftLadder(barn);
            FurnishLoft(barn);

            var pulley = Group(barn, "Hayloft block and tackle", new Vector3(mid+.62f,5.57f,edge+.26f));
            foreach (float z in new[] { -.09f, .09f })
            {
                Transform cheek = Primitive(PrimitiveType.Cylinder, pulley, "Cast pulley cheek", new Vector3(0,-.27f,z),
                    new Vector3(.29f,.033f,.29f), BarnIron).transform;
                cheek.localRotation = Quaternion.Euler(90f,0,0);
            }
            Box(pulley,"Hanging iron strap",new Vector3(0,-.135f,0),new Vector3(.113f,.28f,.082f),BarnIron);
            Beam(pulley,"Fastened hemp rope",new Vector3(-.12f,-.27f,-.007f),new Vector3(-.12f,-2.36f,-.007f),.029f,Hex(0xa7885d));
            Beam(pulley,"Return of the hemp rope",new Vector3(.12f,-.27f,-.007f),new Vector3(.12f,-.70f,-.007f),.029f,Hex(0xb09570));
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
