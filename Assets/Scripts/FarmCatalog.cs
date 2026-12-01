using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmCatalog
    {
        private static readonly string[] Tabs = { "Орудия", "Оснащение", "Техника", "Хозяйство" };
        private static readonly (Purchase Item, string Art, string Title, string Use, string Note, string Place, string Ready)[] Improvements =
        {
            (Purchase.Mill, "Mill", "Мельница", "После ремонта мелет пшеницу со склада в муку.",
                "Ждал, что её починит ветер. Он приходил каждый день. Ни разу с инструментом.",
                "Ремонт у жёлоба мельницы", "Мельница работает"),
            (Purchase.Bakery, "Oven", "Печь пекарни", "После ремонта можно печь хлеб из муки.",
                "Первый хлеб у меня вышел крепкий. Два года держал дверь открытой.",
                "Ремонт у печи пекарни", "Печь готова к выпечке"),
            (Purchase.Ridge, "Ridge", "Дальнее поле", "Открой ещё одно поле для покоса и посева.",
                "Я называл его просто полем. Потом сходил туда с косой.",
                "Открытие у ящика семян возле амбара", "Дальнее поле открыто")
        };
        private static readonly (string Art, string Title, string Use, string Note)[] TractorPlans =
        {
            ("Mower", "Косилка", "Шире захват и аккуратнее валок.",
                "На ровный валок можно любоваться. На мой до сих пор приходится щуриться."),
            ("Trailer", "Прицеп", "Больше груза за рейс и проще разгрузка у амбара.",
                "Что не влезало в старый кузов, складывал рядом. Оказалось, рядом не ездит."),
            ("Steering", "Управление", "Точнее повороты и увереннее ход по склонам.",
                "Я пока поворачиваю в два приёма. Сначала руль, потом договариваюсь с канавой.")
        };

        private readonly Transform book;
        private readonly GUIStyle heading, small, copy, note, button;
        private readonly Texture2D scytheArt, twineArt, tractorArt;
        private readonly Texture2D[] improvementArt, tractorPlanArt;
        private readonly Color ink = FarmWorld.Hex(0x3e4637);
        private Vector3 origin;
        private Quaternion orientation;
        private float viewBlend;
        private int page, improvement;

        internal bool Open { get; private set; }
        internal bool HasCamera => Open || viewBlend > 0f;
        internal bool Ready => Open && viewBlend >= .98f;

        internal FarmCatalog(Transform book)
        {
            this.book = book;
            Font body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            heading = new GUIStyle { font=body, fontStyle=FontStyle.Bold, clipping=TextClipping.Clip };
            small = new GUIStyle { font=body, clipping=TextClipping.Clip };
            copy = new GUIStyle(small) { wordWrap=true };
            note = new GUIStyle(copy) { font=Resources.Load<Font>("Letters/Caveat") ?? body };
            button = new GUIStyle(small) { alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold };
            heading.normal.textColor = small.normal.textColor = copy.normal.textColor = button.normal.textColor = ink;
            note.normal.textColor = FarmWorld.Hex(0x714b36);
            scytheArt = LoadArt("Scythe");
            twineArt = LoadArt("Twine");
            tractorArt = LoadArt("Tractor");
            improvementArt = System.Array.ConvertAll(Improvements, entry => LoadArt(entry.Art));
            tractorPlanArt = System.Array.ConvertAll(TractorPlans, entry => LoadArt(entry.Art));
        }

        private static Texture2D LoadArt(string name) => Resources.Load<Texture2D>("CatalogArt/" + name);

        internal void Begin(Camera camera)
        {
            origin = camera.transform.position;
            orientation = camera.transform.rotation;
            Open = true;
        }

        internal void Close() => Open = false;

        internal void MoveCamera(Camera camera, float delta)
        {
            viewBlend = Mathf.MoveTowards(viewBlend, Open ? 1f : 0f, delta * 2.8f);
            float t = Mathf.SmoothStep(0f,1f,viewBlend);
            float distance = Mathf.Max(.75f,.605f / (camera.aspect * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f)));
            Vector3 position = book.position + book.up * distance + book.forward * .010f;
            Quaternion rotation = Quaternion.LookRotation(-book.up,book.forward);
            camera.transform.SetPositionAndRotation(Vector3.Lerp(origin,position,t),Quaternion.Slerp(orientation,rotation,t));
        }

        internal void Draw(HarvestGame game, Camera camera, FarmState state)
        {
            Vector3 upper = camera.WorldToScreenPoint(book.TransformPoint(new Vector3(-.538f,.046f,.307f)));
            Vector3 lower = camera.WorldToScreenPoint(book.TransformPoint(new Vector3(.538f,.046f,-.307f)));
            if(upper.z < 0f || lower.z < 0f)
                return;
            Rect spread = new Rect(upper.x,Screen.height-upper.y,lower.x-upper.x,upper.y-lower.y);
            float u = spread.width/1000f;
            if(u <= 0f)
                return;
            Vector2 pageOrigin = new Vector2(spread.x, spread.y-u*36f);
            Vector2 pointer = (Event.current.mousePosition - pageOrigin) / u;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(pageOrigin,Quaternion.identity,new Vector3(u,u,1));
            button.fontSize = 21;
            for(int i=0;i<Tabs.Length;i++)
            {
                Rect tab = new Rect(21+i*148,0,139,36);
                Fill(tab,page==i?FarmWorld.Hex(0xdac28e):FarmWorld.Hex(0xb7af89));
                if(GUI.Button(tab,Tabs[i],button))
                    page=i;
            }
            Rect close = new Rect(853,0,129,36);
            Fill(close,FarmWorld.Hex(0xc5b790));
            if(GUI.Button(close,"Закрыть",button))
                game.CloseFarmCatalog();

            small.fontSize=19;
            copy.fontSize=24;
            note.fontSize=32;
            heading.fontSize=39;
            GUI.Label(new Rect(30,67,446,26),"СЕЛЬСКИЙ СКЛАД",small);
            GUI.Label(new Rect(537,67,444,28),$"Счёт в хозяйстве   {state.coins} монет",small);
            Fill(new Rect(30,102,428,2),ink);
            Fill(new Rect(537,102,427,2),ink);
            switch(page)
            {
                case 0:
                    GUI.Label(new Rect(30,127,430,54),"Коса",heading);
                    GUI.DrawTexture(new Rect(36,178,415,365),scytheArt,ScaleMode.ScaleToFit);
                    float scytheBottom = Describe(537,130,420,"Косит шире серпа и берёт несколько рядов за взмах.",
                        "Я бы ей за утро выкосил всё поле. Как только найдётся такое утро.");
                    string status = state.Owns(Purchase.Scythe) ? "Уже в хозяйстве" : state.scytheDelivery == ScytheDelivery.Ordered
                        ? "Посылка в дороге" : state.scytheDelivery == ScytheDelivery.AtDoor ? "Посылка у амбара"
                        : $"Заказать за {FarmState.Cost(Purchase.Scythe)} монет";
                    bool canOrder = !state.Owns(Purchase.Scythe) && state.scytheDelivery == ScytheDelivery.None
                        && state.coins >= FarmState.Cost(Purchase.Scythe);
                    if(OrderButton(status,canOrder,scytheBottom))
                        game.MakeCatalogOrder(Purchase.Scythe);
                    break;
                case 1:
                    GUI.Label(new Rect(30,127,434,54),"Моток бечёвки",heading);
                    GUI.DrawTexture(new Rect(73,186,342,313),twineArt,ScaleMode.ScaleToFit);
                    float twineBottom = Describe(537,130,420,"Позволяет вязать снопы у верстака и носить больше колосьев.",
                        "Если узел развяжется, скажи, что проветривал колосья. Я так целое лето отчитывался.");
                    if(OrderButton(state.Owns(Purchase.Twine)?"Уже на верстаке":$"Взять за {FarmState.Cost(Purchase.Twine)} монет",
                        !state.Owns(Purchase.Twine) && state.coins >= FarmState.Cost(Purchase.Twine),twineBottom))
                        game.MakeCatalogOrder(Purchase.Twine);
                    break;
                case 2:
                    GUI.Label(new Rect(30,127,434,54),"Трактор Дэвида",heading);
                    GUI.DrawTexture(new Rect(39,180,411,235),tractorArt,ScaleMode.ScaleToFit);
                    Describe(30,428,428,"Передняя косилка срезает пшеницу на ходу.",
                        "Едет своим ходом. Кашляет моим.");
                    string hint = state.machine switch
                    {
                        MachineStage.Waiting => "Трактор стоит в сарае. Дэвид спрятал ключ так хорошо, что теперь и сам наверняка ищет.",
                        MachineStage.Ringing => "Телефон звонит в будке у дороги. Похоже, Дэвид вспомнил про ключ.",
                        MachineStage.Heard => "Ключ под синей коробкой, на полке слева от ворот сарая.",
                        MachineStage.BoxOpened => "Под синей коробкой показался ключ.",
                        MachineStage.HasKey => "Ключ уже у тебя. Теперь можно отпереть сарай.",
                        _ => ""
                    };
                    DrawMachineNotes(state.machine, hint, pointer);
                    break;
                case 3:
                    DrawImprovements(state);
                    break;
            }
            GUI.matrix=old;
        }

        private void DrawMachineNotes(MachineStage stage, string hint, Vector2 pointer)
        {
            bool owned=stage==MachineStage.Owned;
            Rect tractor=new Rect(537,130,419,54);
            Fill(tractor,owned?FarmWorld.Hex(0xb9c296):FarmWorld.Hex(0xd0be9b));
            GUI.Label(tractor,owned?"Трактор в хозяйстве":"Трактор под замком",button);
            if(!owned)
            {
                if(tractor.Contains(pointer) || stage>=MachineStage.Ringing)
                    GUI.Label(new Rect(543,211,409,160),hint,copy);
                return;
            }
            Fill(new Rect(747,184,2,41),ink);
            Fill(new Rect(598,222,295,2),ink);
            int selected = -1;
            for(int i=0;i<TractorPlans.Length;i++)
            {
                Rect node=new Rect(532+i*145,236,136,49);
                Rect art=new Rect(node.x+9,291,node.width-18,76);
                Fill(new Rect(node.center.x,224,2,13),ink);
                bool hovered=new Rect(node.x,node.y,node.width,art.yMax-node.y).Contains(pointer);
                Fill(node,hovered?FarmWorld.Hex(0xacba8b):FarmWorld.Hex(0xcbc8a4));
                GUI.Label(node,TractorPlans[i].Title,button);
                GUI.DrawTexture(art,tractorPlanArt[i],ScaleMode.ScaleToFit);
                if(hovered)
                    selected=i;
            }
            GUI.Label(new Rect(543,375,409,29),"Планы Дэвида на трактор",small);
            if(selected >= 0)
                Describe(543,410,409,TractorPlans[selected].Use,TractorPlans[selected].Note);
        }

        private void DrawImprovements(FarmState state)
        {
            for(int i=0;i<Improvements.Length;i++)
            {
                var row = new Rect(30,130+i*76,428,57);
                Fill(row,i==improvement?FarmWorld.Hex(0xdac28e):FarmWorld.Hex(0xdccda8));
                if(GUI.Button(row,Improvements[i].Title,button))
                    improvement=i;
            }
            var entry = Improvements[improvement];
            GUI.DrawTexture(new Rect(39,350,410,239),improvementArt[improvement],ScaleMode.ScaleToFit);
            float bottom = Describe(537,130,420,entry.Use,entry.Note);
            string place = entry.Item == Purchase.Bakery && !state.Owns(Purchase.Mill) ? "Сначала почини мельницу" : entry.Place;
            string status = state.Owns(entry.Item) ? entry.Ready : $"{place}\n{FarmState.Cost(entry.Item)} монет";
            GUI.Label(new Rect(537,Mathf.Max(323f,bottom+23f),420,60),status,small);
        }

        private float Describe(float x,float y,float width,string use,string remark)
        {
            var description = new GUIContent(use);
            float height = copy.CalcHeight(description,width);
            GUI.Label(new Rect(x,y,width,height),description,copy);
            var handwritten = new GUIContent(remark);
            float noteY = y+height+14f;
            float noteHeight = note.CalcHeight(handwritten,width);
            GUI.Label(new Rect(x,noteY,width,noteHeight),handwritten,note);
            return noteY+noteHeight;
        }

        private bool OrderButton(string text, bool active, float afterDescription)
        {
            Rect rect = new Rect(537,Mathf.Max(310f,afterDescription+18f),390,60);
            Fill(rect,active?FarmWorld.Hex(0xbbbf95):FarmWorld.Hex(0xd9c69e));
            if(active)
                return GUI.Button(rect,text,button);
            GUI.Label(rect,text,button);
            return false;
        }

        private static void Fill(Rect area,Color color)
        {
            Color previous = GUI.color;
            GUI.color=color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=previous;
        }
    }
}
