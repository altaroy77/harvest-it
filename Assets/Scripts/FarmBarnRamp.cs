using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private void BuildBarnRamp(Transform barn)
        {
            const int mainStrips = 18, shoulderStrips = 4;
            const int strips = mainStrips + shoulderStrips*2, rows = 23, columns = strips+1;
            var vertices = new Vector3[(rows+1)*columns];
            var colors = new Color[vertices.Length];
            var triangles = new int[rows*strips*6];

            float sillTop = FarmPlan.BarnFloor + .006f;
            Vector3 SurfacePoint(float x,float z)
            {
                float ground = FarmLandscape.BarnYardSurfaceHeight(barn.position.x+x,barn.position.z+z) - barn.position.y;
                float distance = Mathf.InverseLerp(FarmPlan.BarnFront,FarmPlan.BarnRampEnd,z);
                float rise = 1f - Mathf.SmoothStep(0f,1f,distance);
                float offEdge = Mathf.Abs(x-FarmPlan.BarnMid)-FarmPlan.BarnRampHalfWidth(z);
                float shoulder = 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,FarmPlan.BarnRampShoulder,offEdge));
                return new Vector3(x,Mathf.Lerp(ground+.006f,sillTop,rise*shoulder),z);
            }

            Color gravel = Hex(0x9b896d);
            for (int row = 0, index = 0; row <= rows; row++)
            {
                float t = row/(float)rows;
                float z = Mathf.Lerp(FarmPlan.BarnFront-.012f,FarmPlan.BarnRampEnd,t);
                float half = FarmPlan.BarnRampHalfWidth(z);
                for (int col = 0; col <= strips; col++)
                {
                    float fraction = (col - shoulderStrips)/(float)mainStrips;
                    float shoulder = col < shoulderStrips ? (col-shoulderStrips)/(float)shoulderStrips
                        : col > shoulderStrips+mainStrips ? (col-shoulderStrips-mainStrips)/(float)shoulderStrips : 0f;
                    float x = FarmPlan.BarnMid + (Mathf.Clamp01(fraction)*2f-1f)*half + shoulder*FarmPlan.BarnRampShoulder;
                    int at = row*columns+col;
                    vertices[at] = SurfacePoint(x,z);
                    Color terrain = FarmLandscape.BarnYardColor(barn.position.x+x,barn.position.z+z);
                    float blend = (1f-Mathf.SmoothStep(0f,1f,Mathf.Abs(shoulder))) *
                        (1f-Mathf.SmoothStep(.26f,1f,t));
                    Color compacted = gravel * (.96f+.08f*WheatField.Noise(row*columns+col,1479));
                    compacted.a = 1f;
                    colors[at] = Color.Lerp(terrain,compacted,blend*.61f);
                    if (row == rows || col == strips)
                        continue;
                    triangles[index++] = at;
                    triangles[index++] = at+columns;
                    triangles[index++] = at+1;
                    triangles[index++] = at+1;
                    triangles[index++] = at+columns;
                    triangles[index++] = at+columns+1;
                }
            }

            var apron = Group(barn,"Graded gravel approach following the barn yard",Vector3.zero);
            var mesh = new Mesh { name = apron.name, vertices = vertices, colors = colors,
                uv = new Vector2[vertices.Length], triangles = triangles };
            mesh.RecalculateNormals();
            apron.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            apron.gameObject.AddComponent<MeshRenderer>().sharedMaterial = terrainFinish;
            barnRamp = apron.gameObject.AddComponent<MeshCollider>();
            barnRamp.sharedMesh = mesh;

            var sill = new MeshDraft();
            float left = FarmPlan.BarnMid-FarmPlan.BarnGateHalf+.018f;
            float right = FarmPlan.BarnMid+FarmPlan.BarnGateHalf-.018f;
            for (int row = 0; row < 4; row++)
            {
                float from = Mathf.Lerp(FarmPlan.BarnFront-.013f,FarmPlan.BarnSillEnd,row/4f);
                float to = Mathf.Lerp(FarmPlan.BarnFront-.013f,FarmPlan.BarnSillEnd,(row+1)/4f)-.005f;
                Color wood = Color.Lerp(BarnBoards,BarnOldWood,.20f+WheatField.Noise(row,1557)*.53f);
                for (int section = 0; section < 16; section++)
                {
                    float a = Mathf.Lerp(left,right,section/16f), b = Mathf.Lerp(left,right,(section+1)/16f);
                    Vector3 p = SurfacePoint(a,from)+Vector3.up*.005f, q = SurfacePoint(b,from)+Vector3.up*.005f;
                    Vector3 u = SurfacePoint(a,to)+Vector3.up*.005f, v = SurfacePoint(b,to)+Vector3.up*.005f;
                    if (row == 3)
                    {
                        Vector3 innerU = SurfacePoint(a,to-HardEdge)+Vector3.up*.005f;
                        Vector3 innerV = SurfacePoint(b,to-HardEdge)+Vector3.up*.005f;
                        Vector3 edgeU = u-Vector3.up*HardEdge, edgeV = v-Vector3.up*HardEdge;
                        sill.Quad(p,innerU,innerV,q,wood);
                        sill.Quad(innerU,edgeU,edgeV,innerV,wood);
                        sill.Quad(edgeU,edgeV,v-Vector3.up*.022f,u-Vector3.up*.022f,wood*.75f);
                    }
                    else
                        sill.Quad(p,u,v,q,wood);
                }
                foreach (float x in new[] {left+.16f,right-.16f,FarmPlan.BarnMid-.44f,FarmPlan.BarnMid+.56f})
                {
                    Vector3 pin = SurfacePoint(x,(from+to)*.5f)+Vector3.up*.0069f;
                    sill.Quad(pin+new Vector3(-.011f,0,-.008f),pin+new Vector3(-.011f,0,.008f),
                        pin+new Vector3(.011f,0,.008f),pin+new Vector3(.011f,0,-.008f),BarnIron);
                }
            }
            Paint(ColoredMesh(barn,"Low oak threshold with old nail heads",sill),Color.white,BuildingFinish.BarnWood,true);
        }
    }
}
