using UnityEngine;
using UnityEngine.InputSystem;

namespace Quadrifoglio
{
    public sealed class FieldJournal : MonoBehaviour
    {
        FieldSession game;
        GUIStyle type;
        readonly Color paper = new(.94f,.85f,.70f), ink = new(.035f,.058f,.075f), faint = new(.12f,.16f,.18f);
        readonly Color overlay = new(.019f,.038f,.052f,.92f);
        readonly Color honey=new(.98f,.77f,.50f), track=new(.40f,.43f,.43f);
        float width, height;
        Vector2 pointer, clickPoint;
        bool pendingClick;
        int page,mapPlot;
        static readonly string[] ShortNames={"Grove","Orchard","Mill","Meadow"};
        static readonly string[] MapPages={"Overview","Rabbit Fold","Mulberry Grove","Old Orchard","Mill Rise","Long Meadow"};
        static readonly Upgrade[][] Training={
            new[]{Upgrade.Hand,Upgrade.Basket,Upgrade.Reach},new[]{Upgrade.Rake,Upgrade.Scythe,Upgrade.Rhythm},new[]{Upgrade.Stride,Upgrade.Hauling,Upgrade.Eye},
            new[]{Upgrade.Brush,Upgrade.Mower,Upgrade.Tractor},new[]{Upgrade.Trailer,Upgrade.Unload}};
        static readonly string[] Tabs={"Harvest","Tools","Character","Machinery","Trailer","Field map","Post route"};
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
            RouteDialogue();
            string objective=game.Story.Objective;
            float noteWidth=LabelWidth(objective,14,true)+59;
            Fill(18,19,noteWidth,36,new Color(.12f,.09f,.065f,.35f));
            Fill(18,16,noteWidth,36,paper);
            Fill(18,16,3,36,new Color(.51f,.15f,.085f));
            GUI.DrawTexture(new Rect(27,22,29,23),game.FarmStamp,ScaleMode.ScaleToFit);
            Text(63,17,noteWidth-49,34,objective,14,ink,true);
            Fill(width-259,16,241,51,overlay);
            Text(width-248,19,145,20,$"Basket   {ledger.Stems} / {ledger.Capacity}",15,paper,true);
            Text(width-101,19,71,20,HarvestLedger.Money(ledger.Cents),15,paper,true,TextAnchor.MiddleRight);
            Text(width-248,39,220,20,game.Bearing,13,Color.white);
            Meter(width-248,61,219,2,(float)ledger.Stems/ledger.Capacity);
            foreach(var point in game.StrokeMarks){
                var v=game.ProjectMark(point);if(v.z<=0 || v.x<=0 || v.x>=1 || v.y<=0 || v.y>=1)continue;
                float mx=v.x*width,my=(1-v.y)*height;
                Fill(mx-2,my-2,5,5,overlay);Fill(mx-1,my-1,3,3,honey);
            }
            Fill(width/2-2,height/2-2,4,4,ink); Fill(width/2-1,height/2-1,2,2,Color.white);
            float opacity = game.Feedback.CountOpacity;
            if (opacity > 0f)
            {
                float y = height * .5f - 26f - (1f - opacity) * 13f;
                string count = $"+{game.Feedback.LastCount}";
                Text(width/2+13,y+1,48,24,count,17,new Color(0,0,0,opacity),true);
                Text(width/2+12,y,48,24,count,17,new Color(1,1,1,opacity),true);
            }
            float phase=game.RhythmPhase;
            if(phase>=0){
                float x=width*.5f-41,y=height*.5f+17;
                Fill(x-2,y-2,86,9,overlay);
                Fill(x,y,82,5,track);
                float window=82*ToolRhythm.Open/ToolRhythm.Close;
                Fill(x+window,y,82-window,5,honey);
                Fill(x+phase*80,y-2,2,9,Color.white);
                if(game.BeatReady)Text(x-40,y+6,162,21,"Swing now",15,Color.white,true,TextAnchor.MiddleCenter);
            }
            if (ledger.OwnsCart)
            {
                Fill(width-259,69,241,28,overlay);
                Meter(width-248,92,219,2,(float)ledger.CartLoad/ledger.CartCapacity);
                Text(width-248,70,219,20,$"Cart   {ledger.CartLoad} / {ledger.CartCapacity}",15,Color.white);
            }
            if (!string.IsNullOrEmpty(game.Prompt)) ActionPrompt();
            if (!string.IsNullOrEmpty(game.Notice)) Banner(game.Ledger.OwnsCart && game.Sale.ReceiptOpacity>0?146:118,game.Notice);
            if(game.Power.Powered)
            {
                Fill(20,height-84,830,31,overlay);
                Meter(32,height-56,806,3,game.Power.Reserve);
                Text(32,height-81,810,24,game.Power.Status,16,game.Power.Reserve<.12f?new Color(1,.74f,.42f):Color.white,true);
            }
            else if (ledger.Owns(FieldTool.Rake) || ledger.Owns(FieldTool.Scythe) || ledger.Owns(FieldTool.Brush))
            {
                string tools = "1  Hand" + (ledger.Owns(FieldTool.Rake) ? "     2  Rake" : "") + (ledger.Owns(FieldTool.Scythe) ? "     3  Scythe" : "") + (ledger.Owns(FieldTool.Brush) ? "     4  Brush cutter" : "");
                string equipped=$"{tools}     ·     {HarvestLedger.ToolName(ledger.Equipped)} equipped";
                float w=LabelWidth(equipped,13,false)+20;
                Fill(18,height-68,w,23,overlay);
                Text(28,height-68,w-16,23,equipped,13,paper);
            }
            string controls=game.Power.Mounted?"W/S  Drive     A/D  Steer     Hold click  Cut     Q  Ignition     G  Step down":
                game.Power.Powered?"WASD  Move     Hold click  Cut     Q  Ignition     1  Hand":
                game.PushingCart?"WASD  Push cart     F  Park":"WASD  Move     Shift  Run";
            if(game.Power.CanPour)controls+="     Hold R  Pour can";
            controls+="     Tab  Journal     Esc  Pause";
            float controlWidth=Mathf.Min(width-36,LabelWidth(controls,13,false)+20);
            Fill(18,height-41,controlWidth,23,overlay);
            Text(28,height-41,controlWidth-14,23,controls,13,Color.white);
        }

