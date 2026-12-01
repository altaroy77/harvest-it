using UnityEngine;

namespace WheatHarvest
{
    internal enum FarmBookKind { Catalogue, Notebook, Ledger }

    internal sealed class FarmBoundBook
    {
        internal readonly Transform Root, Front, Leaves, Spine;
        internal readonly float Hinge, PageTop;
        internal Transform SpineTitle;
        private readonly Mesh turningPaper, restingPaper, spine;
        private readonly Vector3[] flatTurning, bentTurning, flatResting, bentResting, spineVertices;
        private readonly Vector3[] turningNormals, restingNormals, bentTurningNormals, bentRestingNormals;
        private readonly float depth, round, boardBottom;
        private readonly FarmBookKind kind;
        private const int Across = 12, Along = 56;
        private float lastOpen = -1f;

        internal FarmBoundBook(Transform root, Transform front, Transform leaves, Transform spine,
            Mesh turningPaper, Mesh restingPaper, float hinge, float pageTop, float boardBottom, float depth,
            Color cover, FarmBookKind kind)
        {
            Root=root;
            Front=front;
            Leaves=leaves;
            Spine=spine;
            Hinge=hinge;
            PageTop=pageTop;
            this.depth=depth;
            this.kind=kind;
            this.boardBottom=boardBottom;
            round=kind==FarmBookKind.Notebook?.023f:.047f;
            this.turningPaper=turningPaper;
            this.restingPaper=restingPaper;
            flatTurning=turningPaper.vertices;
            flatResting=restingPaper.vertices;
            bentTurning=new Vector3[flatTurning.Length];
            bentResting=new Vector3[flatResting.Length];
            turningNormals=turningPaper.normals;
            restingNormals=restingPaper.normals;
            bentTurningNormals=new Vector3[turningNormals.Length];
            bentRestingNormals=new Vector3[restingNormals.Length];
            spineVertices=new Vector3[(Across+1)*(Along+1)];
            this.spine=MakeSpine(spineVertices,cover,kind);
            Spine.GetComponent<MeshFilter>().sharedMesh=this.spine;
            turningPaper.MarkDynamic();
            restingPaper.MarkDynamic();
        }

        internal void SetOpen(float amount)
        {
            if (Mathf.Approximately(amount,lastOpen))
                return;
            lastOpen=amount;
            float cover=Ease(amount,0f,.84f);
            float leaves=Ease(amount,.14f,1f);
            Front.localRotation=Quaternion.Euler(0f,0f,-180f*(1f-cover));
            Leaves.localRotation=Quaternion.Euler(0f,0f,-180f*(1f-leaves));
            float flex=Mathf.Sin(leaves*Mathf.PI)*(kind==FarmBookKind.Notebook?.052f:.034f);
            BendPages(turningPaper,flatTurning,bentTurning,turningNormals,bentTurningNormals,leaves,flex,Hinge);
            BendPages(restingPaper,flatResting,bentResting,restingNormals,bentRestingNormals,leaves,0f,0f);
            BendSpine(cover);
        }

        private void BendPages(Mesh mesh,Vector3[] flat,Vector3[] bent,Vector3[] normals,Vector3[] resultNormals,
            float opening,float curl,float heightOffset)
        {
            float swell=(kind==FarmBookKind.Notebook?.013f:.017f)*opening;
            float Lift(float x,float layer)
            {
                x=Mathf.Abs(x);
                float raised=Ease(x,.008f,.061f)*(1f-Ease(x,.061f,.177f));
                return raised*swell*layer + curl*Ease(x,.046f,.47f);
            }
            for (int i=0;i<flat.Length;i++)
            {
                Vector3 p=flat[i];
                float pressure=Mathf.InverseLerp(.004f,PageTop,p.y+heightOffset);
                p.y+=Lift(p.x,pressure);
                bent[i]=p;
                float slope=(Lift(p.x+.002f,pressure)-Lift(p.x-.002f,pressure))/.004f;
                Vector3 n=normals[i];
                resultNormals[i]=new Vector3(n.x-slope*n.y,n.y,n.z).normalized;
            }
            mesh.vertices=bent;
            mesh.normals=resultNormals;
            mesh.RecalculateBounds();
        }

