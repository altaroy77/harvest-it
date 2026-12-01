using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private const float BarnRoofFall = (BarnPeak-BarnEave)/((FarmPlan.BarnRight-FarmPlan.BarnLeft)*.5f);
        private const float BarnTieHeight = 5.69f, TieSection = .28f, RafterSection = .25f, KingPostWidth = .248f;
        private const float EndGirtY = 4.408f, EndGirtHeight = .186f;
        private const float EavePlateY = 4.022f, EavePlateHeight = .181f;
        private const float LoftBoardThickness = .14f, LoftJoistHeight = .164f, LoftRimWidth = .29f;

        private Transform FittedBarnBeam(Transform barn,string name,Vector2 start,Vector2 end,float z,
            Vector2 section,Vector2 startFace,Vector2 endFace,Color tint)
        {
            Vector2 axis = (end-start).normalized;
            Vector2 across = new Vector2(axis.y,-axis.x);
            // Both shoulders are cut on the faces of the timbers that receive the ends.
            float Cut(Vector2 normal) => -Vector2.Dot(normal,across)/Vector2.Dot(normal,axis);
            Vector2 center = (start+end)*.5f;
            Transform timber = ShapedBarnTimber(barn,name,new Vector3(center.x,center.y,z),
                new Vector3(section.x,Vector2.Distance(start,end),section.y),tint,BuildingFinish.BarnWood,
                edgeWear:.25f,endSlopes:new Vector2(Cut(startFace),Cut(endFace)));
            timber.localRotation = Quaternion.FromToRotation(Vector3.up,axis);
            return timber;
        }

        private void BarnJoineryPeg(Transform barn,float x,float y,float z,float depth,float radius)
        {
            Color wood = Hex(0x9c7951);
            foreach (float side in new[] {-1f,1f})
            {
                var peg = new MeshDraft();
                peg.TurnedProfile(new[] {
                    new Vector2(-.023f,radius*.85f),new Vector2(.002f,radius),
                    new Vector2(.005f,radius*.81f),new Vector2(.005f,.0004f),
                    new Vector2(-.023f,.0004f)
                },Vector3.forward*side,9,wood);
                Transform end = ColoredMesh(barn,"Faceted end of a hardwood drawbore peg",peg);
                end.localPosition = new Vector3(x,y,z+side*depth*.5f);
                Paint(end,Color.white,BuildingFinish.BarnWood,true,quietWoodGrain:true);
            }
        }

        private void FrameBarnSideWindow(Transform frame,Rect opening)
        {
            const float jamb = .108f, inset = -.154f, depth = .135f;
            float half = opening.height*.5f;
            float jambX = opening.width*.5f+jamb*.5f+.009f;
            foreach (float side in new[] {-1f,1f})
                ShapedBarnTimber(frame,"Rough window jamb",new Vector3(side*jambX,0,inset),
                    new Vector3(jamb,opening.height+.018f,depth),BarnOldWood,BuildingFinish.BarnWood,edgeWear:.25f);
            foreach (float side in new[] {-1f,1f})
                ShapedBarnTimber(frame,side > 0 ? "Rough window header" : "Rough timber window sill",
                    new Vector3(0,side*(half+.062f),inset),new Vector3(jambX*2f+jamb,.108f,depth),
                    BarnOldWood,BuildingFinish.BarnWood,edgeWear:.25f);
        }

        private void BuildBarnWallFrame(Transform barn)
        {
            const float left = FarmPlan.BarnLeft, right = FarmPlan.BarnRight, mid = FarmPlan.BarnMid;
            const float back = FarmPlan.BarnBack, front = FarmPlan.BarnFront;
            const float plateBottom = EavePlateY-EavePlateHeight*.5f;
            const float girtBottom = EndGirtY-EndGirtHeight*.5f;
            const float setback = .169f, sillY = .178f, sillDepth = .176f, sillTop = sillY+sillDepth*.5f;

            void SidePlate(float x,float from,float to)
            {
                ShapedBarnTimber(barn,"Eaves plate seated on the wall studs",new Vector3(x,EavePlateY,(from+to)*.5f),
                    new Vector3(.184f,EavePlateHeight,to-from),BarnOldWood,BuildingFinish.BarnWood,edgeWear:.25f);
            }
            void Stud(string name,float x,float z,float bottom,float top)
            {
                ShapedBarnTimber(barn,name,new Vector3(x,(bottom+top)*.5f,z),
                    new Vector3(.152f,top-bottom,.152f),BarnTimber,BuildingFinish.BarnWood,edgeWear:.25f);
            }

            foreach (float z in new[] {-8.66f,-6.50f,-5.17f,-4.46f,-2.55f,-1.27f,1.19f})
            {
                Stud("West wall stud tenoned into the sill",left+setback,z,sillTop-.002f,plateBottom+.002f);
                if (z < -1f)
                    Stud("East wall stud beneath the eaves plate",right-setback,z,FarmPlan.BarnFloor,plateBottom+.002f);
            }
            SidePlate(left+setback,back+.20f,BarnLoftWindow.xMin-.107f);
            SidePlate(left+setback,BarnLoftWindow.xMax+.107f,front-.20f);
            SidePlate(right-setback,back+.20f,front-.20f);

            foreach (float x in new[] {-9.31f,-6.49f,-3.80f,-1.24f,1.54f})
                Stud("Rear wall stud between the sill and top girt",x,back+setback,sillTop-.002f,girtBottom+.002f);
            foreach (float side in new[] {-1f,1f})
                Stud("Gate post beneath the front girt",mid+side*(FarmPlan.BarnGateHalf+.097f),front-setback,
                    FarmPlan.BarnFloor,girtBottom+.002f);

            ShapedBarnTimber(barn,"West timber sill rail",new Vector3(left+setback,sillY,(back+front)*.5f),
                new Vector3(sillDepth,sillDepth,front-back-.478f),BarnOldWood,BuildingFinish.BarnWood,edgeWear:.25f);
            ShapedBarnTimber(barn,"Rear timber sill rail",new Vector3(mid,sillY,back+setback),
                new Vector3(right-left-.478f,sillDepth,sillDepth),BarnOldWood,BuildingFinish.BarnWood,edgeWear:.25f);
        }

        private static float BarnRafterY(float x) =>
            BarnPeak-.454f-Mathf.Abs(x-FarmPlan.BarnMid)*BarnRoofFall;

        private static float BarnRafterUnderside(float x,float height) =>
            BarnRafterY(x)-height*.5f*Mathf.Sqrt(1f+BarnRoofFall*BarnRoofFall);

        private void BuildBarnRoofFrame(Transform barn)
        {
            const float mid = FarmPlan.BarnMid, back = FarmPlan.BarnBack, front = FarmPlan.BarnFront;
            const float purlinOffset = .218f, purlinHeight = .208f;
            const float kingTop = BarnPeak-purlinOffset-purlinHeight*.5f+.002f;
            float roofAngle = Mathf.Atan(BarnRoofFall)*Mathf.Rad2Deg;
            foreach (float x in new[] {-9.5f,-7.77f,-5.64f,mid,-1.86f,.27f,2.0f})
            {
                float y = BarnPeak-Mathf.Abs(x-mid)*BarnRoofFall-purlinOffset;
                Transform purlin = ShapedBarnTimber(barn,"Longitudinal purlin bearing on the rafters",
                    new Vector3(x,y,(back+front)*.5f),new Vector3(.143f,purlinHeight,front-back-.204f),
                    BarnOldWood,BuildingFinish.BarnWood,edgeWear:.3f);
                purlin.localRotation = Quaternion.Euler(0,0,x == mid ? 0f : Mathf.Sign(mid-x)*roofAngle);
            }

            foreach (float z in new[] {(back+LoftEdge)*.5f,LoftEdge})
            {
                const float halfPost = KingPostWidth*.5f;
                const float kingBottom = BarnTieHeight+TieSection*.5f;
                float tieReach = (BarnRafterUnderside(mid,RafterSection)-BarnTieHeight)/BarnRoofFall+.004f;
                Vector2 left = new Vector2(mid-tieReach,BarnTieHeight), right = new Vector2(mid+tieReach,BarnTieHeight);
                Transform tie = FittedBarnBeam(barn,"Raised tie beam fitted between the principal rafters",left,right,z,
                    Vector2.one*TieSection,new Vector2(-BarnRoofFall,1f),new Vector2(BarnRoofFall,1f),BarnTimber);
                tie.gameObject.AddComponent<MeshCollider>().sharedMesh = tie.GetComponent<MeshFilter>().sharedMesh;
                ShapedBarnTimber(barn,"King post shouldered onto the tie beam",
                    new Vector3(mid,(kingTop+kingBottom)*.5f,z),
                    new Vector3(KingPostWidth,kingTop-kingBottom,.265f),BarnOldWood,BuildingFinish.BarnWood,edgeWear:.25f);
                BarnJoineryPeg(barn,mid-.032f,BarnTieHeight+.066f,z,TieSection,.013f);
                BarnJoineryPeg(barn,mid+.046f,BarnTieHeight-.014f,z,TieSection,.012f);

                foreach (float side in new[] {-1f,1f})
                {
                    float postFace = mid+side*(halfPost-.001f), strutSeat = mid+side*1.73f;
                    AddBarnRafter(barn,z,side,halfPost,RafterSection,.267f);
                    Vector2 shoulder = new Vector2(postFace,6.11f);
                    Vector2 seat = new Vector2(strutSeat,BarnRafterUnderside(strutSeat,RafterSection)+.002f);
                    FittedBarnBeam(barn,"Roof strut fitted into the king post and rafter",shoulder,seat,z,
                        new Vector2(.152f,.171f),Vector2.right,new Vector2(side*BarnRoofFall,1f),BarnTimber);
                    BarnJoineryPeg(barn,mid+side*.078f,6.133f,z,.265f,.012f);
                    BarnJoineryPeg(barn,strutSeat+side*.042f,seat.y+.081f,z,.267f,.0115f);
                    float pinX = mid+side*(tieReach+.081f);
                    BarnJoineryPeg(barn,pinX,BarnRafterY(pinX),z,.267f,.013f);
                    BarnJoineryPeg(barn,mid+side*(halfPost+.077f),BarnRafterY(mid+side*(halfPost+.077f))+.023f,z,.267f,.013f);
                }
            }

            FrameBarnGable(barn,back+.179f);
            FrameBarnGable(barn,front-.179f);
        }

        private void AddBarnRafter(Transform barn,float z,float side,float halfPost,float section,float depth)
        {
            const float mid = FarmPlan.BarnMid, halfSpan = (FarmPlan.BarnRight-FarmPlan.BarnLeft)*.5f;
            float foot = mid+side*(halfSpan-.088f);
            float head = mid+side*(halfPost-.001f);
            FittedBarnBeam(barn,"Principal rafter with plumb cut ends",
                new Vector2(foot,BarnRafterY(foot)),new Vector2(head,BarnRafterY(head)),z,
                new Vector2(section,depth),Vector2.right,Vector2.right,BarnTimber);
        }

        private void FrameBarnGable(Transform barn,float z)
        {
            const float mid = FarmPlan.BarnMid, left = FarmPlan.BarnLeft, right = FarmPlan.BarnRight;
            const float rafter = .175f, depth = .166f, jambWidth = .154f;
            const float girtTop = EndGirtY+EndGirtHeight*.5f;
            float sill = BarnGableOpening.yMin-.088f, head = BarnGableOpening.yMax+.088f;
            float jamb = BarnGableOpening.width*.5f+jambWidth*.5f+.029f;
            ShapedBarnTimber(barn,"Gable girt joining the corner timbers",
                new Vector3(mid,EndGirtY,z),new Vector3(right-left-.475f,EndGirtHeight,depth),
                BarnOldWood,BuildingFinish.BarnWood,edgeWear:.25f);
            foreach (float y in new[] {sill,head})
                ShapedBarnTimber(barn,y == sill ? "Hayloft vent sill fitted between the jambs" : "Hayloft vent header fitted between the jambs",
                    new Vector3(mid,y,z),new Vector3(jamb*2f-jambWidth+.002f,.144f,depth),
                    BarnRepairWood,BuildingFinish.BarnWood,edgeWear:.25f);
            foreach (float side in new[] {-1f,1f})
            {
                AddBarnRafter(barn,z,side,0f,rafter,depth);
                float x = mid+side*jamb;
                FittedBarnBeam(barn,"Gable jamb cut to the underside of the rafter",
                    new Vector2(x,girtTop-.002f),new Vector2(x,BarnRafterUnderside(x,rafter)+.002f),z,
                    new Vector2(jambWidth,depth),Vector2.up,new Vector2(side*BarnRoofFall,1f),BarnTimber);
                BarnJoineryPeg(barn,x,sill+.017f,z,depth,.0105f);
                BarnJoineryPeg(barn,x,head-.016f,z,depth,.0105f);
            }
            foreach ((float bottom,float top) in new[] {(girtTop-.002f,sill-.070f),(head+.070f,BarnRafterUnderside(mid,rafter)+.005f)})
                ShapedBarnTimber(barn,"Short gable stud outside the vent opening",
                    new Vector3(mid,(bottom+top)*.5f,z),new Vector3(.118f,top-bottom,.147f),
                    BarnTimber,BuildingFinish.BarnWood,edgeWear:.25f);
        }

        private void BuildBarnLoftFraming(Transform barn,float loftMid)
        {
            const float left = FarmPlan.BarnLeft, right = FarmPlan.BarnRight, mid = FarmPlan.BarnMid;
            const float low = FarmPlan.BarnFloor, back = FarmPlan.BarnBack;
            const float deckUnderside = LoftSurface-LoftBoardThickness;
            const float joistBottom = deckUnderside-LoftJoistHeight;
            const float rimZ = LoftEdge-LoftRimWidth*.5f, beamHeight = .28f;
            const float rimTop = deckUnderside+.002f, rimBottom = rimTop-.31f;

            const float joistBack = back+.236f, joistFront = LoftEdge-LoftRimWidth+.002f;
            ShapedBarnTimber(barn,"Rear floor ledger pegged into the wall studs",
                new Vector3(mid,joistBottom-.095f,back+.331f),new Vector3(right-left-.47f,.194f,.20f),
                BarnOldWood,BuildingFinish.BarnWood,edgeWear:.25f);
            foreach (float x in new[] {-9.31f,-6.49f,-3.80f,-1.24f,1.54f})
                BarnJoineryPeg(barn,x,joistBottom-.084f,back+.331f,.20f,.014f);
            for (int i = 0; i < 14; i++)
                ShapedBarnTimber(barn,"Loft joist seated on its bearings",
                    new Vector3(left+.46f+i*1.01f,(joistBottom+deckUnderside)*.5f+.001f,(joistBack+joistFront)*.5f),
                    new Vector3(.112f,LoftJoistHeight,joistFront-joistBack),BarnTimber,BuildingFinish.BarnWood,edgeWear:.25f);

            BuildLoftBearing(barn,loftMid,joistBottom+.002f-beamHeight,beamHeight,false);
            BuildLoftBearing(barn,rimZ,rimBottom,rimTop-rimBottom,true);
            ShapedBarnTimber(barn,"Sistered repair timber seated on the loft rim",
                new Vector3(-3.85f,2.973f,LoftEdge+.032f),new Vector3(3.90f,.232f,.068f),
                BarnRepairWood,BuildingFinish.BarnWood,edgeWear:.25f);
            foreach (float x in new[] {-5.63f,-4.56f,-3.1f,-2.06f})
            {
                Box(barn,"Square washer drawn against the loft repair",
                    new Vector3(x,2.97f,LoftEdge+.071f),new Vector3(.061f,.063f,.013f),BarnIron);
                BarnFastener(barn,new Vector3(x,2.97f,LoftEdge+.078f),.021f);
            }
        }

        private void BuildLoftBearing(Transform barn,float z,float soffit,float height,bool rim)
        {
            const float postWidth = .235f, postDepth = .245f;
            const float mid = FarmPlan.BarnMid, floor = FarmPlan.BarnFloor;
            float top = soffit+.002f;
            ShapedBarnTimber(barn,rim ? "Heavy pegged loft rim beam" : "Crossbeam bearing the loft joists",
                new Vector3(mid,soffit+height*.5f,z),
                new Vector3(FarmPlan.BarnRight-FarmPlan.BarnLeft-.35f,height,LoftRimWidth),
                BarnTimber,BuildingFinish.BarnWood,true,edgeWear:.25f);
            foreach (float x in rim ? new[] {-9.76f,-.58f,2.85f} : new[] {-9.76f,2.85f})
            {
                ShapedBarnTimber(barn,"Loft bearing post seated against the crossbeam",
                    new Vector3(x,(top+floor)*.5f,z),new Vector3(postWidth,top-floor,postDepth),
                    BarnTimber,BuildingFinish.BarnWood,true,edgeWear:.25f);
                float side = x < mid ? 1f : -1f;
                Vector2 heel = new Vector2(x+side*(postWidth*.5f-.002f),soffit-.47f);
                Vector2 seat = new Vector2(x+side*.68f,top);
                FittedBarnBeam(barn,"Knee brace with fitted shoulders at the post and loft beam",heel,seat,z,
                    new Vector2(.137f,.161f),Vector2.right,Vector2.up,BarnOldWood);
                BarnJoineryPeg(barn,x+side*.065f,heel.y+.026f,z,postDepth,.013f);
                BarnJoineryPeg(barn,seat.x-side*.043f,soffit+.064f,z,LoftRimWidth,.013f);
                BarnJoineryPeg(barn,x,soffit+.108f,z,LoftRimWidth,.016f);
            }
        }
    }
}
