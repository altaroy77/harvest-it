using UnityEngine;
using static WheatHarvest.FarmBookView;

namespace WheatHarvest
{
    internal sealed class FarmCatalog
    {
        private static readonly string[] Tabs = { "Орудия", "Оснащение", "Техника", "Хозяйство" };
        private static readonly (Purchase Item, string Art, string Title, string Use, string Note, string Order, string Ready)[] Improvements =
        {
            (Purchase.Mill, "Mill", "Мельница", "После ремонта мелет пшеницу со склада в муку.",
                "Ждал, что её починит ветер. Он приходил каждый день. Ни разу с инструментом.",
                "Починить за", "Мельница работает"),
            (Purchase.Bakery, "Oven", "Печь пекарни", "После ремонта можно печь хлеб из муки.",
                "Первый хлеб у меня вышел крепкий. Два года держал дверь открытой.",
                "Починить за", "Печь готова к выпечке"),
            (Purchase.Ridge, "Ridge", "Дальнее поле", "Открой ещё одно поле для покоса и посева.",
                "Я называл его просто полем. Потом сходил туда с косой.",
                "Открыть за", "Дальнее поле открыто")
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

        private readonly GUIStyle heading, small, copy, note, button;
        private readonly Texture2D scytheArt, twineArt, wheelbarrowArt, tractorArt;
        private readonly Texture2D[] improvementArt, tractorPlanArt;
        private readonly Color ink = FarmWorld.Hex(0x3e4637);
        private int page, improvement, equipment;

        internal FarmBookView View { get; }

        internal FarmCatalog(FarmBoundBook book)
        {
            View = new FarmBookView(book,.538f,.307f,.75f);
            Font body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            heading = new GUIStyle { font=Resources.Load<Font>("Letters/OldStandard-Regular") ?? body,
                clipping=TextClipping.Clip };
            small = new GUIStyle { font=body, clipping=TextClipping.Clip };
            copy = new GUIStyle(small) { wordWrap=true };
            note = new GUIStyle(copy) { font=Resources.Load<Font>("Letters/Caveat") ?? body };
            button = new GUIStyle(small) { alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold };
            heading.normal.textColor = small.normal.textColor = copy.normal.textColor = button.normal.textColor = ink;
            note.normal.textColor = FarmWorld.Hex(0x714b36);
            scytheArt = LoadArt("Scythe");
            twineArt = LoadArt("Twine");
            wheelbarrowArt = LoadArt("Wheelbarrow");
            tractorArt = LoadArt("Tractor");
            improvementArt = System.Array.ConvertAll(Improvements, entry => LoadArt(entry.Art));
            tractorPlanArt = System.Array.ConvertAll(TractorPlans, entry => LoadArt(entry.Art));
        }

        private static Texture2D LoadArt(string name) => Resources.Load<Texture2D>("CatalogArt/" + name);

        internal void Draw(HarvestGame game, Camera camera, FarmState state)
        {
            if(!View.PageMatrix(camera,out Matrix4x4 matrix,out Vector2 pointer))
                return;
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = matrix;
            button.fontSize = 21;
            for(int i=0;i<Tabs.Length;i++)
            {
                Rect tab = new Rect(21+i*148,0,139,36);
                Fill(tab,page==i?FarmWorld.Hex(0xdac28e):FarmWorld.Hex(0xb7af89));
                GUI.Label(tab,Tabs[i],button);
                if(View.Click(tab))
                    page=i;
            }
            Rect close = new Rect(853,0,129,36);
            Fill(close,FarmWorld.Hex(0xc5b790));
            GUI.Label(close,"Закрыть",button);
            if(View.Click(close))
                game.CloseFarmBook();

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
                    DrawEquipment(game,state);
                    break;
                case 2:
                    GUI.Label(new Rect(30,127,434,54),"Трактор Дэвида",heading);
                    GUI.DrawTexture(new Rect(39,180,411,235),tractorArt,ScaleMode.ScaleToFit);
                    Describe(30,428,428,"Передняя косилка срезает пшеницу на ходу.",
                        "Едет своим ходом. Кашляет моим.");
                    DrawMachineNotes(state.machine, pointer);
                    break;
                case 3:
                    DrawImprovements(game,state);
                    break;
            }
            GUI.matrix=old;
        }

