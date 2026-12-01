using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmBoundBook
    {
        internal readonly Transform Root;
        internal readonly Transform Front;

        internal FarmBoundBook(Transform root, Transform front)
        {
            Root = root;
            Front = front;
        }

        internal void SetOpen(float amount) =>
            Front.localRotation = Quaternion.Euler(0f,0f,Mathf.Lerp(-180f,0f,amount));
    }

    internal sealed partial class FarmWorld
    {
        private enum BookFinish { Paper, Linen, Leather, Page }
        private readonly Material[] bookFinishes = new Material[(int)BookFinish.Page+1];
        private Material catalogueCoverInk;
        private const float BookHinge = .052f;

        private FarmBoundBook BoundBook(Transform root, float width, float depth, Color cover, BookFinish finish, bool ledger)
        {
            Transform front = Group(root,"Sewn front board hinge",Vector3.up*BookHinge);
            Color paper = ledger ? Hex(0xf1dfbc) : Hex(0xf5e7c9);
            for (int direction=-1; direction<=1; direction+=2)
            {
                bool left=direction<0;
                Transform leaf=left?front:root;
                float height=left?-BookHinge:0f;
                Rect board=BookHalf(direction,-.015f,width+.035f,depth+.025f);
                Rect pages=BookHalf(direction,.008f,width+.008f,depth+.006f);
                BookSlab(leaf,"Rounded book board",board,height-.010f,height+.007f,.018f,cover,finish,2);
                BookSlab(leaf,"Sewn paper signatures",pages,height+.006f,height+.047f,.012f,
                    left?paper*new Color(.98f,.95f,.89f,1f):paper,BookFinish.Page,12,.006f);
            }

            var spine = new MeshDraft();
            spine.Tube(t=>new Vector3(0,.011f,Mathf.Lerp(-depth-.019f,depth+.019f,t)),
                t=>new Vector2(.034f,.028f),Vector3.up,14,12,cover*.88f);
            foreach (float end in new[] {-depth-.011f,depth+.011f})
                spine.Tube(t=>new Vector3(0,.016f,end+t*.009f),t=>new Vector2(.029f,.020f),
                    Vector3.up,1,10,Hex(0xc5a77c));
            BookMesh(root,"Cloth spine and woven headbands",spine,finish);
            if (ledger)
                RulePages(root,front,width,depth,Hex(0xb2a490),Hex(0xb67563));
            var book = new FarmBoundBook(root,front);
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

        private void BookSlab(Transform parent,string name,Rect outline,float bottom,float top,float corner,
            Color colour,BookFinish finish,int layers,float gutter=0f)
        {
            var draft = new MeshDraft();
            Vector2[] rim = BookCorners(outline,corner);
            Vector3 Point(Vector2 point,float level)
            {
                Vector2 inset=(outline.center-point).normalized*(level>.98f||level<.02f?.0022f:0f);
                float lift=gutter*(1f-Mathf.SmoothStep(0f,1f,Mathf.Abs(point.x)/.126f));
                return new Vector3(point.x+inset.x,Mathf.Lerp(bottom,top,level)+lift*level,point.y+inset.y);
            }
            for (int i=0;i<rim.Length;i++)
            {
                Vector2 a=rim[i], b=rim[(i+1)%rim.Length];
                Color edge=colour*(.96f+WheatField.Noise(i,655)*.035f);
                draft.Triangle(Point(outline.center,1f),Point(b,1f),Point(a,1f),colour,edge,edge);
                draft.Triangle(Point(outline.center,0f),Point(a,0f),Point(b,0f),colour*.90f);
                for (int layer=0;layer<layers;layer++)
                {
                    float low=layer/(float)layers, high=(layer+1f)/layers;
                    bool paper=finish==BookFinish.Paper || finish==BookFinish.Page;
                    float shade=paper?.80f+WheatField.Noise(layer,657)*.16f:.83f+high*.12f;
                    draft.Quad(Point(b,low),Point(a,low),Point(a,high),Point(b,high),
                        edge*shade,edge*shade,edge*(shade+.035f),edge*(shade+.035f));
                }
            }
            BookMesh(parent,name,draft,finish);
        }

        private Transform BookMesh(Transform parent,string name,MeshDraft draft,BookFinish finish)
        {
            Transform part=ColoredMesh(parent,name,draft);
            int index=(int)finish;
            if (bookFinishes[index]==null)
            {
                bookFinishes[index]=new Material(Resources.Load<Shader>("FarmBookSurface"));
                bookFinishes[index].SetFloat("_Finish",index);
            }
            part.GetComponent<MeshRenderer>().sharedMaterial=bookFinishes[index];
            return part;
        }

        private void RulePages(Transform book,Transform front,float width,float depth,Color rule,Color margin)
        {
            foreach (int side in new[] {-1,1})
            {
                Transform leaf=side<0?front:book;
                var lines=new MeshDraft();
                float left=side<0?-width+.040f:.044f;
                float right=side<0?-.044f:width-.040f;
                float y=side<0?.054f-BookHinge:.054f;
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
            return copy;
        }

        private void BuildOrderCover(FarmBoundBook book,float width,float depth)
        {
            var front=Group(book.Front,"Printed face of the agricultural catalogue",
                new Vector3(-width*.51f,-BookHinge-.012f,0f));
            front.localRotation=Quaternion.Euler(0f,0f,180f);
            BookSlab(front,"Pasted letterpress cover",Rect.MinMaxRect(-.239f,-depth+.022f,.235f,depth-.022f),
                -.001f,.002f,.015f,Hex(0xe4c895),BookFinish.Paper,1);
            Color ink=Hex(0x584634), fine=Hex(0x927752);
            var border=new MeshDraft();
            BookFrame(border,Rect.MinMaxRect(-.218f,-depth+.047f,.215f,depth-.047f),.0025f,.0032f,ink);
            BookFrame(border,Rect.MinMaxRect(-.208f,-depth+.057f,.205f,depth-.057f),.0025f,.0015f,fine);
            BookLine(border,new Vector2(-.142f,.088f),new Vector2(.142f,.088f),.0025f,.0023f,fine);
            ColoredMesh(front,"Double ink frame and separator",border);
            BookCopy(front,"Publisher",new Vector3(0,.004f,.238f),"СЕЛЬСКИЙ СКЛАД",.371f,.038f,ink);
            BookCopy(front,"Catalogue title",new Vector3(0,.004f,.190f),"КАТАЛОГ",.387f,.080f,ink);
            BookCopy(front,"Catalogue subject",new Vector3(0,.004f,-.171f),"Земледельческие\nпринадлежности",.341f,.067f,ink);
            PrintCoverIllustration(front,new Vector3(0,.004f,-.046f),new Vector2(.354f,.250f));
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
                new Vector3(-width*.51f,-BookHinge-.011f,0f));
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
            RulePages(book.Root,book.Front,width,depth,Hex(0xb4b5a4),Hex(0xb88678));

            var ribbon=new MeshDraft();
            Color rust=Hex(0xa75e48);
            Vector3 A=new Vector3(.250f,.056f,-depth+.107f), B=new Vector3(.265f,.055f,-depth+.006f);
            Vector3 C=new Vector3(.288f,.022f,-depth-.039f), D=new Vector3(.307f,.005f,-depth-.062f);
            void Fold(Vector3 from,Vector3 to,Color color) =>
                ribbon.Quad(from-Vector3.right*.009f,from+Vector3.right*.009f,to+Vector3.right*.009f,to-Vector3.right*.009f,color);
            Fold(A,B,rust); Fold(B,C,rust*.89f); Fold(C,D,rust);
            BookMesh(book.Root,"Folded fabric bookmark",ribbon,BookFinish.Linen);
        }

        private void SmallShelfBook(Transform book,float width,float depth,Color colour)
        {
            Rect cover=Rect.MinMaxRect(-width,-depth,width,depth);
            Rect pages=Rect.MinMaxRect(-width+.009f,-depth+.008f,width-.011f,depth-.007f);
            BookSlab(book,"Back cloth board",cover,-.006f,.002f,.012f,colour,BookFinish.Linen,2);
            BookSlab(book,"Darkened leaf edges",pages,.002f,.032f,.009f,Hex(0xdac6a0),BookFinish.Paper,8);
            BookSlab(book,"Front cloth board",cover,.032f,.041f,.012f,colour,BookFinish.Linen,2);
        }

        internal void DisposeBookMaterials()
        {
            foreach (Material material in bookFinishes)
                UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(catalogueCoverInk);
        }
    }
}
