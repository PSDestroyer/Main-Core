using UnityEngine;
using UnityEngine.InputSystem;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal : MonoBehaviour
    {
        FieldSession game;
        GUIStyle type;
        readonly Color paper = new(.94f,.85f,.70f), ink = new(.035f,.058f,.075f), faint = new(.12f,.16f,.18f);
        readonly Color overlay = new(.075f,.174f,.17f,.95f);
        readonly Color honey=new(.98f,.77f,.50f), track=new(.39f,.47f,.42f);
        float width, height;
        Vector2 pointer, clickPoint;
        bool pendingClick;
        int mapPlot;
        float Scale => Mathf.Min(Screen.width / 960f, Screen.height / 560f);

        void Update()
        {
            bool inJournal = game && game.ScreenMode==FieldSession.View.Journal;
            bool openedWithClick = inJournal && !journalOpen && game.Controls.Pressed(FarmAction.Journal) &&
                !game.Controls.Pressed(FarmAction.Journal,allowPrimaryClick:false);
            if (inJournal) UpdateUpgradeJournal();
            else
            {
                journalOpen = false;
                draggingToolScroll = false;
            }
            if (!game || game.ScreenMode == FieldSession.View.Field)
            {
                pendingClick = false;
                return;
            }
            if (UpdateSettingsBinding() || Mouse.current is not Mouse mouse || openedWithClick)
            {
                pendingClick=false;
                return;
            }
            var position = mouse.position.ReadValue();
            pointer = new Vector2(position.x, Screen.height - position.y) / Scale;
            if (inJournal && UpdateToolScroll(mouse))
            {
                pendingClick = false;
                return;
            }
            if (mouse.leftButton.wasPressedThisFrame)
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
            InitializeLinenStyle();
            float scale = Scale;
            width = Screen.width/scale; height = Screen.height/scale;
            var old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            if (game.ScreenMode == FieldSession.View.Field) Hud();
            else if(game.ScreenMode==FieldSession.View.Keepsake) KeepsakeCard();
            else if (game.ScreenMode == FieldSession.View.Film) Subtitles();
            else if (game.ScreenMode == FieldSession.View.Conversation) GrandpaConversation();
            else if (game.ScreenMode == FieldSession.View.Found) Ending();
            else if (game.ScreenMode != FieldSession.View.Discovery)
            {
                Fill(0,0,width,height,new Color(.05f,.07f,.04f,game.ScreenMode==FieldSession.View.Journal?.30f:.48f));
                if (game.ScreenMode == FieldSession.View.Journal) Journal();
                else if(game.ScreenMode==FieldSession.View.Settings)SettingsPanel();
                else MessagePanel();
            }
            if (game.ScreenMode==FieldSession.View.Field || game.ScreenMode==FieldSession.View.Film && game.Story.Film==StoryFilm.Supper)
                SaleReceipt();
            if (Event.current.type == EventType.Repaint) pendingClick = false;
            GUI.matrix = old;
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
            string binding=key switch
            {
                "E"=>"{Interact}", "F"=>"{Cart}", "G"=>"{Dismount}", "Q"=>"{Ignition}", "1"=>"{Hand}",
                "Click"=>"{Harvest}", "Hold E"=>"Hold {Interact}", "Hold R"=>"Hold {Refuel}",
                "Hold Space"=>"Hold {Jump}", "Hold click"=>"Hold {Harvest}", _=>null
            };
            bool action=binding!=null;
            if (action) label=label.Substring(split+1).Trim();
            if(game.StrokeMarks.Count>1)label+=$"   ·   {game.StrokeMarks.Count} stems";
            float keyWidth=action?Mathf.Max(26,LinenWidth(binding,12,true)+13):0;
            float w=Mathf.Clamp(LinenWidth(label,16)+keyWidth+(action?36:24),80,width-48);
            float x=(width-w)/2,y=height*.61f;
            LinenCard(new Rect(x,y,w,34));
            if(action)Keycap(x+7,y+7,keyWidth,binding);
            LinenText(new Rect(x+keyWidth+(action?13:7),y,w-keyWidth-(action?18:14),34),
                label,16,oliveInk,false,TextAnchor.MiddleCenter);
            if(game.Power.Unloading)OliveProgress(new Rect(x+7,y+29,w-14,3),game.Power.UnloadProgress);

        }
        void SaleReceipt()
        {
            float alpha=game.Sale.ReceiptOpacity;
            if (alpha<=0) return;
            float y=game.ScreenMode==FieldSession.View.Film ? 32 : WalletBottom+8;
            float w=LinenWidth(game.Sale.Receipt,15,true)+22;
            var rect=new Rect(width-w-20,y,w,28);
            var tint=GUI.color;
            GUI.color=new Color(tint.r,tint.g,tint.b,tint.a*alpha);
            LinenCard(rect);
            LinenText(rect,game.Sale.Receipt,15,oliveInk,true,TextAnchor.MiddleCenter);
            GUI.color=tint;
        }

        void Map(float x,float y)
        {
            var world=game.Field.Meadows;var pos=game.PlayerPosition;
            int eye=game.Ledger.Level(Upgrade.Eye);
            string PageName(int i)=>i==0?"Overview":game.PlotProgress(i).Name;
            void MapCaption(string caption,float offset,float rowHeight,int size,Color color,bool bold=false)
            {
                const float w=178;
                LinenText(new Rect(x+644,y+offset,w,rowHeight),caption,FitLinenSize(caption,w,size,bold),color,bold);
            }
            for(int i=0;i<world.Parcels.Length+2;i++)
            {
                var rowRect=new Rect(x,y+i*25,172,23);
                if(TakeClick(rowRect))mapPlot=i;
                if(i==mapPlot)Rounded(rowRect,oliveWash,4);
                bool selected=i==mapPlot;
                if (i>0) LinenText(new Rect(rowRect.x+8,rowRect.y,18,rowRect.height),i.ToString(),13,oliveInk,selected);
                string title=PageName(i);
                float indent=i==0?8:26, w=rowRect.width-indent-7;
                LinenText(new Rect(rowRect.x+indent,rowRect.y,w,rowRect.height),title,FitLinenSize(title,w,14,selected),oliveInk,selected);
            }
            var rect=new Rect(x+186,y,440,175);
            Fill(rect.x,rect.y,rect.width,rect.height,new Color(.72f,.72f,.59f));
            var field=game.Field;var fold=new Rect(-9.15f,-6.71f,18.3f,13.42f);
            var p=mapPlot>=2?world.Parcels[mapPlot-2]:null;
            var bounds=mapPlot==0?new Rect(-73,-46,541,370):p==null?fold:p.Bounds;
            if(mapPlot>0){
                float dx=bounds.width*.10f,dz=bounds.height*.14f;
                bounds=Rect.MinMaxRect(bounds.xMin-dx,bounds.yMin-dz,bounds.xMax+dx,bounds.yMax+dz);
            }
            Vector2 Pixel(Vector3 v)=>new(rect.x+(v.x-bounds.x)/bounds.width*rect.width,
                rect.yMax-(v.z-bounds.y)/bounds.height*rect.height);
            void Tile(Rect boundsOfPlot,Texture texture,bool open=true){
                var pt=Pixel(new Vector3(boundsOfPlot.x,0,boundsOfPlot.yMax));
                var tile=new Rect(pt.x,pt.y,rect.width*boundsOfPlot.width/bounds.width,rect.height*boundsOfPlot.height/bounds.height);
                Fill(tile.x-1,tile.y-1,tile.width+2,tile.height+2,faint);
                if(!open)Fill(tile.x,tile.y,tile.width,tile.height,new Color(.51f,.53f,.46f));
                else if(eye>=2)GUI.DrawTexture(tile,texture,ScaleMode.StretchToFill,false);else Fill(tile.x,tile.y,tile.width,tile.height,new Color(.47f,.59f,.43f));
                if(eye<2 || !open)
                    for(float row=tile.y+6;row<tile.yMax-2;row+=8)
                        Fill(tile.x+1,row,Mathf.Max(1,tile.width-2),1,new Color(.94f,.90f,.73f,.21f));
            }
            field.FlushStarterMap();
            if(mapPlot==0){
                if(game.Lore.Finds.Has(Discovery.WellSeal)){
                    var well=Pixel(game.Lore.Finds.Origin(Discovery.WellSeal));
                    Fill(well.x-3,well.y-3,6,6,honey);
                    Text(well.x+4,well.y-8,70,18,"Radura",12,ink,true);
                }
                Tile(fold,field.StarterMap);
                for(int n=0;n<world.Parcels.Length;n++){
                    var parcel=world.Parcels[n];Tile(parcel.Bounds,parcel.Map,parcel.IsOpen);
                    var mid=Pixel(new Vector3(parcel.Bounds.center.x,0,parcel.Bounds.center.y));
                    Text(mid.x-32,mid.y-9,64,18,parcel.ShortName,12,Color.white,true,TextAnchor.MiddleCenter);}
            }else{
                Tile(p==null?fold:p.Bounds,p==null?field.StarterMap:p.Map,p==null || p.IsOpen);
                if(p!=null){
                    var gate=Pixel(p.Entrance);
                    Fill(gate.x-5,gate.y-5,10,10,ink);Fill(gate.x-3,gate.y-3,6,6,honey);
                    float labelX=Mathf.Clamp(gate.x+8,rect.x+3,rect.xMax-44);
                    Text(labelX,gate.y-9,44,18,"Gate",13,ink,true);
                }
            }
            Text(rect.xMax-22,rect.y,20,17,"N",12,ink,true,TextAnchor.MiddleCenter);
            bool Inside(Vector3 v)=>bounds.Contains(new Vector2(v.x,v.z));
            if(eye>=1 && world.HasTrack && Inside(world.LastEnd) && Inside(world.LastStart)){
                var a=Pixel(world.LastStart);var b=Pixel(world.LastEnd);
                int dots=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/2));
                for(int i=0;i<=dots;i++){var dot=Vector2.Lerp(a,b,i/(float)dots);
                    Fill(dot.x-1,dot.y-1,3,3,new Color(.96f,.75f,.40f));}}
            if(mapPlot==0){
                var feeder=Pixel(Farmyard.FoldDishSite);
                Fill(feeder.x-4,feeder.y-4,8,8,ink);Fill(feeder.x-2,feeder.y-2,4,4,paper);
                var farm=Pixel(Farmyard.DishSite);
                Fill(farm.x-4,farm.y-4,8,8,ink);Fill(farm.x-2,farm.y-2,4,4,honey);
            }
            if(Inside(pos)){var pin=Pixel(pos);Fill(pin.x-3,pin.y-3,6,6,Color.white);}
            int cut=mapPlot==0?field.Harvested:p==null?field.StarterCut:p.Harvested;
            int total=p==null?CloverField.StarterCount:p.Count;
            if(mapPlot==0)Text(x+644,y,174,35,PageName(mapPlot),19,ink,true);
            else{
                var plate=p==null?FarmPlate.Rabbits:p.Plate;
                var uv=PostcardPaint.PlateUV(plate);
                // Print just the emblem from the parcel plaque beside the readable field name.
                if(p!=null){
                    var seal=new Rect(uv.x+.074f*uv.width,uv.y+.19f*uv.height,.26f*uv.width,.55f*uv.height);
                    GUI.DrawTextureWithTexCoords(new Rect(x+644,y+2,27,27),game.ValleyPlates,seal);
                }
                string name=PageName(mapPlot);
                float w=p==null?174:148;
                LinenText(new Rect(x+(p==null?644:677),y,w,34),name,FitLinenSize(name,w,17,true),oliveInk,true);
            }
            if(mapPlot==0){
                int open=1;foreach(var plot in world.Parcels)if(plot.IsOpen)open++;
                MapCaption($"{open} / {world.Parcels.Length+1} fields open",39,25,16,oliveInk,true);
                MapCaption(game.MapHarvestStatus,67,21,13,oliveInk,true);
                OliveProgress(new Rect(x+644,y+92,170,5),field.MapHarvestHundredths*.0001f);
                MapCaption($"{cut:N0} stems cut",101,23,14,oliveInk);
                MapCaption("Dark fields · Locked",124,21,13,faint);
                MapCaption("Gold · Farm   /   Ivory · Hutch",143,18,12,faint);
                MapCaption(eye>=1?"Gold line · Last pass":"Keen Eye I · Last pass",160,16,12,faint);
            }else{
                bool open=p==null || p.IsOpen;
                MapCaption(open?"Open for harvest":"Gate locked",35,21,16,oliveInk,true);
                MapCaption($"{cut:N0} / {total:N0}",59,21,15,oliveInk);
                OliveProgress(new Rect(x+644,y+84,170,5),(float)cut/total);
                int gate=open?mapPlot-1:mapPlot-2;
                if(gate<world.Parcels.Length){
                    MapCaption(open?"Next: "+world.Parcels[gate].Name:"Cut in "+field.PreviousField(gate),99,21,14,oliveInk,true);
                    MapCaption($"{Mathf.Min(field.GateCredit(gate),field.GateQuota(gate)):N0} / {field.GateQuota(gate):N0} stems",122,21,14,faint);
                    MapCaption(world.Parcels[gate].IsOpen?"Gate opened":field.GateReady(gate)?"Ready · {Interact} at the gate":"Local harvest target",146,21,14,faint);
                }else MapCaption(cut==total?"Meadow cleared":"Final field · Clear the meadow",101,45,13,oliveInk);
            }
            if(mapPlot==0){
                if(Button(x+186,y+180,204,27,game.GuidedPlot==-2?"Clear rabbit farm route":"Guide to rabbit farm",true))game.GuideToPlot(-2);
                if(Button(x+398,y+180,226,27,game.GuidedPlot==-3?"Clear hutch route":"Guide to Grandpa’s dish",true))game.GuideToPlot(-3);
                if(Button(x+644,y+180,176,27,game.GuidedPlot==-1?"Clear destination":"Guide to petrol",true))game.GuideToPlot(-1);
            }
            if(mapPlot>0 && Button(x+644,y+180,176,27,game.GuidedPlot==mapPlot?"Clear destination":"Guide to entrance",true))game.GuideToPlot(mapPlot);
        }

        static JournalIcon AchievementIcon(FarmAchievements.Entry entry)
        {
            if (entry==FarmAchievements.FirstRabbitSupper) return JournalIcon.Basket;
            if (entry==FarmAchievements.TracksAtGelseto) return JournalIcon.Pin;
            return JournalIcon.Clover;
        }

        void DrawAchievementStamp(float x,float y,float size,JournalIcon icon,bool earned)
        {
            Rounded(new Rect(x,y,size,size),earned?olive:rule,size*.5f);
            Rounded(new Rect(x+2,y+2,size-4,size-4),linen,(size-4)*.5f);
            if (earned)
                Rounded(new Rect(x+4,y+4,size-8,size-8),olive,(size-8)*.5f);
            float inset = size*.18f;
            DrawJournalIcon(new Rect(x+inset,y+inset,size-inset*2,size-inset*2),icon,earned?linen:oliveInk);
        }

        void AchievementNotice(FarmAchievements.Entry earned)
        {
            float x=width-280;
            float y=WalletBottom+8;
            LinenCard(new Rect(x,y,262,55));
            DrawAchievementStamp(x+10,y+8,39,AchievementIcon(earned),true);
            LinenText(new Rect(x+61,y+5,193,18),"Achievement earned",13,oliveInk);
            LinenText(new Rect(x+61,y+22,193,27),earned.Title,16,oliveInk,true);
        }

        void Ending()
        {
            const float w=DialogueWidth,h=68;
            float x=(width-w)*.5f,y=height-h-20;
            LinenCard(new Rect(x,y,w,h),10);
            LinenText(new Rect(x+18,y,238,h),"A promise kept",23,oliveInk,true);
            if (LinenButton(new Rect(x+264,y+16,171,36),"Return to the farm",true)) game.Story.ReturnToFarm();
            if (LinenButton(new Rect(x+445,y+16,166,36),"Search a new field",true,quiet:true)) game.Restart();
            if (LinenButton(new Rect(x+621,y+16,86,36),"Quit",true,quiet:true)) game.ExitGame();
        }

        void MessagePanel()
        {
            float x = width/2-236, y = height/2-99;
            LinenCard(new Rect(x,y,472,198),12);
            LinenText(new Rect(x+27,y+21,420,47),"Paused",30,oliveInk,true);
            Fill(x+28,y+92,416,1,rule);
            if (LinenButton(new Rect(x+28,y+118,146,42),"Resume",true)) game.Resume();
            if (LinenButton(new Rect(x+184,y+118,136,42),"Settings",true,quiet:true)) game.SetView(FieldSession.View.Settings);
            if (LinenButton(new Rect(x+330,y+118,114,42),"Quit",true,quiet:true)) game.ExitGame();
        }

        bool Button(float x,float y,float w,float h,string label,bool active,int fontSize=15)
            => LinenButton(new Rect(x,y,w,h),label,active,quiet:true,fontSize:fontSize);
        bool TakeClick(Rect rect)
        {
            if (!pendingClick || Event.current.type!=EventType.Repaint || !rect.Contains(clickPoint)) return false;
            pendingClick=false;
            return true;
        }
        void Text(float x,float y,float w,float h,string value,int size,Color color,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            LinenText(new Rect(x,y,w,h),value,size,color==ink?oliveInk:color,bold,align,type.wordWrap);
        }
        static void Fill(float x,float y,float w,float h,Color color) =>
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,0);
    }
}
