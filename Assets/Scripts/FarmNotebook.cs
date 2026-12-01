using UnityEngine;
using static WheatHarvest.FarmBookView;

namespace WheatHarvest
{
    internal sealed class FarmNotebook
    {
        private static readonly (string Title, string Art, string First, string Second, string Note)[] Skills =
        {
            ("Крепкая охапка", null, "За ходку помещается на 32 колоска больше.",
                "За ходку помещается на 64 колоска больше.",
                "Помещается и за воротник. Но этот способ я тебе не советую."),
            ("Ловкий узел", "Twine", "Новый сноп каждые 0,65 с. Удерживай E у верстака.",
                "Новый сноп каждые 0,42 с. Удерживай E у верстака.",
                "Заяц на таком узле удержится. Правда, я давно не пробовал вязать зайцев."),
            ("Широкая косилка", "Mower", "Полоса покоса шире на 22%.",
                "Полоса покоса шире на 44%.",
                "Дважды отмерь, один раз скоси. К соседскому забору это тоже относится."),
            ("Прицеп", "Trailer", "Собирает пшеницу за косилкой. Вмещает один фургон. Разгрузка у амбара.",
                "Вмещает два фургона пшеницы. Разгрузка у амбара.",
                "Свой первый прицеп я сделал из кровати. Вот от него пружины и остались."),
            ("Послушный руль", "Steering", "Меньше разгон перед поворотом, легче идти по склону.",
                "Ещё более резвый поворот на малом ходу и лучше проходимость на склоне.",
                "Раньше я ездил прямо. И особенно прямо на поворотах.")
        };

        private static readonly Color Ink = FarmWorld.Hex(0x413b32);
        private static readonly Color Clay = FarmWorld.Hex(0x795548);
        private static readonly Color Rule = new Color(.36f,.25f,.18f,.18f);
        private static readonly Color PaperTag = FarmWorld.Hex(0xe4cfa6);
        private static readonly Color ActiveTag = FarmWorld.Hex(0xd0a780);
        private static readonly Color Checked = FarmWorld.Hex(0xc2c49b);
        private readonly GUIStyle title, heading, body, small, note, button, centered;
        private readonly Texture2D[] art;
        private int selected;
        private bool showMilestones;
        private Vector2 pointer;
        private Rect pressed;

        internal FarmBookView View { get; }

        internal FarmNotebook(Transform book)
        {
            View = new FarmBookView(book,.394f,.254f,.61f);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Font hand = Resources.Load<Font>("Letters/Caveat") ?? font;
            body = Style(font,25);
            small = Style(font,19);
            heading = Style(font,31,FontStyle.Bold);
            title = Style(hand,52);
            note = Style(hand,32);
            note.normal.textColor = Clay;
            button = Style(font,21,FontStyle.Bold,TextAnchor.MiddleCenter);
            centered = Style(font,20,FontStyle.Bold,TextAnchor.MiddleCenter);
            art = System.Array.ConvertAll(Skills, skill =>
                skill.Art == null ? null : Resources.Load<Texture2D>("CatalogArt/" + skill.Art));
        }

        internal void Draw(HarvestGame game, Camera camera, FarmState farm)
        {
            if (!View.PageMatrix(camera,out Matrix4x4 matrix,out pointer))
                return;
            EventType input = Event.current.type;
            if (input == EventType.MouseDown)
                pressed = default;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = matrix;

            if (Tab(new Rect(27,0,156,36),"Навыки",!showMilestones)) showMilestones=false;
            if (Tab(new Rect(191,0,126,36),"Вехи",showMilestones)) showMilestones=true;
            if (Tab(new Rect(847,0,130,36),"Закрыть",false)) game.CloseFarmBook();

            GUI.Label(new Rect(36,60,426,68),"Тетрадь мастера",title);
            Fill(new Rect(36,134,418,2),Clay);
            Fill(new Rect(545,134,419,2),Clay);
            var points = new Rect(700,75,264,40);
            Fill(points,PaperTag);
            GUI.Label(points,$"Очки навыков   {farm.progress.Points}",centered);

            if (showMilestones)
                DrawMilestones(farm.progress);
            else
                DrawSkills(game,farm);
            GUI.matrix = previous;
            if (input == EventType.MouseUp)
                pressed = default;
        }

        private bool Tab(Rect rect,string text,bool active)
        {
            Fill(rect,active?ActiveTag:PaperTag);
            GUI.Label(rect,text,button);
            return Click(rect);
        }

