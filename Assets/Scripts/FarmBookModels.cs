using System.Collections.Generic;
using UnityEngine;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private enum BookFinish { Paper, Linen, Leather, Page }
        private readonly Material[] bookFinishes = new Material[(int)BookFinish.Page+1];
        private Material catalogueCoverInk;
        private TextMesh catalogueBalance;
        private FarmBoundBook BoundBook(Transform root,float width,float depth,Color cover,FarmBookKind kind)
        {
            bool notebook=kind==FarmBookKind.Notebook, ledger=kind==FarmBookKind.Ledger;
            BookFinish finish=notebook?BookFinish.Leather:BookFinish.Linen;
            float boardBottom=notebook?-.0045f:-.008f;
            float boardTop=notebook?.004f:.006f;
            float top=notebook?.021f:ledger?.041f:.030f;
            float hinge=top+.0014f;
            Transform front=Group(root,"Joints of the front cover",Vector3.up*hinge);
            Transform leaves=Group(root,"Separately turning paper signatures",Vector3.up*hinge);
            Color paper=ledger?Hex(0xf1dfbc):notebook?Hex(0xf3e7d0):Hex(0xf5e7c9);
            Mesh turningPaper=null, restingPaper=null;
            for (int direction=-1; direction<=1; direction+=2)
            {
                bool left=direction<0;
                Transform caseBoard=left?front:root, pageStack=left?leaves:root;
                float height=left?-hinge:0f;
                Rect board=BookHalf(direction,.004f,width+(notebook?.021f:.034f),depth+(notebook?.018f:.024f));
                Rect pages=BookHalf(direction,.009f,width+.004f,depth+.004f);
                BookSlab(caseBoard,notebook?"Soft leather cover":"Turned cloth-covered board",board,height+boardBottom,
                    height+boardTop,notebook?.029f:.015f,cover,finish,3,wear: true);
                Transform sheets=BookSlab(pageStack,"Rounded stitched paper block",pages,height+boardTop-.0006f,
                    height+top,notebook?.016f:.009f,left?paper*.984f:paper,BookFinish.Page,notebook?6:14,wear: true);
                if (left)
                    turningPaper=sheets.GetComponent<MeshFilter>().sharedMesh;
                else
                    restingPaper=sheets.GetComponent<MeshFilter>().sharedMesh;
            }
            Transform spine=Group(root,notebook?"Flexible leather spine with flax stitching":"Rounded cloth spine and raised bands",Vector3.zero);
            spine.gameObject.AddComponent<MeshFilter>();
            spine.gameObject.AddComponent<MeshRenderer>().sharedMaterial=BookMaterial(finish);
            var book=new FarmBoundBook(root,front,leaves,spine,turningPaper,restingPaper,hinge,top,boardBottom,depth+.014f,
                cover,kind);
            if (kind==FarmBookKind.Catalogue)
            {
                var name=WorldText(spine,"Gold spine title",Vector3.zero,"КАТАЛОГ",.276f,.034f,
                    typeface: Resources.Load<Font>("Letters/OldStandard-Regular"));
                name.anchor=TextAnchor.MiddleCenter;
                name.fontStyle=FontStyle.Bold;
                SetText(name,name.text,.276f,.034f);
                name.color=Hex(0xead0a0);
                book.SpineTitle=name.transform;
            }
            if (ledger)
                RulePages(book,width,depth,Hex(0xb5ab94),Hex(0xb67563));
            book.SetOpen(ledger?1f:0f);
            return book;
        }

        private static Rect BookHalf(int side,float inner,float outer,float depth) =>
            Rect.MinMaxRect(side<0?-outer:inner,-depth,side<0?-inner:outer,depth);

        private static Vector2[] BookCorners(Rect rect,float corner) => new[]
        {
            new Vector2(rect.xMin+corner,rect.yMin),new Vector2(rect.xMax-corner,rect.yMin),
            new Vector2(rect.xMax,rect.yMin+corner),new Vector2(rect.xMax,rect.yMax-corner),
            new Vector2(rect.xMax-corner,rect.yMax),new Vector2(rect.xMin+corner,rect.yMax),
            new Vector2(rect.xMin,rect.yMax-corner),new Vector2(rect.xMin,rect.yMin+corner)
        };

        private Transform BookSlab(Transform parent,string name,Rect outline,float bottom,float top,float corner,
            Color colour,BookFinish finish,int layers,bool wear=false)
        {
            var draft = new MeshDraft();
            Vector2[] corners=BookCorners(outline,corner);
            var rim=new List<Vector2>();
            for (int i=0;i<corners.Length;i++)
            {
                Vector2 a=corners[i], b=corners[(i+1)%corners.Length];
                int segments=wear?Mathf.Max(1,Mathf.RoundToInt(Vector2.Distance(a,b)/.045f)):1;
                for (int part=0;part<segments;part++)
                {
                    Vector2 point=Vector2.Lerp(a,b,part/(float)segments);
                    if (wear)
                        point+=(outline.center-point).normalized*WheatField.Noise(i*61+part,659)*.0042f;
                    rim.Add(point);
                }
            }
            Vector3 Point(Vector2 point,float level)
            {
                Vector2 inset=(outline.center-point).normalized*(level>.98f||level<.02f?.0022f:0f);
                return new Vector3(point.x+inset.x,Mathf.Lerp(bottom,top,level),point.y+inset.y);
            }
            bool paper=finish==BookFinish.Paper || finish==BookFinish.Page;
            Color Edge(int i)
            {
                if (!wear) return colour;
                float scrape=.54f+WheatField.Noise(i,655)*.46f;
                float tip=Mathf.InverseLerp(outline.height*.32f,outline.height*.50f,Mathf.Abs(rim[i].y-outline.center.y));
                return paper?colour*(.94f-.06f*tip*scrape)
                    :Color.Lerp(colour,Hex(0xa58a62),(.024f+tip*.24f)*scrape);
            }
            for (int i=0;i<rim.Count;i++)
            {
                int next=(i+1)%rim.Count;
                Vector2 a=rim[i], b=rim[next];
                Color left=Edge(i),right=Edge(next);
                if (finish!=BookFinish.Page)
                {
                    draft.Triangle(Point(outline.center,1f),Point(b,1f),Point(a,1f),colour,right,left);
                    draft.Triangle(Point(outline.center,0f),Point(a,0f),Point(b,0f),colour*.90f);
                }
                for (int layer=0;layer<layers;layer++)
                {
                    float low=layer/(float)layers, high=(layer+1f)/layers;
                    float shade=paper?.87f+WheatField.Noise(layer,657)*.10f:.83f+high*.12f;
                    draft.Quad(Point(b,low),Point(a,low),Point(a,high),Point(b,high),
                        right*shade,left*shade,left*(shade+.020f),right*(shade+.020f));
                }
            }
            if (finish==BookFinish.Page)
                PageFaces(draft,rim,outline,Point,colour);
            return BookMesh(parent,name,draft,finish);
        }

        private static void PageFaces(MeshDraft draft,List<Vector2> rim,Rect outline,
            System.Func<Vector2,float,Vector3> point,Color paper)
        {
            var divisions=new SortedSet<float>();
            foreach (Vector2 edge in rim)
                divisions.Add(edge.x);
            for (float x=outline.xMin+.015f;x<outline.xMax;x+=.015f)
                divisions.Add(x);
            Vector2 previousLow=default,previousHigh=default;
            bool started=false;
            foreach (float x in divisions)
            {
                float low=float.PositiveInfinity,high=float.NegativeInfinity;
                for (int i=0;i<rim.Count;i++)
                {
                    Vector2 a=rim[i], b=rim[(i+1)%rim.Count];
                    if (x<Mathf.Min(a.x,b.x) || x>Mathf.Max(a.x,b.x))
                        continue;
                    if (Mathf.Approximately(a.x,b.x))
                    {
                        low=Mathf.Min(low,a.y,b.y);
                        high=Mathf.Max(high,a.y,b.y);
                        continue;
                    }
                    float z=Mathf.Lerp(a.y,b.y,Mathf.InverseLerp(a.x,b.x,x));
                    low=Mathf.Min(low,z);
                    high=Mathf.Max(high,z);
                }
                if (float.IsInfinity(low))
                    continue;
                Vector2 nextLow=new Vector2(x,low), nextHigh=new Vector2(x,high);
                if (started)
                {
                    draft.Quad(point(previousLow,1f),point(previousHigh,1f),point(nextHigh,1f),point(nextLow,1f),paper);
                    draft.Quad(point(previousLow,0f),point(nextLow,0f),point(nextHigh,0f),point(previousHigh,0f),paper*.91f);
                }
                started=true;
                previousLow=nextLow;
                previousHigh=nextHigh;
            }
        }

        private Transform BookMesh(Transform parent,string name,MeshDraft draft,BookFinish finish)
        {
            Transform part=ColoredMesh(parent,name,draft);
            part.GetComponent<MeshRenderer>().sharedMaterial=BookMaterial(finish);
            return part;
        }

        private Material BookMaterial(BookFinish finish)
        {
            int index=(int)finish;
            if (bookFinishes[index]==null)
            {
                bookFinishes[index]=new Material(Resources.Load<Shader>("FarmBookSurface"));
                bookFinishes[index].SetFloat("_Finish",index);
            }
            return bookFinishes[index];
        }

        private void RulePages(FarmBoundBook book,float width,float depth,Color rule,Color margin)
        {
            foreach (int side in new[] {-1,1})
            {
                Transform leaf=side<0?book.Leaves:book.Root;
                var lines=new MeshDraft();
                float left=side<0?-width+.040f:.044f;
                float right=side<0?-.044f:width-.040f;
                float y=book.PageTop+.015f-(side<0?book.Hinge:0f);
                float start=depth-.103f, end=-depth+.042f;
                for (int row=0;row<12;row++)
                {
                    float z=Mathf.Lerp(start,end,row/11f);
                    BookLine(lines,new Vector2(left,z),new Vector2(right,z),y,.00185f,rule);
                }
                float x=Mathf.Lerp(left,right,.13f);
                BookLine(lines,new Vector2(x,end),new Vector2(x,start),y,.0015f,margin);
                ColoredMesh(leaf,"Faded printed ruling and margin",lines);
            }
        }

        private static void BookLine(MeshDraft draft,Vector2 a,Vector2 b,float height,float width,Color ink)
        {
            Vector2 delta=b-a;
            Vector2 side=new Vector2(-delta.y,delta.x).normalized*(width*.5f);
            Vector3 Point(Vector2 p) => new Vector3(p.x,height,p.y);
            draft.Quad(Point(a+side),Point(b+side),Point(b-side),Point(a-side),ink);
        }

        private static void BookFrame(MeshDraft draft,Rect outline,float height,float width,Color ink)
        {
            Vector2[] rim=BookCorners(outline,.010f);
            for (int i=0;i<rim.Length;i++)
                BookLine(draft,rim[i],rim[(i+1)%rim.Length],height,width,ink);
        }

        private TextMesh BookCopy(Transform parent,string name,Vector3 position,string text,float width,float height,
            Color ink,bool handwriting=false)
        {
            Font serif=handwriting?null:Resources.Load<Font>("Letters/OldStandard-Regular");
            TextMesh copy=WorldText(parent,name,position,text,width,height,handwriting,serif);
            copy.transform.localRotation=Quaternion.Euler(90f,0f,0f);
            copy.color=ink;
            if (!handwriting)
            {
                copy.fontStyle=FontStyle.Bold;
                SetText(copy,text,width,height);
            }
            return copy;
        }

        private void BuildOrderCover(FarmBoundBook book,float width,float depth)
        {
            var front=Group(book.Front,"Printed face of the agricultural catalogue",
                new Vector3(-width*.51f,-book.Hinge-.010f,0f));
            front.localRotation=Quaternion.Euler(0f,0f,180f);
            BookSlab(front,"Pasted letterpress cover",Rect.MinMaxRect(-.239f,-depth+.022f,.235f,depth-.022f),
                -.001f,.002f,.015f,Hex(0xe4c895),BookFinish.Paper,1);
            Color ink=Hex(0x584634), fine=Hex(0x927752);
            var border=new MeshDraft();
            BookFrame(border,Rect.MinMaxRect(-.218f,-depth+.047f,.215f,depth-.047f),.0025f,.0032f,ink);
            BookFrame(border,Rect.MinMaxRect(-.208f,-depth+.057f,.205f,depth-.057f),.0025f,.0015f,fine);
            BookLine(border,new Vector2(-.142f,.088f),new Vector2(.142f,.088f),.0025f,.0023f,fine);
            ColoredMesh(front,"Double ink frame and separator",border);
            BookCopy(front,"Publisher",new Vector3(0,.004f,.239f),"СЕЛЬСКИЙ СКЛАД",.370f,.046f,ink);
            BookCopy(front,"Catalogue title",new Vector3(0,.004f,.185f),"КАТАЛОГ",.411f,.081f,ink);
            BookCopy(front,"Catalogue subject",new Vector3(0,.004f,-.184f),"Для хозяйства",.342f,.055f,ink);
            PrintCoverIllustration(front,new Vector3(0,.004f,-.046f),new Vector2(.354f,.250f));

            FolioHeading(book,width,depth,"Сельский склад",.026f,ink);
            catalogueBalance=BookCopy(book.Root,"Printed account line",new Vector3(width*.54f,book.PageTop+.020f,
                depth-width*.091f),"Счёт в хозяйстве   9999999999 монет",width*.86f,.025f,ink);
            catalogueBalance.text="Счёт в хозяйстве   0 монет";
        }

        private void PrintCoverIllustration(Transform parent,Vector3 position,Vector2 size)
        {
            Texture2D illustration=Resources.Load<Texture2D>("CatalogArt/Scythe");
            if (illustration==null)
                return;
            if (catalogueCoverInk==null)
            {
                catalogueCoverInk=new Material(Resources.Load<Shader>("FarmLettering")) { mainTexture=illustration };
                catalogueCoverInk.SetFloat("_PrintedImage",1f);
            }
            Transform print=Group(parent,"Printed scythe engraving",position);
            Vector2 half=size*.5f;
            Mesh mesh=new Mesh
            {
                name="Scythe cover print",
                vertices=new[] { new Vector3(-half.x,0f,-half.y),new Vector3(-half.x,0f,half.y),
                    new Vector3(half.x,0f,half.y),new Vector3(half.x,0f,-half.y) },
                uv=new[] { Vector2.zero,Vector2.up,Vector2.one,Vector2.right },
                colors=new[] { Color.white,Color.white,Color.white,Color.white },
                triangles=new[] { 0,1,2,0,2,3 }
            };
            print.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            print.gameObject.AddComponent<MeshRenderer>().sharedMaterial=catalogueCoverInk;
        }

        private void BuildMasterCover(FarmBoundBook book,float width,float depth)
        {
            var cover=Group(book.Front,"Outer face of the master's notebook",
                new Vector3(-width*.51f,-book.Hinge-.006f,0f));
            cover.localRotation=Quaternion.Euler(0f,0f,180f);
            var stitches=new MeshDraft();
            var stamp=new MeshDraft();
            Color thread=Hex(0xb49b77), rim=Hex(0xa46e52);
            BookFrame(stamp,Rect.MinMaxRect(-.167f,-depth+.026f,.170f,depth-.025f),.0008f,.0041f,rim);
            foreach (float x in new[] { -.172f,.171f })
                for (int i=0;i<24;i++)
                {
                    float z=Mathf.Lerp(-depth+.038f,depth-.045f,i/23f);
                    BookLine(stitches,new Vector2(x,z),new Vector2(x+.0034f,z+.008f),.0014f,.0023f,thread);
                }
            ColoredMesh(cover,"Blind-stamped border",stamp);
            ColoredMesh(cover,"Hand-sewn flax stitches",stitches);
            Transform label=Group(cover,"Gummed paper nameplate",new Vector3(-.005f,0f,.038f));
            label.localRotation=Quaternion.Euler(0f,-4f,0f);
            BookSlab(label,"Kraft name slip",Rect.MinMaxRect(-.136f,-.099f,.136f,.104f),.001f,.004f,.012f,
                Hex(0xdebd8d),BookFinish.Paper,1);
            BookCopy(label,"Handwritten title",new Vector3(0,.0056f,.078f),"Тетрадь\nмастера",.230f,.143f,Hex(0x44332d),true);
            RulePages(book,width,depth,Hex(0xbbb7a3),Hex(0xb88678));
            FolioHeading(book,width,depth,"Тетрадь мастера",.044f,Hex(0x754d3b),true);

            var ribbon=new MeshDraft();
            Color rust=Hex(0xa75e48);
            Vector3 A=new Vector3(.250f,book.PageTop+.004f,-depth+.107f),
                B=new Vector3(.265f,book.PageTop+.003f,-depth+.006f);
            Vector3 C=new Vector3(.288f,.013f,-depth-.039f), D=new Vector3(.307f,-.004f,-depth-.062f);
            void Fold(Vector3 from,Vector3 to,Color color) =>
                ribbon.Quad(from-Vector3.right*.009f,from+Vector3.right*.009f,to+Vector3.right*.009f,to-Vector3.right*.009f,color);
            Fold(A,B,rust); Fold(B,C,rust*.89f); Fold(C,D,rust);
            BookMesh(book.Root,"Folded fabric bookmark",ribbon,BookFinish.Linen);
        }

        private void FolioHeading(FarmBoundBook book,float width,float depth,string title,float height,
            Color ink,bool handwriting=false)
        {
            float z=depth-width*(handwriting?.082f:.091f);
            BookCopy(book.Leaves,"Inked heading sewn into the page",new Vector3(-width*.515f,book.PageTop+.020f-book.Hinge,z),
                title,width*.84f,height,ink,handwriting);
            foreach (int side in new[] {-1,1})
            {
                var margin=new MeshDraft();
                float y=book.PageTop+.018f-(side<0?book.Hinge:0f);
                float ruleZ=depth-width*(handwriting?.208f:.156f);
                BookLine(margin,new Vector2(side*width*.072f,ruleZ),new Vector2(side*width*.928f,ruleZ),
                    y,.0017f,ink);
                ColoredMesh(side<0?book.Leaves:book.Root,"Printed rule under the page header",margin);
            }
        }

        private void SmallShelfBook(Transform book,float width,float depth,Color colour)
        {
            Rect cover=Rect.MinMaxRect(-width,-depth,width,depth);
            Rect pages=Rect.MinMaxRect(-width+.009f,-depth+.008f,width-.011f,depth-.007f);
            BookSlab(book,"Back cloth board",cover,-.006f,.002f,.012f,colour,BookFinish.Linen,2);
            BookSlab(book,"Darkened leaf edges",pages,.002f,.032f,.009f,Hex(0xdac6a0),BookFinish.Paper,8);
            BookSlab(book,"Front cloth board",cover,.032f,.041f,.012f,colour,BookFinish.Linen,2);
            var spine=new MeshDraft();
            spine.Tube(t=>new Vector3(-width+.007f,.017f,Mathf.Lerp(-depth+.006f,depth-.006f,t)),
                t=>new Vector2(.018f,.024f),Vector3.up,12,10,colour*.81f);
            BookMesh(book,"Side binding",spine,BookFinish.Linen);
        }

        internal void DisposeBookMaterials()
        {
            foreach (Material material in bookFinishes)
                UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(catalogueCoverInk);
        }
    }
}
