using System.Collections.Generic;
using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private const float HardEdge = .001f;
        private readonly Dictionary<(PrimitiveType,Vector3),Mesh> chamferedSolids = new Dictionary<(PrimitiveType,Vector3),Mesh>();

        private void ChamferPrimitive(GameObject shape,PrimitiveType type)
        {
            Vector3 metres = shape.transform.lossyScale;
            metres = new Vector3(Mathf.Abs(metres.x),Mathf.Abs(metres.y),Mathf.Abs(metres.z));
            float height = type == PrimitiveType.Cylinder ? 2f*metres.y : metres.y;
            if (Mathf.Min(metres.x,Mathf.Min(height,metres.z)) < 8f*HardEdge)
                return;

            Vector3 inset = new Vector3(HardEdge/metres.x,HardEdge/metres.y,HardEdge/metres.z);
            var key = (type,inset);
            if (!chamferedSolids.TryGetValue(key,out Mesh mesh))
            {
                mesh = type == PrimitiveType.Cube ? BoxWithChamfer(inset) : CylinderWithChamfer(inset);
                chamferedSolids.Add(key,mesh);
            }
            shape.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private static Mesh BoxWithChamfer(Vector3 inset)
        {
            var draft = new MeshDraft();
            Vector3 Corner(Vector3 sign,int face)
            {
                Vector3 point = Vector3.Scale(sign,Vector3.one*.5f-inset);
                point[face] = sign[face]*.5f;
                return point;
            }
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal)
            {
                if (Vector3.Dot(Vector3.Cross(b-a,c-a),normal) > 0f)
                    draft.Quad(a,b,c,d,Color.white);
                else
                    draft.Quad(d,c,b,a,Color.white);
            }
            float[] signs = {-1f,1f};
            for (int axis = 0; axis < 3; axis++)
            {
                int u = (axis+1)%3, v = (axis+2)%3;
                foreach (float side in signs)
                {
                    Vector3 normal = Vector3.zero;
                    normal[axis] = side;
                    Vector3 sign = normal;
                    sign[u] = -1f;
                    sign[v] = -1f;
                    Vector3 a = Corner(sign,axis);
                    sign[u] = 1f;
                    Vector3 b = Corner(sign,axis);
                    sign[v] = 1f;
                    Vector3 c = Corner(sign,axis);
                    sign[u] = -1f;
                    Face(a,b,c,Corner(sign,axis),normal);
                }

                foreach (float sideU in signs)
                    foreach (float sideV in signs)
                    {
                        Vector3 normal = Vector3.zero;
                        normal[u] = sideU;
                        normal[v] = sideV;
                        Vector3 sign = normal;
                        sign[axis] = -1f;
                        Vector3 a = Corner(sign,u), b = Corner(sign,v);
                        sign[axis] = 1f;
                        Face(a,b,Corner(sign,v),Corner(sign,u),normal);
                    }
            }
            foreach (float x in signs)
                foreach (float y in signs)
                    foreach (float z in signs)
                    {
                        Vector3 sign = new Vector3(x,y,z);
                        Vector3 a = Corner(sign,0), b = Corner(sign,1), c = Corner(sign,2);
                        if (x*y*z > 0f) draft.Triangle(a,b,c,Color.white);
                        else draft.Triangle(a,c,b,Color.white);
                    }
            return draft.Create("Solid box with a 1 mm chamfer");
        }

        private static Mesh CylinderWithChamfer(Vector3 inset)
        {
            const int sides = 24;
            Vector3[] rings = {new Vector3(.5f-inset.x,-1f,.5f-inset.z),new Vector3(.5f,-1f+inset.y,.5f),
                new Vector3(.5f,1f-inset.y,.5f),new Vector3(.5f-inset.x,1f,.5f-inset.z)};
            var positions = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 Point(Vector3 ring,float cosine,float sine) => new Vector3(ring.x*cosine,ring.y,ring.z*sine);
            void Vertex(Vector3 point,Vector3 normal)
            {
                positions.Add(point);
                normals.Add(normal);
            }
            for (int row = 0; row < rings.Length-1; row++)
            {
                int start = positions.Count;
                Vector3 low = rings[row], high = rings[row+1], mid = (low+high)*.5f;
                for (int side = 0; side < sides; side++)
                {
                    float angle = 2f*Mathf.PI*side/sides;
                    float cosine = Mathf.Cos(angle), sine = Mathf.Sin(angle);
                    Vector3 a = Point(low,cosine,sine), b = Point(high,cosine,sine);
                    Vector3 tangent = new Vector3(-mid.x*sine,0f,mid.z*cosine);
                    Vector3 normal = Vector3.Cross(b-a,tangent).normalized;
                    Vertex(a,normal);
                    Vertex(b,normal);
                    int k = start+2*side, next = start+2*((side+1)%sides);
                    triangles.Add(k);
                    triangles.Add(k+1);
                    triangles.Add(next+1);
                    triangles.Add(k);
                    triangles.Add(next+1);
                    triangles.Add(next);
                }
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int center = positions.Count;
                Vector3 normal = Vector3.up*sign, ring = sign < 0 ? rings[0] : rings[rings.Length-1];
                Vertex(normal,normal);
                for (int side = 0; side < sides; side++)
                {
                    float angle = 2f*Mathf.PI*side/sides;
                    Vertex(Point(ring,Mathf.Cos(angle),Mathf.Sin(angle)),normal);
                    int current = center+1+side, next = center+1+(side+1)%sides;
                    triangles.Add(center);
                    triangles.Add(sign > 0 ? next : current);
                    triangles.Add(sign > 0 ? current : next);
                }
            }
            var mesh = new Mesh {name = "Solid cylinder with a 1 mm chamfer"};
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles,0);
            return mesh;
        }

        private static Vector2 InsetCorner(Vector2 previous,Vector2 point,Vector2 next,float offset)
        {
            Vector2 a = (point-previous).normalized, b = (next-point).normalized;
            Vector2 inward = new Vector2(-a.y-b.y,a.x+b.x);
            return point + inward*(offset/(1f+Vector2.Dot(a,b)));
        }
    }
}