        float LabelWidth(string value,int size,bool bold)
        {
            type.fontSize=size;type.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            return Mathf.Ceil(type.CalcSize(new GUIContent(value)).x);
        }

        void Meter(float x,float y,float w,float h,float value)
        {
            Fill(x,y,w,h,track);
            if(value>0)Fill(x,y,w*Mathf.Clamp01(value),h,honey);
        }

        void ActionPrompt()
        {
            string label=game.Prompt;
            int split=label.IndexOf('·');
            string key=split<0?"":label.Substring(0,split).Trim();
            bool action=key is "E" or "F" or "G" or "Q" or "1" or "Click" or "Hold E" or "Hold R" or "Hold click";
            if(action)label=label.Substring(split+1).Trim();
            if(game.StrokeMarks.Count>1)label+=$"   ·   {game.StrokeMarks.Count} stems";
            bool pump=game.Power.Station==FarmStation.Pump;
            float keyWidth=action?Mathf.Max(26,key.Length*8+14):0;
            type.fontSize=16;type.fontStyle=FontStyle.Normal;
            float w=Mathf.Clamp(type.CalcSize(new GUIContent(label)).x+keyWidth+(action?36:24),80,width-48);
            float x=(width-w)/2,y=height*.61f;
            Fill(x,y,w,34,overlay);
            if(action){
                Fill(x+6,y+5,keyWidth,24,honey);
                Text(x+6,y+5,keyWidth,24,key,14,ink,true,TextAnchor.MiddleCenter);
            }
            Text(x+keyWidth+(action?13:7),y,w-keyWidth-(action?18:14),34,label,16,Color.white,false,TextAnchor.MiddleCenter);
            if(game.Power.Unloading)Meter(x,y+32,w,3,game.Power.UnloadProgress);
            else if(pump){
                Meter(x,y+32,w,3,game.Power.PumpLevel(Keyboard.current!=null && Keyboard.current.leftShiftKey.isPressed));
                if(game.Power.SpentAtPump>0)Text(x,y+37,w,20,"Petrol  −"+HarvestLedger.Money(game.Power.SpentAtPump),15,Color.white,true,TextAnchor.MiddleCenter);
            }
        }
        void RouteBook(float x,float y)
        {
            var post=game.Post;
            Text(x,y,365,24,$"Ada's errands    {post.JobsDone}/3",18,ink,true);
            Text(x,y+30,365,27,post.Title,19,ink,true);
            type.wordWrap=true;
            Text(x,y+65,350,57,post.Task,16,ink,false,TextAnchor.UpperLeft);
            type.wordWrap=false;
            Text(x,y+126,358,26,post.Reward,15,faint);
            if(post.JobsDone<3){
                if(Button(x,y+161,189,32,post.Tracking?"Stop tracking errand":"Track Ada’s errand",true))game.TrackPost();
            }
            if(post.CacheFound)Text(x+(post.JobsDone<3?198:0),y+162,174,30,"Carrot fund  ·  $0.27",14,ink);
            Fill(x+373,y+2,1,188,faint);
            Text(x+390,y,430,25,$"Enamel pins    {post.Pins}/5",18,ink,true);
            for(int i=0;i<PostRoute.PinNames.Length;i++)
            {
                bool found=post.OwnsPin(i);
                Text(x+390,y+29+i*25,126,24,(found?"✓  ":"·  ")+PostRoute.PinNames[i],15,found?ink:faint,found);
                Text(x+519,y+29+i*25,303,24,PostRoute.PinHints[i],15,faint);
            }
            Text(x+390,y+163,430,25,post.Pins==5?"Set complete  ·  +25 cm reach applied":"Complete the set for +25 cm picking reach.",15,ink,true);
        }
        void RouteDialogue()
        {
            string line=game.Post.Line;
            if(line==null)return;
            float x=width/2-350,y=height-159;
            Fill(x,y,700,59,overlay);
            type.wordWrap=true;
            Text(x+14,y+3,672,53,line,16,paper,false,TextAnchor.MiddleCenter);
            type.wordWrap=false;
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
            float w=Mathf.Min(width-46,Mathf.Max(540,message.Length*8.6f));
            Fill((width-w)/2,y,w,32,overlay);
            Text((width-w)/2+4,y+4,w-8,24,message,16,Color.white,false,TextAnchor.MiddleCenter);
        }

