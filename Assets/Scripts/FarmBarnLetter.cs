using UnityEngine;
using UnityEngine.Rendering;

namespace WheatHarvest
{
    internal sealed partial class FarmWorld
    {
        private const float LetterWidth = .242f, LetterHeight = .334f, LetterFold = LetterHeight*.5f;
        private const float LetterFlapTop = .013f, PaperThickness = .00027f;
        private const float CreaseStart = LetterFold-.006f, CreaseEnd = LetterFold+.007f;
        private const float LetterPitch = .024f, FlapPitch = -.022f;
        private Transform letterMount, letterPaper, foldedLetter, openLetter;
        private GameObject letterPickup;
        private TextMesh letterAddress;
        private Vector3 LetterSeat => letterMount.TransformPoint(new Vector3(0,-LetterFold*.5f,0));

        private void BuildBarnLetter(Transform gate)
        {
            letterMount = Group(gate,"David's letter pinned to the gate",new Vector3(0,1.474f,.0805f));
            letterMount.localRotation = Quaternion.Euler(0,0,-2.7f);
            letterPaper = Group(letterMount,"Movable paper sheet",Vector3.zero);
            Color paper = Hex(0xfbedca), outer = Hex(0xf7e5c1);
            BuildLetterTack(letterMount);

            foldedLetter = Group(letterPaper,"Folded letter",Vector3.zero);
            BuildLetterSheet(foldedLetter,"Back of the folded letter",0,LetterFold,false,false,paper);
            BuildLetterSheet(foldedLetter,"Outer flap of the letter",LetterFlapTop,LetterFold,false,true,outer);
            BuildLetterFold(foldedLetter,paper);
            const float addressTop = .046f;
            letterAddress = WorldText(foldedLetter,"Handwritten address",InkPoint(0,addressTop,false,true),
                "Моему племяннику,",.201f,.087f,true);
            letterAddress.richText = false;
            TiltLetterInk(letterAddress,LetterPitch+FlapPitch);
            letterPickup = Action(letterMount,"Pick up the folded letter",new Vector3(0,-LetterFold*.5f,.014f),
                new Vector3(LetterWidth+.015f,LetterFold+.012f,.042f),FarmAction.Letter).gameObject;

            openLetter = Group(letterPaper,"Unfolded letter",Vector3.zero);
            BuildLetterSheet(openLetter,"Opened paper with a pressed fold",0,LetterHeight,true,false,paper);
            TextMesh upper = WriteLetterPanel(openLetter,"David's letter above the crease",.021f,.131f,
                "Привет!\nСпасибо, что ты приехал и спасибо,\nчто согласился помочь с уборкой.\nЯ собирался встретить тебя сам,\nда пришлось срочно уехать.\nСерп у двери амбара. Поле сразу за колеёй.");
            TextMesh lower = WriteLetterPanel(openLetter,"David's letter below the crease",.185f,.129f,
                "Каталог и тетрадь оставил в мастерской.\nУрожай оставляю на тебя.\n\nДядюшка Дэвид\n\nP. S. Не рассиживайся, сезон скоро кончится.\nСвою половину работы я уже сделал - позвал тебя.");
            float scale = Mathf.Min(upper.transform.localScale.x,lower.transform.localScale.x);
            upper.transform.localScale = lower.transform.localScale = Vector3.one*scale;
            openLetter.gameObject.SetActive(false);
        }

        internal void SetLetterAddress(string name)
        {
            string address = string.IsNullOrEmpty(name) ? "Моему племяннику," : "Моему племяннику,\n"+name;
            SetText(letterAddress,address,.201f,.087f);
        }

        internal bool CanReachLetter(Vector3 eye) => (LetterSeat-eye).sqrMagnitude <= 1.48f*1.48f;

