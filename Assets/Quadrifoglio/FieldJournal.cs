using UnityEngine;
using UnityEngine.InputSystem;

namespace Quadrifoglio
{
    public sealed class FieldJournal : MonoBehaviour
    {
        FieldSession game;
        GUIStyle type;
        readonly Color paper = new(.9f,.89f,.86f), ink = new(.13f,.13f,.12f), faint = new(.39f,.39f,.37f);
        readonly Color overlay = new(.065f,.065f,.065f,.84f);
        float width, height;
        Vector2 pointer, clickPoint;
        bool pendingClick, toolSkills;
        float Scale => Mathf.Min(Screen.width / 960f, Screen.height / 560f);

        void Update()
        {
            if (!game || game.ScreenMode == FieldSession.View.Field || Mouse.current == null)
            {
                pendingClick = false;
                return;
            }
            var position = Mouse.current.position.ReadValue();
            pointer = new Vector2(position.x, Screen.height - position.y) / Scale;
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                clickPoint = pointer;
                pendingClick = true;
            }
        }

        public void Initialize(FieldSession session) => game = session;

        void OnGUI()
        {
            if (!game) return;
            type ??= new GUIStyle(GUI.skin.label) { padding = new RectOffset(), margin = new RectOffset(), clipping = TextClipping.Clip, wordWrap = false };
            float scale = Scale;
            width = Screen.width/scale; height = Screen.height/scale;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            if (game.ScreenMode == FieldSession.View.Field) Hud();
            else if (game.ScreenMode == FieldSession.View.Film) Subtitles();
            else if (game.ScreenMode == FieldSession.View.Found) Ending();
            else if (game.ScreenMode != FieldSession.View.Discovery)
            {
                Fill(0,0,width,height,new Color(0,0,0,.48f));
                if (game.ScreenMode == FieldSession.View.Journal) Journal();
                else MessagePanel();
            }
            if (game.ScreenMode==FieldSession.View.Field || game.ScreenMode==FieldSession.View.Film && game.Story.Film==StoryFilm.Supper)
                SaleReceipt();
            if (Event.current.type == EventType.Repaint) pendingClick = false;
            GUI.matrix = old;
        }

        void Hud()
        {
            var ledger = game.Ledger;
            Fill(20,20,340,63,overlay);
            Text(34,26,255,24,"QUADRIFOGLIO",19,Color.white,true);
            Text(34,53,319,22,game.Story.Objective,14,Color.white);
            Fill(width-236,20,216,63,overlay);
            Text(width-221,29,110,23,$"Basket   {ledger.Stems} / {ledger.Capacity}",16,Color.white,true);
            Text(width-112,29,76,23,HarvestLedger.Money(ledger.Cents),16,Color.white,true,TextAnchor.MiddleRight);
            Text(width-221,55,196,22,game.Story.Location,14,Color.white);
            Fill(width/2-2,height/2-2,4,4,ink); Fill(width/2-1,height/2-1,2,2,Color.white);
            float opacity = game.Feedback.CountOpacity;
            if (opacity > 0f)
            {
                float y = height * .5f - 26f - (1f - opacity) * 13f;
                string count = $"+{game.Feedback.LastCount}";
                Text(width/2+13,y+1,48,24,count,17,new Color(0,0,0,opacity),true);
                Text(width/2+12,y,48,24,count,17,new Color(1,1,1,opacity),true);
            }
            if (game.BeatReady)
                Text(width/2-90,height/2+13,180,23,"Swing now",16,Color.white,true,TextAnchor.MiddleCenter);
            if (ledger.OwnsCart)
            {
                Fill(width-236,84,216,28,overlay);
                Text(width-221,87,202,22,$"Cart   {ledger.CartLoad} / {HarvestLedger.CartCapacity}",15,Color.white);
            }
            if (!string.IsNullOrEmpty(game.Prompt)) Banner(height*.61f,game.Prompt);
            if (!string.IsNullOrEmpty(game.Notice)) Banner(91,game.Notice);
            if (ledger.Owns(FieldTool.Rake) || ledger.Owns(FieldTool.Scythe))
            {
                string tools = "1  Hand" + (ledger.Owns(FieldTool.Rake) ? "     2  Rake" : "") + (ledger.Owns(FieldTool.Scythe) ? "     3  Scythe" : "");
                Fill(20,height-81,414,30,overlay);
                Text(32,height-77,396,22,$"{tools}       ·       Equipped: {HarvestLedger.ToolName(ledger.Equipped)}",14,Color.white);
            }
            Fill(20,height-47,785,29,overlay);
            Text(32,height-42,769,21,"WASD  Move     Shift  Run     Click  Harvest     E  Interact     Tab  Skills     Esc  Pause",14,Color.white);
        }
        void SaleReceipt()
        {
            float alpha=game.Sale.ReceiptOpacity;
            if (alpha<=0) return;
            float y=game.ScreenMode==FieldSession.View.Film ? 32 : game.Ledger.OwnsCart ? 114 : 85;
            Fill(width-236,y,216,28,new Color(overlay.r,overlay.g,overlay.b,overlay.a*alpha));
            Text(width-227,y,196,28,game.Sale.Receipt,16,new Color(.96f,.91f,.72f,alpha),true,TextAnchor.MiddleRight);
        }

        void Banner(float y,string message)
        {
            Fill(width/2-270,y,540,32,overlay);
            Text(width/2-265,y+4,530,24,message,16,Color.white,false,TextAnchor.MiddleCenter);
        }