        private void DrawEquipment(HarvestGame game,FarmState state)
        {
            Rect barrow = new Rect(30,127,206,45), twine = new Rect(246,127,212,45);
            Fill(barrow,FarmWorld.Hex(equipment==0?0xdac28e:0xdccda8));
            Fill(twine,FarmWorld.Hex(equipment==1?0xdac28e:0xdccda8));
            GUI.Label(barrow,"Садовая тачка",button);
            GUI.Label(twine,"Бечёвка",button);
            if (View.Click(barrow)) equipment=0;
            if (View.Click(twine)) equipment=1;

            bool cart=equipment==0;
            Purchase item=cart?Purchase.Wheelbarrow:Purchase.Twine;
            Texture2D portrait=cart?wheelbarrowArt:twineArt;
            if(portrait!=null)
                GUI.DrawTexture(new Rect(39,194,408,335),portrait,ScaleMode.ScaleToFit);
            float bottom=cart
                ? Describe(537,130,420,$"Вмещает {FarmWheelbarrow.Piles} кучек пшеницы. Загрузи у поля, возьмись за ручки клавишей F и выкати к деревянному желобу у амбара.",
                    "Отговорка про тяжёлые колосья больше не принимается. Про тяжёлую тачку ещё торгуемся.")
                : Describe(537,130,420,"Позволяет вязать снопы у верстака.",
                    "Если узел развяжется, скажи, что проветривал колосья. Я так целое лето отчитывался.");
            string status=state.Owns(item)?(cart?"Уже в хозяйстве":"Уже на верстаке"):$"Взять за {FarmState.Cost(item)} монет";
            if(OrderButton(status,state.CanBuy(item),bottom))
                game.MakeCatalogOrder(item);
        }

        internal static string TractorHint(MachineStage stage) => stage switch
        {
            MachineStage.Waiting => "Трактор стоит в сарае. Дэвид спрятал ключ так хорошо, что теперь и сам наверняка ищет.",
            MachineStage.Ringing => "Телефон звонит в будке у дороги. Похоже, Дэвид вспомнил про ключ.",
            MachineStage.Heard => "Ключ под синей коробкой, на полке слева от ворот сарая.",
            MachineStage.BoxOpened => "Под синей коробкой показался ключ.",
            MachineStage.HasKey => "Ключ уже у тебя. Теперь можно отпереть сарай.",
            _ => ""
        };

        private void DrawMachineNotes(MachineStage stage, Vector2 pointer)
        {
            bool owned=stage==MachineStage.Owned;
            Rect tractor=new Rect(537,130,419,54);
            Fill(tractor,owned?FarmWorld.Hex(0xb9c296):FarmWorld.Hex(0xd0be9b));
            GUI.Label(tractor,owned?"Трактор в хозяйстве":"Трактор под замком",button);
            if(!owned)
            {
                if(tractor.Contains(pointer) || stage>=MachineStage.Ringing)
                    GUI.Label(new Rect(543,211,409,160),TractorHint(stage),copy);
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
            GUI.Label(new Rect(543,375,409,29),"Навыки трактора в Тетради мастера",small);
            if(selected >= 0)
                Describe(543,410,409,TractorPlans[selected].Use,TractorPlans[selected].Note);
        }

        private void DrawImprovements(HarvestGame game,FarmState state)
        {
            for(int i=0;i<Improvements.Length;i++)
            {
                var row = new Rect(30,130+i*76,428,57);
                Fill(row,i==improvement?FarmWorld.Hex(0xdac28e):FarmWorld.Hex(0xdccda8));
                GUI.Label(row,Improvements[i].Title,button);
                if(View.Click(row))
                    improvement=i;
            }
            var entry = Improvements[improvement];
            GUI.DrawTexture(new Rect(39,350,410,239),improvementArt[improvement],ScaleMode.ScaleToFit);
            float bottom = Describe(537,130,420,entry.Use,entry.Note);
            string status = state.Owns(entry.Item) ? entry.Ready
                : entry.Item == Purchase.Bakery && !state.Owns(Purchase.Mill) ? "Сначала почини мельницу"
                : $"{entry.Order} {FarmState.Cost(entry.Item)} монет";
            if(OrderButton(status,state.CanBuy(entry.Item),bottom))
                game.MakeCatalogOrder(entry.Item);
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
            GUI.Label(rect,text,button);
            return active && View.Click(rect);
        }

    }
}
