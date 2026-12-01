using System;
using System.Collections.Generic;
using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private const float OuterCladdingFace = .081f, InnerCladdingFace = .0955f;
        private static readonly Rect BarnLowerWindow = Rect.MinMaxRect(-4.18f,1.99f,-2.80f,2.95f);
        private static readonly Rect BarnLoftWindow = Rect.MinMaxRect(-8.13f,3.64f,-6.75f,4.38f);
        private static readonly Rect BarnGableOpening = Rect.MinMaxRect(
            FarmPlan.BarnMid-(FarmPlan.BarnRight-FarmPlan.BarnLeft)/24f,5.235f,
            FarmPlan.BarnMid+(FarmPlan.BarnRight-FarmPlan.BarnLeft)/24f,6.465f);

        private void BuildBarnCladding(Transform barn,float gateLeft,float gateRight)
        {
            const float floor = FarmPlan.BarnFloor, left = FarmPlan.BarnLeft, right = FarmPlan.BarnRight;
            const float back = FarmPlan.BarnBack, front = FarmPlan.BarnFront;
            Transform frontWall = Group(barn,"Continuous front wall and gable",Vector3.forward*front);
            Transform backWall = Group(barn,"Continuous rear wall and gable",Vector3.forward*back);
            CladBarnWall(frontWall,left,right,521,1,true,Rect.MinMaxRect(gateLeft,floor,gateRight,BarnGateHeight),BarnGableOpening);
            CladBarnWall(backWall,left,right,645,-1,true,BarnGableOpening);

            Transform west = Group(barn,"West wall",Vector3.right*left);
            Transform east = Group(barn,"Workshop wall",Vector3.right*right);
            west.localRotation = east.localRotation = Quaternion.Euler(0,-90f,0);
            CladBarnWall(west,back,front,661,1,false,BarnLowerWindow,BarnLoftWindow);
            BarnSideWindow(west,BarnLowerWindow);
            BarnSideWindow(west,BarnLoftWindow);
            const float join = FarmPlan.WorkshopJoin, passage = FarmPlan.WorkshopPassage;
            CladBarnWall(east,back,front,703,-1,false,Rect.MinMaxRect(join-passage,floor,join+passage,2.26f));
        }

        private void CladBarnWall(Transform wall,float from,float to,int seed,int outward,bool gable,params Rect[] openings)
        {
            var outside = new MeshDraft();
            var inside = new MeshDraft();
            float high = gable ? BarnPeak : BarnEave;
            float RoofLine(float x) => gable ? BarnPeak-Mathf.Abs(x-FarmPlan.BarnMid)*BarnRoofFall : BarnEave;
            int count = Mathf.CeilToInt((to-from)/.31f);
            float Seam(int i)
            {
                float x = Mathf.Lerp(from,to,i/(float)count);
                return i==0 || i==count || (gable && i*2==count) ? x : x+(WheatField.Noise(i,seed+7)-.5f)*.037f;
            }
            Vector3 Upper(float x,float limit,float z) => new Vector3(x,Mathf.Min(limit,RoofLine(x)),z);
            void Facet(MeshDraft draft,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,Vector3 normal)
            {
                if (Vector3.Dot(Vector3.Cross(b-a,c-a),normal)>0f) draft.Quad(a,b,c,d,tint);
                else draft.Quad(d,c,b,a,tint);
            }
            void Face(MeshDraft draft,float a,float b,float low,float limit,float z,int normal,Color tint)
            {
                Facet(draft,new Vector3(a,low,z),new Vector3(b,low,z),Upper(b,limit,z),Upper(a,limit,z),tint,Vector3.forward*normal);
            }
            void Side(MeshDraft draft,float edge,float faceX,float low,float limit,float front,float back,int normal,Color tint)
            {
                Facet(draft,new Vector3(edge,low,back),new Vector3(faceX,low,front),Upper(faceX,limit,front),
                    Upper(edge,limit,back),tint,Vector3.right*normal);
            }

            for (int i=0;i<count;i++)
            {
                float seam = Seam(i), a = seam+.0015f, b = Seam(i+1)-.0015f;
                float age = WheatField.Noise(i,seed);
                Color paint = Color.Lerp(BarnRed,BarnRedShade,.38f*age);
                Color bare = Color.Lerp(BarnInnerBoard,BarnOldWood,.52f*age);
                paint.a = bare.a = WheatField.Noise(i,seed+20);
                float back = -outward*(InnerCladdingFace+(WheatField.Noise(i,seed+31)-.5f)*.0025f);
                float front = outward*(OuterCladdingFace+(WheatField.Noise(i,seed+33)-.5f)*.0022f);
                ForSolidWall(a,b,FarmPlan.BarnFloor,high,openings,(x0,x1,low,limit)=>
                {
                    float edge = Mathf.Min(HardEdge,(x1-x0)*.20f);
                    float l = x0==a ? x0+edge : x0, r = x1==b ? x1-edge : x1;
                    Face(inside,l,r,low,limit,back,-outward,bare);
                    Face(outside,l,r,low,limit,front,outward,paint);
                    Side(inside,x0,l,low,limit,back,back+outward*edge,-1,bare*.87f);
                    Side(inside,x1,r,low,limit,back,back+outward*edge,1,bare*.87f);
                    Side(outside,x0,l,low,limit,front,front-outward*edge,-1,paint*.87f);
                    Side(outside,x1,r,low,limit,front,front-outward*edge,1,paint*.87f);
                    // The sides of a column are also the visible end grain in the window reveals.
                    Side(inside,x0,x0,low,limit,back+outward*edge,front-outward*edge,-1,bare*.79f);
                    Side(inside,x1,x1,low,limit,back+outward*edge,front-outward*edge,1,bare*.79f);
                    Facet(inside,new Vector3(x0,low,back),new Vector3(x1,low,back),
                        new Vector3(x1,low,front),new Vector3(x0,low,front),bare*.83f,Vector3.down);
                    Facet(inside,Upper(x0,limit,back),Upper(x1,limit,back),Upper(x1,limit,front),
                        Upper(x0,limit,front),bare*.83f,Vector3.up);
                });
                if (i==0)
                    continue;

                float batten = .024f+.004f*WheatField.Noise(i,seed+64);
                float depth = outward*(OuterCladdingFace+.024f+.005f*WheatField.Noise(i,seed+66));
                ForSolidWall(seam-batten,seam+batten,FarmPlan.BarnFloor+.014f,high,openings,(x0,x1,low,limit)=>
                {
                    Color trim = Color.Lerp(paint,BarnRedShade,.21f);
                    trim.a = WheatField.Noise(i,seed+91);
                    Face(outside,x0,x1,low,limit,depth,outward,trim);
                    Side(outside,x0,x0,low,limit,depth,outward*.077f,-1,trim*.91f);
                    Side(outside,x1,x1,low,limit,depth,outward*.077f,1,trim*.91f);
                });
                ForSolidWall(seam-.010f,seam+.010f,FarmPlan.BarnFloor,high,openings,(x0,x1,low,limit)=>
                    Face(inside,x0,x1,low,limit,-outward*(InnerCladdingFace-.006f),-outward,Hex(0x584532)));
            }
            Paint(ColoredMesh(wall,"Full-height exterior boards and battens",outside),Color.white,BuildingFinish.BarnPaint,true,perBoardGrain:true);
            Paint(ColoredMesh(wall,"Full-height bare interior boards",inside),Color.white,BuildingFinish.BarnWood,true,perBoardGrain:true);

            ForSolidWall(from,to,FarmPlan.BarnFloor,BarnEave,openings,(a,b,low,limit)=>
            {
                var barrier = wall.gameObject.AddComponent<BoxCollider>();
                barrier.center = new Vector3((a+b)*.5f,(low+limit)*.5f,0);
                barrier.size = new Vector3(b-a,limit-low,.16f);
            });
        }

        private static void ForSolidWall(float from,float to,float bottom,float top,Rect[] openings,Action<float,float,float,float> fill)
        {
            var edges = new List<float> {from,to};
            foreach (Rect opening in openings)
            {
                if (opening.xMin>from && opening.xMin<to) edges.Add(opening.xMin);
                if (opening.xMax>from && opening.xMax<to) edges.Add(opening.xMax);
            }
            edges.Sort();
            for (int i = 0; i < edges.Count-1; i++)
            {
                float a=edges[i], b=edges[i+1];
                if (b-a<.0001f) continue;
                float x=(a+b)*.5f, current=bottom;
                foreach (Rect opening in openings)
                {
                    if (x<=opening.xMin || x>=opening.xMax || opening.yMin>=top || opening.yMax<=current)
                        continue;
                    if (opening.yMin>current)
                        fill(a,b,current,opening.yMin);
                    current=Mathf.Max(current,opening.yMax);
                }
                if (current<top)
                    fill(a,b,current,top);
            }
        }
    }
}
