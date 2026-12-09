using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        enum JournalIcon
        {
            Hand, Rake, Scythe, Brush, Mower, Tractor, Combine, Basket, Grip, Stopwatch, Reach, Boot,
            Eye, Rhythm, Stems, Cart, Trailer, Unload, Book, Clover, Player, Coin, Pin,
            Wheel, CuttingWheel, CuttingBoot, RakeCapacity, ScytheCapacity, ThreeLeaf,
            Missions, Notes, Mail, Stamp, Folklore, Wrench, Archive, Check, Search, Lock, Footprints, Mailbag,
            Rabbit, Tree, Apple, Windmill, Sun, Photo, Leaf, Cup, Press, Flask, Badge, Arrow, Question, Guide,
            Droplet, Moon, Sprig, BookLeaf, BookLeafOutline, Well
        }

        // The HUD is composited into the project's linear color space.
        static readonly Color linen = new Color(.98f,.94f,.86f).linear;
        static readonly Color oliveInk = new Color(.20f,.25f,.13f).linear;
        static readonly Color olive = new Color(.34f,.40f,.21f).linear;
        static readonly Color oliveWash = new Color(.89f,.88f,.76f).linear;
        static readonly Color rule = new Color(.75f,.71f,.57f).linear;
        static readonly Color clay = new Color(.61f,.30f,.20f).linear;
        static readonly Color shadow = new Color(.16f,.14f,.10f,.26f).linear;

        static readonly (FieldTool Tool,string Key)[] quickSlots =
        {
            (FieldTool.Hand,"{Hand}"), (FieldTool.Rake,"{Rake}"), (FieldTool.Scythe,"{Scythe}"), (FieldTool.Brush,"{Brush}")
        };

        [System.NonSerialized] GUIStyle journalType;
        [System.NonSerialized] Font journalFont;
        [System.NonSerialized] Texture2D journalInk, fieldBookInk, fieldBookSketch;

        void InitializeLinenStyle()
        {
            if (journalType != null) return;
            journalType = new GUIStyle(type);
            string[] installedFonts = Font.GetOSInstalledFontNames();
            foreach (string fontName in new[] { "Georgia", "Liberation Serif", "DejaVu Serif", "Times New Roman" })
            {
                if (System.Array.IndexOf(installedFonts,fontName) < 0) continue;
                journalFont = Font.CreateDynamicFontFromOSFont(fontName,16);
                journalType.font = journalFont;
                break;
            }
            journalInk = Resources.Load<Texture2D>("JournalInk");
        }

        void OnDisable()
        {
            if (journalFont) Destroy(journalFont);
            journalFont = null;
            journalType = null;
            journalInk = fieldBookInk = fieldBookSketch = journalIllustrations = null;
            ReleaseUpgradeRing();
        }

        static void Rounded(Rect rect,Color color,float radius=7)
            => GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);

        static void LinenCard(Rect rect,float radius=8)
        {
            Rounded(new Rect(rect.x,rect.y+3,rect.width,rect.height),shadow,radius);
            Rounded(rect,linen,radius);
        }

        string Local(string text)
        {
            if (string.IsNullOrEmpty(text) || game.Settings==null) return text;
            bool russian=game.Settings.Values.russian;
            return game.Controls.Expand(russian?FarmLocalization.Russian(text):text,russian);
        }

        void LinenText(Rect rect,string caption,int size,Color color,bool bold=false,
            TextAnchor alignment=TextAnchor.MiddleLeft,bool wrap=false)
        {
            journalType.fontSize = size;
            journalType.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            journalType.alignment = alignment;
            journalType.normal.textColor = color;
            journalType.wordWrap = wrap;
            GUI.Label(rect,Local(caption),journalType);
        }

        float LinenWidth(string caption,int size,bool bold=false)
        {
            journalType.fontSize = size;
            journalType.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            journalType.wordWrap = false;
            return Mathf.Ceil(journalType.CalcSize(new GUIContent(Local(caption))).x);
        }

        int FitLinenSize(string caption,float available,int size,bool bold=false)
        {
            float textWidth=LinenWidth(caption,size,bold);
            return textWidth>available?Mathf.Max(10,Mathf.FloorToInt(size*available/textWidth)):size;
        }

        void DrawJournalIcon(Rect rect,JournalIcon icon,Color color)
        {
            int tile = (int)icon;
            var atlas = journalInk;
            if (icon >= JournalIcon.Missions)
            {
                fieldBookInk ??= Resources.Load<Texture2D>("FieldBookIcons");
                atlas = fieldBookInk;
                tile -= (int)JournalIcon.Missions;
            }
            if (!atlas) return;
            DrawJournalAtlas(rect,atlas,tile,4,color);
        }

        static void OliveProgress(Rect rect,float amount)
        {
            Rounded(rect,oliveWash,rect.height*.5f);
            if (amount>0)
            {
                rect.width *= Mathf.Clamp01(amount);
                Rounded(rect,olive,Mathf.Min(rect.height,rect.width)*.5f);
            }
        }

        float WalletBottom => game.Lore.Finds.Coins>0 ? 112 : 80;
        bool CartBadgeVisible => game.Ledger.OwnsCart && (game.PushingCart || game.Ledger.CartLoad>0);

        void Hud()
        {
            FieldCards();
            Wallet();
            QuickTools();
            FieldControls();
            HudAiming();
            if (!RouteDialogue() && !string.IsNullOrEmpty(game.Prompt)) ActionPrompt();
            if (!string.IsNullOrEmpty(game.Notice)) FieldNotice(game.Notice);
            else if (game.Achievements.VisibleNotice is FarmAchievements.Entry earned) AchievementNotice(earned);
        }

        void FieldCards()
        {
            int active = game.ActivePlotNumber;
            int guided = game.GuidedPlot;
            float y = 18;
            if (active>0)
            {
                PlotCard(active,y,compact:false);
                y += 67;
            }
            if (guided>0 && guided!=active)
            {
                PlotCard(guided,y,compact:true);
                y += 39;
            }
            if (game.MeadowMilestone>0)
            {
                FieldCaption(y,$"Harvest milestone · {game.MeadowMilestone}%");
                y += 31;
            }

            bool following = guided!=0 || game.Post.Tracking || !game.Story.MetGrandpa ||
                !game.Story.FirstDelivery && game.Ledger.Stems>0 || game.Story.HasKeepsake && !game.Story.Done;
            if (following && !string.IsNullOrEmpty(game.Bearing))
                FieldCaption(y,game.Bearing);
            else if (game.MeadowMilestone==0 && (!game.Story.MetGrandpa || !game.Story.FirstDelivery ||
                game.Story.HasKeepsake && !game.Story.Done))
                FieldCaption(y,game.Story.Objective);
        }

        void PlotCard(int number,float y,bool compact)
        {
            var (name,cut,total) = game.PlotProgress(number);
            const float x = 20, w = 274;
            var rect = new Rect(x,y,w,compact?32:60);
            LinenCard(rect);
            bool entering = !compact && game.RevealTime>2.85f;
            Rounded(new Rect(x+5,y+5,compact?23:26,compact?21:24),entering?clay:olive,5);
            LinenText(new Rect(x+5,y+4,compact?23:26,compact?23:26),number.ToString(),15,linen,true,TextAnchor.MiddleCenter);
            string count = $"{cut:N0} / {total:N0}";
            if (compact)
            {
                LinenText(new Rect(x+37,y+2,126,24),name,14,oliveInk,true);
                LinenText(new Rect(x+160,y+1,104,24),count,13,oliveInk,false,TextAnchor.MiddleRight);
                OliveProgress(new Rect(x+37,y+25,w-47,3),(float)cut/total);
                return;
            }
            LinenText(new Rect(x+41,y+3,w-49,27),name,19,oliveInk,true);
            LinenText(new Rect(x+10,y+33,54,21),"Clover",14,oliveInk);
            float countWidth = LinenWidth(count,13,true);
            LinenText(new Rect(x+64,y+33,countWidth+2,21),count,13,oliveInk,true);
            float meterX = x+74+countWidth;
            OliveProgress(new Rect(meterX,y+40,x+w-10-meterX,7),(float)cut/total);
        }

        void FieldCaption(float y,string caption)
        {
            float w = Mathf.Min(395,LinenWidth(caption,13)+22);
            LinenCard(new Rect(20,y,w,24));
            LinenText(new Rect(30,y,w-18,24),caption,13,oliveInk);
        }

        void Wallet()
        {
            string balance = HarvestLedger.Money(game.Ledger.Cents);
            float balanceWidth = Mathf.Max(80,LinenWidth(balance,17,true)+22);
            LinenCard(new Rect(width-20-balanceWidth,18,balanceWidth,29));
            LinenText(new Rect(width-20-balanceWidth,18,balanceWidth,29),balance,17,oliveInk,true,TextAnchor.MiddleCenter);

            int coins = game.Lore.Finds.Coins;
            if (coins>0)
            {
                string count = coins.ToString("N0");
                float coinWidth = Mathf.Max(65,LinenWidth(count,15,true)+38);
                float coinX = width-20-coinWidth;
                LinenCard(new Rect(coinX,53,coinWidth,26));
                DrawJournalIcon(new Rect(coinX+6,55,21,21),JournalIcon.Coin,oliveInk);
                LinenText(new Rect(coinX+32,53,coinWidth-41,26),count,15,oliveInk,true,TextAnchor.MiddleRight);
            }

            float tabKeyWidth = Mathf.Max(32,LinenWidth("{Journal}",12,true)+12);
            float upgradeWidth = tabKeyWidth+LinenWidth("Upgrades",14,true)+24;
            float y = WalletBottom-27;
            float x = width-20-upgradeWidth;
            LinenCard(new Rect(x,y,upgradeWidth,27));
            Keycap(x+6,y+4,tabKeyWidth,"{Journal}");
            LinenText(new Rect(x+tabKeyWidth+12,y,upgradeWidth-tabKeyWidth-16,27),"Upgrades",14,oliveInk,true);
            if (HasUnseenTool) Rounded(new Rect(width-28,y+3,5,5),clay,2.5f);
        }

        void Keycap(float x,float y,float w,string key)
        {
            Rounded(new Rect(x,y,w,19),olive,4);
            LinenText(new Rect(x,y,w,19),key,12,linen,true,TextAnchor.MiddleCenter);
        }

        void QuickTools()
        {
            var ledger = game.Ledger;
            float y = height-62;
            float x = 20;
            foreach (var slot in quickSlots)
            {
                if (!ledger.Owns(slot.Tool)) continue;
                QuickSlot(x,y,(JournalIcon)slot.Tool,slot.Key,ledger.Equipped==slot.Tool);
                x += 52;
            }
            if (game.Power.Mounted)
                QuickSlot(x,y,(JournalIcon)ledger.Equipped,"",true);
            else if (game.Lore.CanUseLens)
                SightClover(x+4,y);

            if (!game.Power.Mounted)
                LoadBadge(y-35,JournalIcon.Basket,ledger.Stems,ledger.Capacity);
            if (CartBadgeVisible)
                LoadBadge(game.Power.Mounted?y-35:y-67,JournalIcon.Cart,ledger.CartLoad,ledger.CartCapacity,game.PushingCart);
        }

        void QuickSlot(float x,float y,JournalIcon icon,string key,bool selected)
        {
            LinenCard(new Rect(x,y,46,46));
            if (selected)
            {
                Rounded(new Rect(x+2,y+2,42,42),olive,6);
                Rounded(new Rect(x+4,y+4,38,38),rule,5);
                Rounded(new Rect(x+5,y+5,36,36),olive,5);
            }
            var color = selected?linen:oliveInk;
            DrawJournalIcon(new Rect(x+9,y+10,32,32),icon,color);
            if (key.Length>0)
            {
                int keySize=LinenWidth(key,12,true)<=35?12:9;
                LinenText(new Rect(x+6,y+2,35,13),key,keySize,color,true);
            }
        }

        void SightClover(float x,float y)
        {
            QuickSlot(x,y,JournalIcon.Clover,"{Sight}",game.Lore.Lens);
            if (!game.Lore.Lens) return;
            string time = game.Lore.TimeName;
            float w = LinenWidth(time,13)+18;
            var rect = new Rect(x+52,y+11,w,24);
            LinenCard(rect);
            LinenText(rect,time,13,oliveInk,false,TextAnchor.MiddleCenter);
        }

        void LoadBadge(float y,JournalIcon icon,int load,int capacity,bool canPark=false)
        {
            bool full = load>=capacity;
            string count = $"{load:N0} / {capacity:N0}";
            if (full) count += "  ·  Full";
            float countWidth = LinenWidth(count,15,true)+4;
            float w = countWidth+39+(canPark?LinenWidth("{Cart}",12,true)+LinenWidth("Park",14)+36:0);
            var color = full?clay:oliveInk;
            LinenCard(new Rect(20,y,w,26));
            DrawJournalIcon(new Rect(25,y+2,22,22),icon,color);
            LinenText(new Rect(51,y,countWidth,26),count,15,color,true);
            if (canPark) DialogueKeyHint(57+countWidth,y+2,19,"{Cart}","Park");
        }

        void FieldControls()
        {
            var power = game.Power;
            if (!power.Powered)
            {
                if (!game.Story.MetGrandpa)
                {
                    const string movement = "{Forward}/{Left}/{Backward}/{Right} · Move    {Jump} · Jump";
                    float movementWidth = LinenWidth(movement,13)+20;
                    var rect = new Rect(width-20-movementWidth,height-40,movementWidth,24);
                    LinenCard(rect);
                    LinenText(rect,movement,13,oliveInk,false,TextAnchor.MiddleCenter);
                }
                return;
            }

            string status = power.Status;
            bool cargoFull = power.Mounted && game.Ledger.Space(game.Ledger.Equipped)<=0;
            if (cargoFull) status += "  ·  Full";
            string controls = power.Mounted
                ? $"{{Forward}}/{{Backward}} Drive  ·  {power.CutHint}  ·  {{Ignition}} Ignition  ·  {{Dismount}} Step down"
                : $"{power.CutHint}  ·  {{Ignition}} Ignition  ·  {{Hand}} Hand";
            if (power.CanPour) controls += "  ·  Hold {Refuel} to pour";
            const int size = 13;
            float w = Mathf.Max(LinenWidth(status,size,true),LinenWidth(controls,size))+24;
            bool meter = !power.CabVehicle && power.Station!=FarmStation.Pump;
            float h = meter?61:51;
            float x = width-20-w, y = height-16-h;
            LinenCard(new Rect(x,y,w,h));
            LinenText(new Rect(x+12,y+4,w-24,22),status,size,power.Reserve<=.12f || cargoFull?clay:oliveInk,true);
            LinenText(new Rect(x+12,y+27,w-24,18),controls,size,oliveInk);
            if (meter) OliveProgress(new Rect(x+12,y+49,w-24,4),power.Reserve);
        }

        void FieldNotice(string message)
        {
            const int size = 14;
            float w = Mathf.Min(385,LinenWidth(message,size)+24);
            float h = DialogueLineHeight(message,w+12,size)+6;
            float x = width-20-w, y = WalletBottom+(game.Sale.ReceiptOpacity>0?44:8);
            LinenCard(new Rect(x,y,w,h));
            LinenText(new Rect(x+12,y,w-24,h),message,size,oliveInk,wrap:true);
        }

        void HudAiming()
        {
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
            if(game.HandRecovery<1)Meter(width*.5f-20,height*.5f+11,40,3,game.HandRecovery);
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
        }
    }
}