        private static float Ease(float value,float from,float to) =>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(from,to,value));

        private void BendSpine(float opening)
        {
            Quaternion turn=Front.localRotation;
            Vector3 back=new Vector3(.010f,boardBottom+.003f,0f);
            Vector3 front=Front.localPosition+turn*new Vector3(-.010f,boardBottom+.003f-Hinge,0f);
            float curve=Mathf.Lerp(round,.006f,opening);
            Vector3 low=back+new Vector3(-curve,-.007f,0f);
            Vector3 high=front+turn*new Vector3(curve,-.007f,0f);
            Vector3 Surface(float t)
            {
                float inv=1f-t;
                return back*(inv*inv*inv)+low*(3f*inv*inv*t)+high*(3f*inv*t*t)+front*(t*t*t);
            }
            Vector3 Tangent(float t) =>
                (Surface(Mathf.Min(1f,t+.009f))-Surface(Mathf.Max(0f,t-.009f))).normalized;
            for (int row=0;row<=Across;row++)
            {
                float t=row/(float)Across;
                Vector3 mid=Surface(t), outward=Vector3.Cross(Vector3.forward,Tangent(t));
                for (int col=0;col<=Along;col++)
                {
                    float z=col/(float)Along*2f-1f;
                    float rib=kind==FarmBookKind.Notebook
                        ? Stitch(row,col)*.0019f : Rib(z)*.0032f*Mathf.Sin(t*Mathf.PI);
                    spineVertices[row*(Along+1)+col]=mid+Vector3.forward*(z*depth)+outward*rib;
                }
            }
            spine.vertices=spineVertices;
            spine.RecalculateNormals();
            spine.RecalculateBounds();
            if (SpineTitle==null)
                return;
            SpineTitle.gameObject.SetActive(opening<.34f);
            Vector3 across=Tangent(.50f);
            Vector3 normal=Vector3.Cross(Vector3.forward,across);
            SpineTitle.localPosition=Surface(.50f)+normal*.0027f;
            SpineTitle.localRotation=Quaternion.LookRotation(-normal,across);
        }

        private static Mesh MakeSpine(Vector3[] vertices,Color cover,FarmBookKind kind)
        {
            var colors=new Color[vertices.Length];
            var faces=new int[Across*Along*6];
            int face=0;
            for (int row=0;row<=Across;row++)
            for (int col=0;col<=Along;col++)
            {
                float z=col/(float)Along*2f-1f;
                float end=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.75f,1f,Mathf.Abs(z)));
                int i=row*(Along+1)+col;
                Color strip=kind==FarmBookKind.Notebook
                    ? Color.Lerp(cover*.69f,FarmWorld.Hex(0xc8ad82),Stitch(row,col)*.94f)
                    : Color.Lerp(cover*.74f,cover*1.14f,Rib(z)*.76f);
                colors[i]=Color.Lerp(strip,cover*1.22f,end*.50f);
                if (row==Across || col==Along)
                    continue;
                faces[face++]=i;
                faces[face++]=i+1;
                faces[face++]=i+Along+2;
                faces[face++]=i;
                faces[face++]=i+Along+2;
                faces[face++]=i+Along+1;
            }
            Mesh mesh=new Mesh { name="Flexible covering over the sewn back", vertices=vertices,colors=colors,triangles=faces };
            mesh.MarkDynamic();
            return mesh;
        }

        private static float Rib(float z)
        {
            float nearest=Mathf.Min(Mathf.Abs(Mathf.Abs(z)-.70f),Mathf.Abs(Mathf.Abs(z)-.43f));
            return 1f-Mathf.SmoothStep(0f,1f,nearest/.064f);
        }

        private static float Stitch(int row,int column) =>
            (row==3 || row==9) && (column%5==1 || column%5==2)?1f:0f;
    }
}