        private bool Click(Rect rect)
        {
            Event input = Event.current;
            if (input.button != 0 || !rect.Contains(pointer))
                return false;
            if (input.type == EventType.MouseDown)
            {
                pressed = rect;
                input.Use();
            }
            else if (input.type == EventType.MouseUp && pressed == rect)
            {
                input.Use();
                return true;
            }
            return false;
        }

        private void DrawSkills(HarvestGame game, FarmState farm)
        {
            FarmProgress progress = farm.progress;
            bool tractorLocked = farm.machine != MachineStage.Owned;
            for (int i=0; i<Skills.Length; i++)
            {
                FarmSkill skill = (FarmSkill)i;
                bool locked = tractorLocked && FarmProgress.IsTractorSkill(skill);
                int rank = progress.Rank(skill);
                var row = new Rect(36,166+i*80,418,60);
                Fill(row,i==selected?ActiveTag:locked?FarmWorld.Hex(0xe4d7b8):PaperTag);
                if (Click(row)) selected=i;
                GUI.Label(new Rect(row.x+13,row.y+15,288,34),Skills[i].Title,body);
                if (locked)
                    GUI.Label(new Rect(row.xMax-112,row.y+18,108,29),"Под замком",small);
                else
                    DrawRanks(row,rank);
                Fill(new Rect(row.x,row.yMax+9,row.width,1),Rule);
            }

            FarmSkill current = (FarmSkill)selected;
            var entry = Skills[selected];
            int learned = progress.Rank(current);
            GUI.Label(new Rect(545,159,418,47),entry.Title,heading);
            bool lockedCurrent = tractorLocked && FarmProgress.IsTractorSkill(current);
            GUI.Label(new Rect(545,214,419,33), lockedCurrent ? "Трактор под замком" : learned == 2 ? "Освоено" : $"Ступень {learned+1} из 2",small);
            string effect = learned == 0 ? entry.First : entry.Second;
            GUI.Label(new Rect(545,259,419,104),effect,body);
            string remark = lockedCurrent ? FarmCatalog.TractorHint(farm.machine) : entry.Note;
            GUI.Label(new Rect(545,355,419,139),remark,note);
            if (current == FarmSkill.Tie && !farm.Owns(Purchase.Twine))
                GUI.Label(new Rect(545,491,227,71),"Для работы нужна бечёвка из каталога.",small);
            if (art[selected] != null && !lockedCurrent)
                GUI.DrawTexture(new Rect(785,455,161,103),art[selected],ScaleMode.ScaleToFit);
            if (lockedCurrent || learned == 2)
                return;

            int cost = progress.Cost(current);
            var buy = new Rect(545,578,329,56);
            bool affordable = progress.Points >= cost;
            Fill(buy,affordable?Checked:PaperTag);
            string price = cost == 1 ? "1 очко" : "2 очка";
            GUI.Label(buy,affordable?$"Освоить за {price}":$"Нужно {price}",button);
            if (affordable && Click(buy))
                game.LearnFarmSkill(current);
        }

        private static void DrawRanks(Rect row,int rank)
        {
            float x = row.xMax-91, y = row.center.y-8;
            Fill(new Rect(x+10,y+7,51,2),Clay);
            for (int i=0; i<2; i++)
            {
                var step = new Rect(x+i*46,y,17,17);
                Fill(step,Clay);
                if (i>=rank)
                    Fill(new Rect(step.x+3,step.y+3,11,11),PaperTag);
            }
        }

        private void DrawMilestones(FarmProgress progress)
        {
            for (int i=0; i<FarmProgress.Milestones.Length; i++)
            {
                var entry = FarmProgress.Milestones[i];
                float x = i<5 ? 36 : 545;
                float y = 159+(i%5)*89;
                bool done = progress.Has(entry.Milestone);
                var token = new Rect(x,y+3,63,38);
                Fill(token,done?Checked:PaperTag);
                GUI.Label(token,done?$"✓ +{entry.Points}":$"+{entry.Points}",centered);
                GUI.Label(new Rect(x+77,y,341,64),entry.Title,body);
                Fill(new Rect(x,y+68,418,1),Rule);
            }
        }

        private static GUIStyle Style(Font font,int size,FontStyle weight = FontStyle.Normal,
            TextAnchor align = TextAnchor.UpperLeft)
        {
            var style = new GUIStyle { font=font,fontSize=size,fontStyle=weight,alignment=align,wordWrap=true };
            style.normal.textColor=Ink;
            style.hover.textColor=Clay;
            style.active.textColor=Ink;
            return style;
        }
    }
}