        internal void HoldLetter(bool held)
        {
            letterPickup.SetActive(!held);
            foreach (Transform child in letterPaper.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = held ? HarvestTool.OverlayLayer : letterMount.gameObject.layer;
            foreach (Renderer part in letterPaper.GetComponentsInChildren<Renderer>(true))
            {
                part.shadowCastingMode = held ? ShadowCastingMode.Off : ShadowCastingMode.On;
                part.receiveShadows = !held;
            }
            if (!held)
            {
                letterPaper.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
                foldedLetter.gameObject.SetActive(true);
                openLetter.gameObject.SetActive(false);
            }
        }

        internal void PoseHeldLetter(Camera camera,float lift,Vector2 tilt)
        {
            bool unfolded = lift>.57f;
            if (openLetter.gameObject.activeSelf!=unfolded)
            {
                openLetter.gameObject.SetActive(unfolded);
                foldedLetter.gameObject.SetActive(!unfolded);
            }
            float t = Mathf.SmoothStep(0f,1f,lift);
            float screenHeight = Mathf.Max(LetterHeight/.76f,LetterWidth/(.77f*Mathf.Max(.2f,camera.aspect)));
            float readingDistance = screenHeight/(2f*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f));
            Transform eye = camera.transform;
            var near = eye.TransformPoint(new Vector3(0,.009f,readingDistance));
            float arc = Mathf.Sin(lift*Mathf.PI);
            Vector3 center = Vector3.Lerp(LetterSeat,near,t)+eye.TransformVector(new Vector3(.105f,-.044f,0))*arc;
            Quaternion grip = eye.rotation*Quaternion.Euler(tilt.y,180f+tilt.x,1.2f+arc*8f);
            Quaternion pose = Quaternion.Slerp(letterMount.rotation,grip,t);
            float halfHeight = (unfolded ? LetterHeight : LetterFold)*.5f;
            letterPaper.SetPositionAndRotation(center+pose*(Vector3.up*halfHeight),pose);
        }

        private TextMesh WriteLetterPanel(Transform sheet,string name,float top,float height,string text)
        {
            const float gutter = .019f, width = LetterWidth-2f*gutter;
            TextMesh ink = WorldText(sheet,name,InkPoint(width*.5f,top,true,false),text,width,height,true);
            ink.anchor = TextAnchor.UpperLeft;
            ink.alignment = TextAlignment.Left;
            ink.fontStyle = FontStyle.Bold;
            ink.color = Hex(0x192c3a);
            SetText(ink,text,width,height);
            TiltLetterInk(ink,LetterPitch);
            return ink;
        }

        private static Vector3 InkPoint(float x,float down,bool opened,bool flap) =>
            new Vector3(x,-down,LetterPaperDepth(down,opened,flap)+PaperThickness*.5f+.00054f);

        private static void TiltLetterInk(TextMesh ink,float slope)
        {
            ink.transform.localRotation = Quaternion.Euler(-Mathf.Atan(slope)*Mathf.Rad2Deg,0,0)*ink.transform.localRotation;
        }

        private static float LetterPaperDepth(float down,bool opened,bool flap)
        {
            const float paperLie = .00135f;
            float crease = opened ? .0041f*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(CreaseStart,CreaseEnd,down)) : 0f;
            float gap = flap ? .0058f+FlapPitch*(down-LetterFlapTop) : 0f;
            return paperLie+LetterPitch*down+crease+gap;
        }