        void Journal()
        {
            float x = (width-876)/2, y = (height-418)/2;
            PaperPanel(x,y,876,418,"Skills");
            if (Button(x+26,y+87,173,34,"Harvest & Haul",toolSkills)) toolSkills=false;
            if (Button(x+210,y+87,173,34,"Tools & Rhythm",!toolSkills)) toolSkills=true;
            if (toolSkills)
            {
                UpgradeColumn(x+26,y+141,Upgrade.Rake,"Rake","Extra stems per stroke · wider row");
                UpgradeColumn(x+315,y+141,Upgrade.Scythe,"Scythe","Extra stems per swing · wider cut");
                UpgradeColumn(x+604,y+141,Upgrade.Rhythm,"Rhythm","Click on “Swing now” for +2 stems");
            }
            else
            {
                UpgradeColumn(x+26,y+141,Upgrade.Hand,"Hand","Stems picked per click");
                UpgradeColumn(x+315,y+141,Upgrade.Basket,"Basket","Stems you can carry");
                UpgradeColumn(x+604,y+141,Upgrade.Reach,"Reach","How far you can reach");
            }
            Footer(x,y+56,876,"Aim at a tool at the stall and press E to buy it.","Back to field   [Tab]");
        }

        void PaperPanel(float x,float y,float w,float h,string title)
        {
            Fill(x-4,y+4,w+8,h+2,ink);
            Fill(x,y,w,h,paper);
            Text(x+26,y+19,w-270,43,title,32,ink,true);
            Text(x+w-236,y+25,210,28,$"Balance    {HarvestLedger.Money(game.Ledger.Cents)}",20,ink,true,TextAnchor.MiddleRight);
            Fill(x+26,y+75,w-52,1,faint);
        }

        void Footer(float x,float y,float w,string hint,string back)
        {
            Fill(x+26,y+298,w-52,1,faint);
            Text(x+26,y+311,w-264,30,string.IsNullOrEmpty(game.Notice) ? hint : game.Notice,15,ink);
            if (Button(x+w-207,y+308,181,38,back,true)) game.SetView(FieldSession.View.Field);
        }

        void UpgradeColumn(float x,float y,Upgrade item,string name,string description)
        {
            var ledger = game.Ledger;
            Text(x,y,249,35,name,26,ink,true);
            Text(x,y+38,249,24,description,15,faint);
            string quantity = HarvestLedger.Quantity(item,ledger.Size(item));
            if (!ledger.Maxed(item)) quantity += $"  →  {HarvestLedger.Quantity(item,ledger.NextSize(item))}";
            if (item == Upgrade.Rhythm)
                quantity = ledger.RhythmLevel switch { 0 => "Two linked swings", 1 => "Continuous swings", _ => "Continuous swings" };
            Text(x,y+72,249,42,quantity,item==Upgrade.Rhythm ? 22 : 26,ink,true);
            Text(x,y+120,249,22,$"Level {ledger.Level(item)} of {ledger.MaxLevel(item)}",14,faint);
            if (!ledger.CanTrain(item))
                Button(x,y+151,246,37,item switch { Upgrade.Scythe => "Requires the scythe", Upgrade.Rhythm => "Requires a rake or scythe", _ => "Requires the rake" },false);
            else if (ledger.Maxed(item)) Button(x,y+151,246,37,"Max level",false);
            else
            {
                int cost = ledger.Price(item);
                bool affordable = ledger.Cents >= cost;
                string label = affordable ? $"Buy   ·   {HarvestLedger.Money(cost)}" : $"Insufficient funds   ·   {HarvestLedger.Money(cost)}";
                if (Button(x,y+151,246,37,label,affordable)) game.Buy(item);
            }
        }

        void Subtitles()
        {
            Fill(0,0,width,25,overlay);
            Text(width-350,0,328,25,"Space   Next line       Enter   Skip scene",13,Color.white,false,TextAnchor.MiddleRight);
            Fill(0,height-102,width,102,overlay);
            float left=(width-850)/2;
            Text(left,height-93,850,25,game.Story.Speaker,16,paper,true);
            type.wordWrap=true;
            Text(left,height-67,850,56,game.Story.Caption,21,Color.white,false,TextAnchor.UpperLeft);
            type.wordWrap=false;
        }

        void Ending()
        {
            Fill(0,height-76,width,76,paper);
            Text(30,height-62,360,45,"A promise kept",29,ink,true);
            if (Button(width-330,height-57,177,39,"Search a new field",true)) game.Restart();
            if (Button(width-139,height-57,110,39,"Quit",true)) game.ExitGame();
        }

        void MessagePanel()
        {
            float x = width/2-236, y = height/2-99;
            Fill(x,y,472,198,paper);
            Text(x+27,y+21,420,47,"Paused",30,ink,true);
            if (Button(x+28,y+118,235,42,"Resume",true)) game.Resume();
            if (Button(x+279,y+118,165,42,"Quit",true)) game.ExitGame();
        }

        bool Button(float x,float y,float w,float h,string label,bool active)
        {
            var r = new Rect(x,y,w,h);
            var color = active ? (r.Contains(pointer) ? faint : ink) : new Color(.72f,.71f,.68f);
            Fill(x,y,w,h,color);
            bool clicked = active && pendingClick && Event.current.type == EventType.Repaint && r.Contains(clickPoint);
            if (clicked) pendingClick = false;
            Text(x+5,y,w-10,h,label,15,active ? Color.white : ink,true,TextAnchor.MiddleCenter);
            return clicked;
        }
        void Text(float x,float y,float w,float h,string value,int size,Color color,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            type.fontSize=size; type.fontStyle=bold?FontStyle.Bold:FontStyle.Normal; type.alignment=align;
            type.normal.textColor=color;
            GUI.Label(new Rect(x,y,w,h),value,type);
        }
        static void Fill(float x,float y,float w,float h,Color color) =>
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,0);
    }
}