        void Journal()
        {
            float x = (width-876)/2, y = (height-418)/2;
            PaperPanel(x,y,876,418,page==6?"Post route":page==5?"Field map":"Skills");
            for(int i=0;i<Tabs.Length;i++)
                if(Button(x+26+i*119,y+87,113,34,Tabs[i],i!=page))page=i;
            if(page==6) RouteBook(x+26,y+137);
            else if(page==5) Map(x+26,y+137);
            else for(int i=0;i<Training[page].Length;i++){
                var item=Training[page][i];
                string description=item switch{
                    Upgrade.Hand=>"Stems picked per click",Upgrade.Basket=>"Stems you can carry",Upgrade.Reach=>"Picking distance",
                    Upgrade.Rake=>"Extra stems per stroke",Upgrade.Scythe=>"Stems per swing beyond grip",Upgrade.Rhythm=>"Link swings and brush-cutter turns",
                    Upgrade.Stride=>"Walking speed",Upgrade.Hauling=>"Cart capacity and pushing speed",Upgrade.Eye=>"Read your last pass and uncut patches",
                    Upgrade.Brush=>"Brush cutter throughput",Upgrade.Mower=>"Mower width and throughput",Upgrade.Tractor=>"Header width and throughput",
                    Upgrade.Trailer=>"Stems per trailer",_=>"Seconds to empty a trailer"};
                UpgradeColumn(x+26+i*289,y+141,item,HarvestLedger.SkillName(item),description);}
            Footer(x,y+56,876,page==6 ? "Look at a find or speak to Ada with E." : page==5 ? $"{game.Field.Harvested:N0} / {CloverField.Total:N0} harvested" :
                "Buy equipment at the workshop beyond the rabbit pen.","Back to field   [Tab]");
        }