        private static Vector3 LetterPaperPoint(float u,float down,float top,float bottom,bool opened,bool flap)
        {
            float s = u*2f-1f, v = Mathf.InverseLerp(top,bottom,down);
            float corner = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.85f,1f,Mathf.Abs(s)));
            float grip = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.56f,1f,v));
            float tip = flap || !opened ? 1f-grip : grip;
            float flex = corner*(.0016f + .011f*tip)*(s>0f ? 1f : .43f);
            if (!opened)
                flex *= 1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.74f,1f,v));
            float rag = .0011f*Mathf.Sin(22f*down+2.2f)*corner;
            float x = s*LetterWidth*.5f + rag;
            float y = -down + corner*(.0011f*Mathf.Sin(13f*u+.7f)*tip);
            return new Vector3(x,y,LetterPaperDepth(down,opened,flap)+flex);
        }

        private void BuildLetterSheet(Transform parent,string name,float top,float bottom,bool opened,bool flap,Color paper)
        {
            const int columns = 32, panelRows = 24, creaseRows = 6, rows = 2*panelRows+creaseRows;
            var sheet = new MeshDraft();
            var front = new Vector3[rows+1,columns+1];
            var tones = new Color[rows+1,columns+1];
            Vector3 gauge = Vector3.forward*PaperThickness*.5f;
            float DownAt(int row)
            {
                if (!opened) return Mathf.Lerp(top,bottom,row/(float)rows);
                if (row <= panelRows) return Mathf.Lerp(top,CreaseStart,row/(float)panelRows);
                int pastTop = row-panelRows;
                return pastTop <= creaseRows ? Mathf.Lerp(CreaseStart,CreaseEnd,pastTop/(float)creaseRows)
                    : Mathf.Lerp(CreaseEnd,bottom,(pastTop-creaseRows)/(float)panelRows);
            }
            for (int row = 0; row <= rows; row++)
            {
                float down = DownAt(row), v = Mathf.InverseLerp(top,bottom,down);
                for (int col = 0; col <= columns; col++)
                {
                    float u = col/(float)columns;
                    front[row,col] = LetterPaperPoint(u,down,top,bottom,opened,flap) + gauge;
                    float edge = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.82f,1f,Mathf.Abs(u*2f-1f)));
                    float tone = .96f+.03f*Mathf.PerlinNoise(u*4f+3.1f,v*3f)-.025f*edge;
                    tones[row,col] = new Color(tone,tone,tone);
                }
            }
            for (int row = 0; row < rows; row++)
                for (int col = 0; col < columns; col++)
                {
                    Vector3 a=front[row,col], b=front[row+1,col], c=front[row+1,col+1], d=front[row,col+1];
                    Color ca=tones[row,col], cb=tones[row+1,col], cc=tones[row+1,col+1], cd=tones[row,col+1];
                    sheet.Quad(a,b,c,d,ca,cb,cc,cd);
                    sheet.Quad(d-2f*gauge,c-2f*gauge,b-2f*gauge,a-2f*gauge,cd,cc,cb,ca);
                }
            Color cut = Hex(0xc9ae81);
            void Edge(Vector3 a,Vector3 b) => sheet.Quad(b,a,a-2f*gauge,b-2f*gauge,cut);
            for (int col=0;col<columns;col++)
            {
                Edge(front[0,col+1],front[0,col]);
                Edge(front[rows,col],front[rows,col+1]);
            }
            for (int row=0;row<rows;row++)
            {
                Edge(front[row,0],front[row+1,0]);
                Edge(front[row+1,columns],front[row,columns]);
            }
            Paint(ColoredMesh(parent,name,sheet),paper,BuildingFinish.LetterPaper,true);
        }

        private void BuildLetterFold(Transform parent,Color paper)
        {
            const int widthSteps = 32, bendSteps = 12;
            var fold = new MeshDraft();
            Vector3 Point(int across,int step)
            {
                float u = across/(float)widthSteps;
                Vector3 back = LetterPaperPoint(u,LetterFold,0,LetterFold,false,false);
                Vector3 front = LetterPaperPoint(u,LetterFold,LetterFlapTop,LetterFold,false,true);
                float radius = (front.z-back.z+PaperThickness)*.5f;
                float theta = step*Mathf.PI/bendSteps;
                return new Vector3(back.x,back.y-radius*Mathf.Sin(theta),(back.z+front.z)*.5f-radius*Mathf.Cos(theta));
            }
            for (int across = 0; across < widthSteps; across++)
                for (int step = 0; step < bendSteps; step++)
                    fold.Quad(Point(across,step),Point(across+1,step),Point(across+1,step+1),Point(across,step+1),Color.white);
            Paint(ColoredMesh(parent,"Rounded paper at the fold",fold),paper,BuildingFinish.LetterPaper,true);
        }

        private void BuildLetterTack(Transform letter)
        {
            const float down = .0087f;
            var tack = new MeshDraft();
            tack.TurnedProfile(new[] { new Vector2(-.010f,.00065f),new Vector2(0,.00065f),
                new Vector2(.0001f,.0057f),new Vector2(.0013f,.0057f),new Vector2(.0022f,.0047f),
                new Vector2(.0028f,.0028f),new Vector2(.0029f,.0005f),new Vector2(-.010f,.0005f) },
                Vector3.forward,24,Hex(0x9b7a4d));
            Transform pin = ColoredMesh(letter,"Old brass tack through the letter",tack);
            pin.localPosition = new Vector3(-.028f,-down,LetterPaperDepth(down,false,false)+PaperThickness*.5f);
            Paint(pin,Color.white,BuildingFinish.BarnBrass,true);
        }
    }
}
