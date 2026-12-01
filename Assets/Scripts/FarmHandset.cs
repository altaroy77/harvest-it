using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmHandset
    {
        private const int CordSections = 24;
        private const int CordSides = 8;
        private const float CordRadius = .008f;
        private static readonly Vector3 CordSocket = new Vector3(-.059f,-.218f,.107f);
        private static readonly Vector3 HandsetSocket = new Vector3(0,-.183f,.01f);

        private readonly Transform mount, body;
        private readonly Vector3 seat;
        private readonly Mesh cord;
        private readonly Vector3[] vertices = new Vector3[(CordSections + 1) * CordSides];
        private readonly Vector3[] normals = new Vector3[(CordSections + 1) * CordSides];

        internal Vector3 Seat => mount.TransformPoint(seat);

        internal FarmHandset(Transform mount, Transform body, Material material, Color tint)
        {
            this.mount = mount;
            this.body = body;
            seat = body.localPosition;
            var cable = new GameObject("Handset cord");
            cable.transform.SetParent(mount,false);
            cord = new Mesh { name = "Handset cord" };
            cord.MarkDynamic();
            cable.AddComponent<MeshFilter>().sharedMesh = cord;
            cable.AddComponent<MeshRenderer>().sharedMaterial = material;
            var colors = new Color[vertices.Length];
            var triangles = new int[CordSections * CordSides * 6];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = tint;
            for (int ring = 0; ring < CordSections; ring++)
            for (int side = 0; side < CordSides; side++)
            {
                int a = ring * CordSides + side;
                int b = ring * CordSides + (side + 1) % CordSides;
                int triangle = a * 6;
                triangles[triangle] = a;
                triangles[triangle + 1] = b;
                triangles[triangle + 2] = a + CordSides;
                triangles[triangle + 3] = b;
                triangles[triangle + 4] = b + CordSides;
                triangles[triangle + 5] = a + CordSides;
            }
            UpdateCord();
            cord.colors = colors;
            cord.triangles = triangles;
        }

        internal void Pose(Camera eye, float progress)
        {
            float t = Mathf.SmoothStep(0f,1f,progress);
            Transform view = eye.transform;
            Vector3 rightEar = eye.ViewportToWorldPoint(new Vector3(.947f,.46f,.29f));
            Vector3 rise = Seat + mount.TransformVector(new Vector3(0,.15f,.03f));
            Vector3 reach = rightEar + view.forward * .25f - view.up * .054f;
            Vector3 point = Curve(Seat,rise,reach,rightEar,t);
            Quaternion listening = view.rotation * Quaternion.Euler(7f,113f,-9f);
            body.SetPositionAndRotation(point,Quaternion.Slerp(mount.rotation,listening,t));
            UpdateCord();
        }

        internal void Replace()
        {
            body.SetLocalPositionAndRotation(seat,Quaternion.identity);
            UpdateCord();
        }

        private void UpdateCord()
        {
            Vector3 end = mount.InverseTransformPoint(body.TransformPoint(HandsetSocket));
            float separation = Vector3.Distance(CordSocket,end);
            float sag = Mathf.Lerp(.315f,.195f,Mathf.InverseLerp(.16f,.66f,separation));
            Vector3 fromSocket = CordSocket + new Vector3(.015f,-sag,.018f);
            Vector3 toHandset = end + new Vector3(-.025f,-sag,.012f);
            for (int i = 0; i <= CordSections; i++)
            {
                float t = i / (float)CordSections;
                Vector3 point = Curve(CordSocket,fromSocket,toHandset,end,t);
                Vector3 tangent = (Curve(CordSocket,fromSocket,toHandset,end,t+.002f) -
                    Curve(CordSocket,fromSocket,toHandset,end,t-.002f)).normalized;
                Vector3 across = Vector3.Cross(Vector3.forward,tangent);
                if (across.sqrMagnitude < .001f)
                    across = Vector3.Cross(Vector3.up,tangent);
                across.Normalize();
                Vector3 up = Vector3.Cross(tangent,across);
                for (int j = 0; j < CordSides; j++)
                {
                    float angle = j * (2f * Mathf.PI / CordSides);
                    Vector3 normal = across * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    int index = i * CordSides + j;
                    vertices[index] = point + normal * CordRadius;
                    normals[index] = normal;
                }
            }
            cord.vertices = vertices;
            cord.normals = normals;
            cord.RecalculateBounds();
        }

        private static Vector3 Curve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t)
        {
            float rest = 1f - t;
            return rest * rest * rest * a + 3f * rest * rest * t * b +
                3f * rest * t * t * c + t * t * t * d;
        }

        internal void Dispose() => Object.Destroy(cord);
    }
}