        void Map(float x,float y)
        {
            var world=game.Field.Meadows;var pos=game.PlayerPosition;
            int eye=game.Ledger.Level(Upgrade.Eye);
            for(int i=0;i<MapPages.Length;i++)
                if(Button(x,y+i*30,170,26,MapPages[i],i!=mapPlot))mapPlot=i;
            var rect=new Rect(x+186,y,440,185);
            Fill(rect.x,rect.y,rect.width,rect.height,faint);
            var field=game.Field;var fold=new Rect(-9.15f,-6.71f,18.3f,13.42f);
            var p=mapPlot>=2?world.Parcels[mapPlot-2]:null;
            var bounds=mapPlot==0?new Rect(-18,-20,486,272):p==null?fold:p.Bounds;
            Vector2 Pixel(Vector3 v)=>new(rect.x+(v.x-bounds.x)/bounds.width*rect.width,
                rect.yMax-(v.z-bounds.y)/bounds.height*rect.height);
            void Tile(Rect boundsOfPlot,Texture texture){
                var pt=Pixel(new Vector3(boundsOfPlot.x,0,boundsOfPlot.yMax));
                var tile=new Rect(pt.x,pt.y,rect.width*boundsOfPlot.width/bounds.width,rect.height*boundsOfPlot.height/bounds.height);
                if(eye>=2)GUI.DrawTexture(tile,texture,ScaleMode.StretchToFill,false);else Fill(tile.x,tile.y,tile.width,tile.height,new Color(.57f,.59f,.47f));
            }
            field.FlushStarterMap();
            if(mapPlot==0){
                Tile(fold,field.StarterMap);
                for(int n=0;n<world.Parcels.Length;n++){
                    var parcel=world.Parcels[n];Tile(parcel.Bounds,parcel.Map);
                    var mid=Pixel(new Vector3(parcel.Bounds.center.x,0,parcel.Bounds.center.y));
                    Text(mid.x-32,mid.y-9,64,18,ShortNames[n],12,Color.white,true,TextAnchor.MiddleCenter);}
            }else Tile(bounds,p==null?field.StarterMap:p.Map);
            bool Inside(Vector3 v)=>bounds.Contains(new Vector2(v.x,v.z));
            if(eye>=1 && world.HasTrack && Inside(world.LastEnd) && Inside(world.LastStart)){
                var a=Pixel(world.LastStart);var b=Pixel(world.LastEnd);
                int dots=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/2));
                for(int i=0;i<=dots;i++){var dot=Vector2.Lerp(a,b,i/(float)dots);
                    Fill(dot.x-1,dot.y-1,3,3,new Color(.96f,.75f,.40f));}}
            if(Inside(pos)){var pin=Pixel(pos);Fill(pin.x-3,pin.y-3,6,6,Color.white);}
            int cut=mapPlot==0?field.Harvested:p==null?field.StarterCut:p.Harvested;
            int total=mapPlot==0?CloverField.Total:p==null?660:p.Count;
            Text(x+644,y,174,35,MapPages[mapPlot],19,ink,true);
            Text(x+644,y+39,178,27,$"{cut:N0} cut",15,ink);
            Text(x+644,y+65,178,27,$"{total-cut:N0} standing",15,ink);
            Text(x+644,y+106,178,22,"White dot · You",14,faint);
            Text(x+644,y+129,178,22,eye>=1?"Gold line · Last pass":"Keen Eye I · Last pass",14,faint);
            Text(x+644,y+152,178,22,eye>=2?"Pale · Uncut patches":"Keen Eye II · Patches",14,faint);
            if(mapPlot>0 && Button(x+644,y+180,176,27,game.GuidedPlot==mapPlot?"Clear destination":"Guide to entrance",true))game.GuideToPlot(mapPlot);
        }

        void PaperPanel(float x,float y,float w,float h,string title)
        {
            Fill(x-4,y+4,w+8,h+2,ink);
            Fill(x,y,w,h,paper);
            var wash=GUI.color; GUI.color=new Color(1,1,1,.24f);
            GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),game.PaperGrain,new Rect(0,0,3,2));
            GUI.color=wash;
            Fill(x+9,y+9,3,h-18,new Color(.69f,.40f,.32f));
            GUI.DrawTexture(new Rect(x+26,y+16,55,42),game.FarmStamp,ScaleMode.ScaleToFit);
            Text(x+94,y+19,w-338,43,title,32,ink,true);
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
                Button(x,y+151,246,37,item switch { Upgrade.Scythe => "Requires the scythe", Upgrade.Rhythm => "Requires a harvesting tool", Upgrade.Hauling=>"Requires the cart",Upgrade.Brush=>"Requires the brush cutter",Upgrade.Mower=>"Requires the mower",Upgrade.Tractor or Upgrade.Trailer or Upgrade.Unload=>"Requires the tractor", _ => "Requires the rake" },false);
            else if (ledger.Maxed(item)) Button(x,y+151,246,37,"Max level",false);
            else
            {
                int cost = ledger.Price(item);
                bool affordable = ledger.Cents >= cost;
                string label = affordable ? $"Buy   ·   {HarvestLedger.Money(cost)}" : $"{HarvestLedger.Money(cost)}  ·  Need {HarvestLedger.Money(cost-ledger.Cents)} more";
                if (Button(x,y+151,246,37,label,affordable)) game.Buy(item);
            }
        }

        void Subtitles()
        {
            Fill(0,0,width,25,overlay);
            Text(width-515,0,493,25,$"T   Auto-advance {(game.Story.AutoAdvance?"on":"off")}       Space   Next line       Enter   Skip scene",13,Color.white,false,TextAnchor.MiddleRight);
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
            var color = active ? (r.Contains(pointer) ? faint : ink) : new Color(.79f,.76f,.67f);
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
