using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmHud
    {
        private readonly GUIStyle pauseTitle, menuButton, menuText, hint, slotNumber, profileField;
        private readonly Texture2D paper, sickle, scythe;
        private static readonly Color Ink = FarmWorld.Hex(0x273b37);
        private static readonly Color Ivory = FarmWorld.Hex(0xf4e4bc);
        private static readonly Color Brass = FarmWorld.Hex(0xc8a568);

        internal FarmHud()
        {
            Font body=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font hand=Resources.Load<Font>("Letters/Caveat");
            if(hand==null) hand=body;
            pauseTitle=Style(hand,76,Ink,TextAnchor.MiddleCenter);
            menuText=Style(body,16,Ink,TextAnchor.MiddleCenter);
            profileField=Style(body,21,Ink,TextAnchor.MiddleLeft);
            profileField.padding=new RectOffset(12,12,4,4);
            profileField.focused.textColor=Ink;
            menuButton=Style(body,20,Ivory,TextAnchor.MiddleCenter);
            menuButton.normal.background=ButtonFill(new Color(.19f,.32f,.28f,.98f));
            menuButton.hover.background=ButtonFill(new Color(.25f,.40f,.35f,1f));
            menuButton.active.background=menuButton.normal.background;
            menuButton.hover.textColor=Color.white;
            menuButton.active.textColor=Ivory;
            menuButton.border=new RectOffset(7,7,6,6);
            hint=Style(body,20,Color.white,TextAnchor.MiddleCenter);
            slotNumber=Style(body,14,Ivory,TextAnchor.MiddleCenter);
            paper=Notepaper();
            sickle=ToolPicture(false);
            scythe=ToolPicture(true);
        }

        internal void Draw(HarvestGame game,FarmState state,bool paused,bool muted,bool showToolStrip,
            bool saveFailed,string prompt,bool showDrop)
        {
            Matrix4x4 old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1f));
            float width=Screen.width/scale,height=Screen.height/scale;
            if(paused)
                Pause(game,width,height,muted,saveFailed);
            else
            {
                Fill(new Rect(width*.5f-2,height*.5f-2,4,4),new Color(.12f,.15f,.10f,.57f));
                Fill(new Rect(width*.5f-1.3f,height*.5f-1.3f,2.6f,2.6f),new Color(.99f,.96f,.85f,.95f));
                var hintArea=new Rect(width*.5f-300,height*.5f+25,600,34);
                if(prompt!=null)
                    DrawHint(hintArea,prompt);
                if(showDrop)
                {
                    if(prompt!=null)
                        hintArea.y+=29f;
                    DrawHint(hintArea,"G  Бросить");
                }
                if(showToolStrip)
                    HandTools(state,width,height);
            }
            GUI.matrix=old;
        }

        private void DrawHint(Rect area,string prompt)
        {
            hint.normal.textColor=new Color(.14f,.17f,.13f,.94f);
            GUI.Label(new Rect(area.x+1.5f,area.y+2f,area.width,area.height),prompt,hint);
            hint.normal.textColor=Ivory;
            GUI.Label(area,prompt,hint);
        }

        internal bool DrawProfile(ref string name,ref bool focus)
        {
            const string fieldName = "FarmPlayerName";
            Matrix4x4 old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1f));
            float width=Screen.width/scale,height=Screen.height/scale;
            const float cardWidth=408f, cardHeight=281f;
            float x=(width-cardWidth)*.5f,y=(height-cardHeight)*.5f;
            Fill(new Rect(0,0,width,height),new Color(.105f,.16f,.14f,.57f));
            Fill(new Rect(x-3,y+11,cardWidth+11,cardHeight),new Color(.10f,.13f,.095f,.41f));
            GUI.DrawTexture(new Rect(x,y,cardWidth,cardHeight),paper);
            GUI.Label(new Rect(x+24,y+17,360,87),"Профиль",pauseTitle);
            GUI.Label(new Rect(x+54,y+113,300,26),"Имя игрока",menuText);
            var input=new Rect(x+54,y+143,300,42);
            Fill(input,new Color(.57f,.44f,.24f,.46f));
            Fill(new Rect(input.x+1,input.y+1,input.width-2,input.height-2),new Color(.99f,.94f,.79f,.84f));
            Event current=Event.current;
            bool enter=current.type==EventType.KeyDown && (current.keyCode==KeyCode.Return || current.keyCode==KeyCode.KeypadEnter)
                && string.IsNullOrEmpty(Input.compositionString);
            if(enter)
                current.Use();
            GUI.SetNextControlName(fieldName);
            name=GUI.TextField(input,name,96,profileField);
            if(focus && current.type==EventType.Repaint)
            {
                GUI.FocusControl(fieldName);
                focus=false;
            }
            bool previous=GUI.enabled;
            bool ready=FarmState.NormalizePlayerName(name).Length>0;
            GUI.enabled=previous && ready;
            bool confirmed=GUI.Button(new Rect(x+54,y+208,300,43),"Продолжить",menuButton);
            GUI.enabled=previous;
            GUI.matrix=old;
            return ready && (confirmed || enter);
        }

        internal void DrawLetterControls()
        {
            Matrix4x4 old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1f));
            float width=Screen.width/scale,height=Screen.height/scale;
            DrawHint(new Rect(width*.5f-210,height-68,420,32),"E / Esc  Вернуть письмо");
            GUI.matrix=old;
        }

        private void HandTools(FarmState state,float width,float height)
        {
            int count=state.Owns(Purchase.Scythe)?2:1;
            float origin=(width-count*58f)*.5f;
            for(int i=0;i<count;i++)
            {
                var slot=new Rect(origin+i*58f+5f,height-66f,49f,46f);
                Fill(slot,new Color(.15f,.20f,.17f,state.tool==i?.77f:.52f));
                if(state.tool==i)
                    Fill(new Rect(slot.x,slot.yMax-2,slot.width,2),Brass);
                GUI.DrawTexture(new Rect(slot.x+11f,slot.y+3f,34,35),i==0?sickle:scythe);
                GUI.Label(new Rect(slot.x+1f,slot.y+1f,17f,17f),(i+1).ToString(),slotNumber);
            }
        }

        private void Pause(HarvestGame game,float width,float height,bool muted,bool saveFailed)
        {
            const float cardWidth=392f, cardHeight=348f;
            Fill(new Rect(0,0,width,height),new Color(.105f,.16f,.14f,.52f));
            float x=(width-cardWidth)*.5f,y=(height-cardHeight)*.5f;
            Fill(new Rect(x-3,y+13,cardWidth+13f,cardHeight-1f),new Color(.10f,.13f,.095f,.41f));
            GUI.DrawTexture(new Rect(x,y,cardWidth,cardHeight),paper);
            Fill(new Rect(x+18,y+18,356,1),new Color(.49f,.42f,.29f,.38f));
            Fill(new Rect(x+18,y+cardHeight-20f,356,1),new Color(.49f,.42f,.29f,.38f));
            GUI.Label(new Rect(x+29,y+26,334,85),"Передышка",pauseTitle);
            var button=new Rect(x+54,y+132,284,42);
            if(GUI.Button(button,"Продолжить",menuButton)) game.SetPause(false);
            button.y+=53;
            if(GUI.Button(button,muted?"Включить звук":"Выключить звук",menuButton)) game.Mute();
            button.y+=53;
            if(GUI.Button(button,"Выйти из игры",menuButton)) Application.Quit();
            if(saveFailed)
                GUI.Label(new Rect(x+20,y+cardHeight-44f,352,21),"Сохранение недоступно",menuText);
        }

        private static GUIStyle Style(Font font,int size,Color text,TextAnchor anchor) => new GUIStyle
        {
            font=font,
            fontSize=size,
            alignment=anchor,
            clipping=TextClipping.Clip,
            normal = { textColor = text }
        };

        private static void Fill(Rect area,Color color)
        {
            Color old=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=old;
        }

        private static Texture2D ButtonFill(Color color)
        {
            const int size=17;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                Vector2 edge=new Vector2(Mathf.Max(0,Mathf.Abs(x-8)-3),Mathf.Max(0,Mathf.Abs(y-8)-4));
                Color tint=color;
                tint.a*=Mathf.Clamp01(4.35f-edge.magnitude);
                pixels[y*size+x]=tint;
            }
            texture.SetPixels(pixels);
            texture.Apply(false,true);
            return texture;
        }

        private static Texture2D Notepaper()
        {
            const int w=196,h=174;
            var texture=new Texture2D(w,h,TextureFormat.RGBA32,false) { wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color[w*h];
            Color warm=FarmWorld.Hex(0xf1dfae),dark=FarmWorld.Hex(0xcbb388);
            for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                float edge=Mathf.Min(Mathf.Min(x,w-1-x),Mathf.Min(y,h-1-y));
                float fold=Mathf.Exp(-Mathf.Pow((y-h*.49f)/1.9f,2));
                float n=Mathf.PerlinNoise(x*.065f+11.7f,y*.072f+3.1f);
                float fleck=WheatField.Noise(y*w+x,901)*.051f;
                Color tint=Color.Lerp(warm,dark,Mathf.Clamp01((1-Mathf.SmoothStep(0f,1f,edge/13f))*.64f + n*.25f+fleck+fold*.085f));
                tint.a=Mathf.Clamp01((edge-.25f+n)*1.27f);
                pixels[y*w+x]=tint;
            }
            texture.SetPixels(pixels);
            texture.Apply(false,true);
            return texture;
        }

        private static Texture2D ToolPicture(bool longHandle)
        {
            const int size=56;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,false);
            Vector2[] blade=longHandle
                ? new[]{new Vector2(29,38),new Vector2(22,39),new Vector2(15,41),new Vector2(7,47)}
                : new[]{new Vector2(36,28),new Vector2(39,38),new Vector2(35,47),new Vector2(25,49),new Vector2(15,46),new Vector2(9,39)};
            Vector2 a=longHandle?new Vector2(43,7):new Vector2(37,8),b=blade[0];
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                var point=new Vector2(x,y);
                float cutting=0f;
                for(int index=1;index<blade.Length;index++)
                    cutting=Mathf.Max(cutting,Mathf.Clamp01(2.9f-Segment(point,blade[index-1],blade[index])));
                Color color=cutting>0?FarmWorld.Hex(0xd0d5c7):FarmWorld.Hex(0xb78d5a);
                color.a=Mathf.Max(cutting,Mathf.Clamp01((longHandle?2.36f:3.18f)-Segment(point,a,b)));
                pixels[y*size+x]=color;
            }
            texture.SetPixels(pixels);
            texture.Apply(false,true);
            return texture;
        }

        private static float Segment(Vector2 point,Vector2 start,Vector2 end)
        {
            Vector2 edge=end-start;
            return (point-(start+edge*Mathf.Clamp01(Vector2.Dot(point-start,edge)/edge.sqrMagnitude))).magnitude;
        }
    }
}
