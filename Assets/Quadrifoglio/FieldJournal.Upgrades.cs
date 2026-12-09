using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        enum UpgradeTab { Player, Tools, Map, FieldJournal }
        enum BookTab { Missions, Notes, Post, Stamps }

        sealed class UpgradeRow
        {
            internal readonly string Label;
            internal readonly JournalIcon Icon;
            internal readonly Upgrade[] Skills;

            internal UpgradeRow(string label,JournalIcon icon,params Upgrade[] skills)
            {
                Label = label;
                Icon = icon;
                Skills = skills;
            }
        }

        static readonly FieldTool[] purchasableTools =
        {
            FieldTool.Rake,FieldTool.Scythe,FieldTool.Brush,FieldTool.Mower,FieldTool.Tractor,FieldTool.Combine
        };
        static readonly UpgradeRow[] equipmentRows =
        {
            new("Rake",JournalIcon.Rake,Upgrade.Rake),
            new("Scythe",JournalIcon.Scythe,Upgrade.Scythe),
            new("Brush cutter",JournalIcon.Brush,Upgrade.BrushTravel,Upgrade.BrushCutTravel,Upgrade.Brush),
            new("Sickle-bar mower",JournalIcon.Mower,Upgrade.MowerTravel,Upgrade.MowerCutTravel,Upgrade.Mower),
            new("Tractor",JournalIcon.Tractor,Upgrade.TractorTravel,Upgrade.TractorCutTravel,Upgrade.Tractor,Upgrade.Trailer,Upgrade.Unload),
            new("Combine harvester",JournalIcon.Combine,Upgrade.CombineTravel,Upgrade.CombineCutTravel,Upgrade.Combine)
        };
        static readonly UpgradeRow[] playerRows =
        {
            new("Hand",JournalIcon.Hand,Upgrade.Hand,Upgrade.QuickPicking,Upgrade.Reach),
            new("Player",JournalIcon.Player,Upgrade.Basket,Upgrade.Stride,Upgrade.Eye),
            new("Cart",JournalIcon.Cart,Upgrade.Hauling)
        };
        static readonly UpgradeRow techniqueRow = new("Technique",JournalIcon.Rhythm,Upgrade.Rhythm);
        static readonly UpgradeTab[] starterTabs = { UpgradeTab.Player,UpgradeTab.Map };
        static readonly UpgradeTab[] equipmentTabs = { UpgradeTab.Player,UpgradeTab.Tools,UpgradeTab.Map };
        static readonly BookTab[] bookTabs = { BookTab.Missions,BookTab.Notes,BookTab.Post,BookTab.Stamps };

        const float UpgradeMenuWidth = 876, UpgradeMenuHeight = 418;
        const float UpgradeRowPitch = 64, ToolListHeight = 274, ToolListWidth = 526;
        readonly List<UpgradeRow> toolRows = new();
        UpgradeTab upgradeTab, previousTab;
        BookTab bookTab;
        Upgrade playerSkill = Upgrade.QuickPicking, toolSkill = Upgrade.Rake;
        int knownToolMask = -1, seenToolMask;
        float toolScroll, toolDragOffset;
        bool journalOpen, draggingToolScroll;

        float ToolScrollLimit => Mathf.Max(0,toolRows.Count*UpgradeRowPitch-ToolListHeight);

        int OwnedToolMask()
        {
            int mask = 0;
            for (int i=0;i<purchasableTools.Length;i++)
                if (game.Ledger.Owns(purchasableTools[i])) mask |= 1 << i;
            return mask;
        }

        bool HasUnseenTool => (OwnedToolMask() & ~seenToolMask)!=0;
        UpgradeTab[] MainTabs => knownToolMask>0 ? equipmentTabs : starterTabs;
        Upgrade SelectedSkill => upgradeTab==UpgradeTab.Tools ? toolSkill : playerSkill;

        void SyncUpgradeJournal()
        {
            int mask = OwnedToolMask();
            if (knownToolMask!=mask)
            {
                knownToolMask = mask;
                toolRows.Clear();
                for (int i=0;i<equipmentRows.Length;i++)
                    if ((mask & 1 << i)!=0) toolRows.Add(equipmentRows[i]);
                if (game.Ledger.CanTrain(Upgrade.Rhythm)) toolRows.Add(techniqueRow);
                toolScroll = Mathf.Clamp(toolScroll,0,ToolScrollLimit);
                if (toolRows.Count==0 && upgradeTab==UpgradeTab.Tools) upgradeTab = UpgradeTab.Player;
                else if (toolRows.Count>0 && !game.Ledger.CanTrain(toolSkill)) toolSkill = toolRows[0].Skills[0];
            }
            if (journalOpen) return;
            journalOpen = true;
            int unseen = mask & ~seenToolMask;
            if (unseen==0) return;

            // Prefer the new tool the player is currently holding.
            int equipped = Array.IndexOf(purchasableTools,game.Ledger.Equipped);
            if (equipped>=0 && (unseen & 1 << equipped)!=0)
                toolSkill = equipmentRows[equipped].Skills[0];
            else SelectNewTool(unseen);
            SelectUpgradeTab(UpgradeTab.Tools);
            RevealSelectedTool();
        }

        void SelectNewTool(int unseen)
        {
            for (int i=equipmentRows.Length-1;i>=0;i--)
            {
                if ((unseen & 1 << i)==0) continue;
                toolSkill = equipmentRows[i].Skills[0];
                return;
            }
        }

        void SelectUpgradeTab(UpgradeTab tab)
        {
            upgradeTab = tab;
            draggingToolScroll = false;
            if (tab==UpgradeTab.Tools) seenToolMask = knownToolMask;
        }

        void UpdateUpgradeJournal()
        {
            SyncUpgradeJournal();
            var controls=game.Controls;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame==true || controls.Pressed(FarmAction.Journal,allowPrimaryClick:false)) return;
            int step = controls.Pressed(FarmAction.Ignition,allowPrimaryClick:false) ? -1 : controls.Pressed(FarmAction.Interact,allowPrimaryClick:false) ? 1 : 0;
            if (step!=0)
            {
                if (upgradeTab==UpgradeTab.FieldJournal)
                {
                    int bookIndex = Array.IndexOf(bookTabs,bookTab);
                    bookTab = bookTabs[(bookIndex+step+bookTabs.Length)%bookTabs.Length];
                    return;
                }
                var tabs = MainTabs;
                int index = Array.IndexOf(tabs,upgradeTab);
                if (index>=0) SelectUpgradeTab(tabs[(index+step+tabs.Length)%tabs.Length]);
                return;
            }

            if (upgradeTab is not (UpgradeTab.Player or UpgradeTab.Tools)) return;
            if (controls.Pressed(FarmAction.Confirm,allowPrimaryClick:false))
                game.Buy(SelectedSkill);
            int row = controls.Pressed(FarmAction.MenuUp,allowPrimaryClick:false) ? -1 : controls.Pressed(FarmAction.MenuDown,allowPrimaryClick:false) ? 1 : 0;
            int column = controls.Pressed(FarmAction.MenuLeft,allowPrimaryClick:false) ? -1 : controls.Pressed(FarmAction.MenuRight,allowPrimaryClick:false) ? 1 : 0;
            if (row!=0 || column!=0) MoveUpgradeSelection(row,column);
        }

        int UpgradeRowCount => upgradeTab==UpgradeTab.Tools ? toolRows.Count : game.Ledger.OwnsCart ? 3 : 2;
        UpgradeRow RowAt(int i) => upgradeTab==UpgradeTab.Tools ? toolRows[i] : playerRows[i];

        void MoveUpgradeSelection(int rowStep,int columnStep)
        {
            for (int i=0;i<UpgradeRowCount;i++)
            {
                int column = Array.IndexOf(RowAt(i).Skills,SelectedSkill);
                if (column<0) continue;
                int nextRow = Mathf.Clamp(i+rowStep,0,UpgradeRowCount-1);
                var skills = RowAt(nextRow).Skills;
                SelectSkill(skills[Mathf.Clamp(column+columnStep,0,skills.Length-1)]);
                return;
            }
        }

        void SelectSkill(Upgrade skill)
        {
            if (upgradeTab==UpgradeTab.Tools)
            {
                toolSkill = skill;
                RevealSelectedTool();
            }
            else playerSkill = skill;
        }

        void RevealSelectedTool()
        {
            for (int i=0;i<toolRows.Count;i++)
            {
                if (Array.IndexOf(toolRows[i].Skills,toolSkill)<0) continue;
                float rowTop = i*UpgradeRowPitch;
                float rowBottom = rowTop+UpgradeRowPitch;
                toolScroll = Mathf.Clamp(toolScroll,Mathf.Max(0,rowBottom-ToolListHeight),Mathf.Min(rowTop,ToolScrollLimit));
                return;
            }
        }

        void Journal()
        {
            SyncUpgradeJournal();
            const float w = UpgradeMenuWidth;
            float h = upgradeTab==UpgradeTab.FieldJournal ? 488 : UpgradeMenuHeight;
            float x = (width-w)*.5f, y = (height-h)*.5f;
            var panel = new Rect(x,y,w,h);
            LinenCard(panel,12);
            if (game.PaperGrain)
                GUI.DrawTexture(panel,game.PaperGrain,ScaleMode.StretchToFill,true,0,new Color(1,1,1,.18f),0,12);

            if (upgradeTab==UpgradeTab.FieldJournal) DrawFieldBook(x,y);
            else
            {
                DrawUpgradeTabs(x,y);
                if (upgradeTab==UpgradeTab.Map) Map(x+26,y+94);
                else DrawUpgradePage(x,y);
            }
            DrawUpgradeFooter(x,y,w,h);
        }

        void DrawUpgradeTabs(float x,float y)
        {
            float at = x+67;
            float previousKeyWidth=Mathf.Max(22,LinenWidth("{Ignition}",12,true)+8);
            Keycap(at-10-previousKeyWidth,y+24,previousKeyWidth,"{Ignition}");
            foreach (var tab in MainTabs)
            {
                string title=tab.ToString();
                float tabWidth=Mathf.Max(97,LinenWidth(title,21,true)+18);
                var rect = new Rect(at,y+10,tabWidth,46);
                bool selected = upgradeTab==tab;
                if (TakeClick(rect)) SelectUpgradeTab(tab);
                if (!selected && rect.Contains(pointer)) Rounded(rect,oliveWash,6);
                LinenText(rect,title,21,oliveInk,selected,TextAnchor.MiddleCenter);
                if (selected) Rounded(new Rect(at+12,y+52,tabWidth-24,4),olive,2);
                at += tabWidth+8;
            }
            Keycap(at+5,y+24,Mathf.Max(22,LinenWidth("{Interact}",12,true)+8),"{Interact}");
            Fill(x+26,y+63,824,1,rule);
            DrawBalance(x,y);
        }

        void DrawBalance(float x,float y)
        {
            var balance = new Rect(x+670,y+17,180,32);
            LinenText(balance,HarvestLedger.Money(game.Ledger.Cents),19,oliveInk,true,TextAnchor.MiddleRight);
        }

        static Rect ToolViewport(float menuX,float menuY)
            => new(menuX+26,menuY+77,ToolListWidth,ToolListHeight);

        static Rect ToolScrollTrack(Rect view)
            => new(view.xMax+4,view.y,9,view.height);

        Rect ToolScrollThumb(Rect track,float limit)
        {
            float size = Mathf.Max(26,track.height*ToolListHeight/(ToolListHeight+limit));
            float top = track.y+(track.height-size)*(toolScroll/limit);
            return new Rect(track.x,top,track.width,size);
        }

        bool UpdateToolScroll(Mouse mouse)
        {
            float limit = ToolScrollLimit;
            if (upgradeTab!=UpgradeTab.Tools || limit<=0)
            {
                draggingToolScroll = false;
                return false;
            }

            float scale = Scale;
            var view = ToolViewport((Screen.width/scale-UpgradeMenuWidth)*.5f,(Screen.height/scale-UpgradeMenuHeight)*.5f);
            var track = ToolScrollTrack(view);
            var clickArea = new Rect(track.x-3,track.y,track.width+6,track.height);
            if (view.Contains(pointer) || clickArea.Contains(pointer))
            {
                float delta = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(delta)>32) delta /= 120f;
                toolScroll = Mathf.Clamp(toolScroll-delta*46f,0,limit);
            }

            var thumb = ToolScrollThumb(track,limit);
            if (mouse.leftButton.wasPressedThisFrame && clickArea.Contains(pointer))
            {
                draggingToolScroll = true;
                toolDragOffset = pointer.y>=thumb.y && pointer.y<=thumb.yMax ? pointer.y-thumb.y : thumb.height*.5f;
            }
            if (!mouse.leftButton.isPressed) draggingToolScroll = false;
            if (!draggingToolScroll) return false;
            float travel = track.height-thumb.height;
            toolScroll = limit*Mathf.Clamp01((pointer.y-track.y-toolDragOffset)/travel);
            return true;
        }

        void DrawToolList(Rect view)
        {
            float scroll = toolScroll;
            int first = Mathf.FloorToInt(scroll/UpgradeRowPitch);
            int end = Mathf.Min(toolRows.Count,Mathf.CeilToInt((scroll+view.height)/UpgradeRowPitch));
            var oldPointer = pointer;
            var oldClick = clickPoint;
            bool canClick = view.Contains(oldClick);
            GUI.BeginGroup(view);
            try
            {
                pointer = view.Contains(oldPointer) ? oldPointer-view.position : new Vector2(-1,-1);
                clickPoint = oldClick-view.position;
                for (int i=first;i<end;i++)
                    DrawUpgradeRow(0,i*UpgradeRowPitch-scroll,toolRows[i],canClick);
            }
            finally
            {
                GUI.EndGroup();
                pointer = oldPointer;
                clickPoint = oldClick;
            }

            float limit = ToolScrollLimit;
            if (limit<=0) return;
            var track = ToolScrollTrack(view);
            Rounded(track,oliveWash,4);
            Rounded(ToolScrollThumb(track,limit),draggingToolScroll || track.Contains(pointer)?oliveInk:olive,4);
        }

        void DrawUpgradePage(float x,float y)
        {
            var view = ToolViewport(x,y);
            if (upgradeTab==UpgradeTab.Tools) DrawToolList(view);
            else
            {
                for (int i=0;i<UpgradeRowCount;i++)
                    DrawUpgradeRow(view.x,view.y+i*UpgradeRowPitch,RowAt(i));
            }

            Fill(x+569,view.y,1,view.height,rule);
            DrawUpgradeDetail(x+581,view.y,266);
        }

        void DrawUpgradeRow(float x,float y,UpgradeRow row,bool canClick=true)
        {
            bool focused = Array.IndexOf(row.Skills,SelectedSkill)>=0;
            if (focused) Rounded(new Rect(x,y,ToolListWidth,59),oliveWash,7);
            var rowIcon = new Rect(x+10,y+7,43,43);
            if (row.Icon==JournalIcon.Player) DrawJournalIllustration(rowIcon,JournalIllustration.Matteo);
            else DrawJournalIcon(rowIcon,row.Icon,oliveInk);
            LinenText(new Rect(x+60,y,141,57),row.Label,17,oliveInk,focused,wrap:true);
            for (int i=0;i<row.Skills.Length;i++)
            {
                // The skill's rank and hit target stay together as a single tile.
                var skill = row.Skills[i];
                var rect = new Rect(x+207+i*65,y+5,55,51);
                bool selected = SelectedSkill==skill;
                if (canClick && TakeClick(rect)) SelectSkill(skill);
                Rounded(rect,selected?olive:rule,7);
                Rounded(new Rect(rect.x+1,rect.y+1,53,49),selected?olive:rect.Contains(pointer)?oliveWash:linen,6);
                if (selected)
                {
                    Rounded(new Rect(rect.x+2,rect.y+2,51,47),rule,5);
                    Rounded(new Rect(rect.x+3,rect.y+3,49,45),olive,4);
                }
                Color color = selected?linen:oliveInk;
                DrawJournalIcon(new Rect(rect.x+11.5f,rect.y+1,32,32),SkillIcon(skill),color);
                string rank = game.Ledger.Maxed(skill) ? "Max" : $"{game.Ledger.Level(skill)}/{game.Ledger.MaxLevel(skill)}";
                LinenText(new Rect(rect.x,rect.y+30,55,17),rank,13,color,true,TextAnchor.MiddleCenter);
            }
            Fill(x+9,y+61,ToolListWidth-18,1,rule);
        }

        void DrawUpgradeDetail(float x,float y,float w)
        {
            var ledger = game.Ledger;
            var skill = SelectedSkill;
            var (title,effect) = UpgradeCopy(skill);
            DrawUpgradeEmblem(new Rect(x+(w-104)*.5f,y-7,104,104),SkillIcon(skill),ledger.Level(skill),ledger.MaxLevel(skill));
            LinenText(new Rect(x,y+99,w,36),title,23,oliveInk,true,TextAnchor.MiddleCenter);
            Fill(x+25,y+137,w-50,1,clay);
            LinenText(new Rect(x+7,y+144,w-14,35),effect,15,oliveInk,false,TextAnchor.MiddleCenter,true);
            bool maxed = ledger.Maxed(skill);
            string value = UpgradeValue(skill,ledger.Size(skill));
            if (!maxed) value += " → "+UpgradeValue(skill,ledger.NextSize(skill));
            LinenText(new Rect(x+4,y+173,w-8,39),value,18,oliveInk,true,TextAnchor.MiddleCenter,true);
            var button = new Rect(x+16,y+221,w-32,38);
            if (maxed)
            {
                LinenButton(button,"Max level",false);
                return;
            }
            int cost = ledger.Price(skill);
            bool affordable = ledger.Cents>=cost;
            if (LinenButton(button,$"Upgrade  {HarvestLedger.Money(cost)}",affordable))
                game.Buy(skill);
            if (!affordable)
                LinenText(new Rect(x,y+258,w,23),$"Need {HarvestLedger.Money(cost-ledger.Cents)} more",13,clay,false,TextAnchor.MiddleCenter);
        }

        static JournalIcon SkillIcon(Upgrade skill) => skill switch
        {
            Upgrade.Hand=>JournalIcon.Grip, Upgrade.QuickPicking=>JournalIcon.Stopwatch,
            Upgrade.Reach=>JournalIcon.Reach, Upgrade.Basket=>JournalIcon.Basket,
            Upgrade.Stride=>JournalIcon.Boot, Upgrade.Eye=>JournalIcon.Eye, Upgrade.Hauling=>JournalIcon.Cart,
            Upgrade.Rhythm=>JournalIcon.Rhythm, Upgrade.Rake=>JournalIcon.RakeCapacity, Upgrade.Scythe=>JournalIcon.ScytheCapacity,
            Upgrade.Brush or Upgrade.Mower or Upgrade.Tractor or Upgrade.Combine=>JournalIcon.Stems,
            Upgrade.BrushTravel=>JournalIcon.Boot, Upgrade.BrushCutTravel=>JournalIcon.CuttingBoot,
            Upgrade.MowerTravel or Upgrade.TractorTravel or Upgrade.CombineTravel=>JournalIcon.Wheel,
            Upgrade.MowerCutTravel or Upgrade.TractorCutTravel or Upgrade.CombineCutTravel=>JournalIcon.CuttingWheel,
            Upgrade.Trailer=>JournalIcon.Trailer, _=>JournalIcon.Unload
        };

        static (string Title,string Effect) UpgradeCopy(Upgrade skill) => skill switch
        {
            Upgrade.Hand=>("Grip","Stems per hand pick"), Upgrade.QuickPicking=>("Quick Picking","Time between picks"),
            Upgrade.Reach=>("Reach","Picking distance"), Upgrade.Basket=>("Basket","Stems you can carry"),
            Upgrade.Stride=>("Field Stride","Walking speed"), Upgrade.Eye=>("Keen Eye","Read the field as you harvest"),
            Upgrade.Hauling=>("Hauling","Cart capacity and pushing speed"),
            Upgrade.Rake=>("Rake Capacity","Bonus stems per sweep"), Upgrade.Scythe=>("Scythe Capacity","Bonus stems per swing"),
            Upgrade.Rhythm=>("Rhythm","Link your swings on the beat"),
            Upgrade.Brush=>("Harvest rate","Stems collected per second"),
            Upgrade.Mower or Upgrade.Tractor or Upgrade.Combine=>("Harvest rate","Stems per second and cutting width"),
            Upgrade.BrushTravel=>("Travel speed","Walking speed with the brush cutter"),
            Upgrade.BrushCutTravel=>("Speed while cutting","Walking speed while cutting clover"),
            Upgrade.MowerTravel or Upgrade.TractorTravel or Upgrade.CombineTravel=>("Travel speed","Driving speed between fields"),
            Upgrade.MowerCutTravel or Upgrade.TractorCutTravel or Upgrade.CombineCutTravel=>("Speed while cutting","Driving speed while cutting clover"),
            Upgrade.Trailer=>("Trailer Capacity","Stems per trailer"), _=>("Unloading","Time to empty a trailer")
        };

        static string UpgradeValue(Upgrade skill,int value) => skill switch
        {
            Upgrade.Rhythm=>value switch { 0=>"Untrained", 1=>"Two swings", _=>"Continuous chain" },
            _=>HarvestLedger.Quantity(skill,value)
        };

        void DrawUpgradeFooter(float x,float y,float w,float h)
        {
            float baseline = y+h-49;
            Fill(x+26,baseline,w-52,1,rule);
            bool inBook=upgradeTab==UpgradeTab.FieldJournal;
            string linkLabel=inBook?"‹  Upgrades":"Field Journal";
            float linkWidth=Mathf.Max(165,LinenWidth(linkLabel,16,true)+(inBook?0:30)+10);
            var link = new Rect(x+26,baseline+8,linkWidth,31);
            if (inBook)
            {
                LinenText(link,linkLabel,16,oliveInk,true);
                if (TakeClick(link)) SelectUpgradeTab(previousTab);
            }
            else
            {
                DrawJournalIcon(new Rect(link.x,link.y+4,24,24),JournalIcon.Book,oliveInk);
                LinenText(new Rect(link.x+30,link.y,link.width-30,31),linkLabel,16,oliveInk,true);
                if (TakeClick(link))
                {
                    previousTab = upgradeTab;
                    SelectUpgradeTab(UpgradeTab.FieldJournal);
                }
            }
            float noticeEnd=x+w-117;
            if (upgradeTab is UpgradeTab.Player or UpgradeTab.Tools)
            {
                float confirmWidth=Mathf.Max(43,LinenWidth("{Confirm}",12,true)+9);
                float confirmX=x+w-185-confirmWidth;
                Keycap(confirmX,baseline+14,confirmWidth,"{Confirm}");
                LinenText(new Rect(x+w-179,baseline+8,68,31),"Upgrade",14,oliveInk);
                noticeEnd=confirmX-14;
            }
            float noticeX=link.xMax+12;
            if (!inBook && !string.IsNullOrEmpty(game.Notice) && noticeEnd>noticeX)
                LinenText(new Rect(noticeX,baseline+4,noticeEnd-noticeX,40),game.Notice,13,oliveInk,wrap:true);
            Keycap(x+w-106,baseline+14,34,"Esc");
            LinenText(new Rect(x+w-65,baseline+8,46,31),"Back",14,oliveInk);
            if (TakeClick(new Rect(x+w-110,baseline+8,90,31))) game.SetView(FieldSession.View.Field);
        }

        bool LinenButton(Rect rect,string label,bool active,bool quiet=false,int fontSize=16)
        {
            bool hovered = active && rect.Contains(pointer);
            if (quiet)
            {
                Rounded(rect,rule,6);
                Rounded(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),
                    !active || hovered?oliveWash:linen,5);
            }
            else Rounded(rect,active?(hovered?oliveInk:olive):oliveWash,6);
            int size=FitLinenSize(label,rect.width-8,fontSize,true);
            LinenText(rect,label,size,active && !quiet?linen:oliveInk,true,TextAnchor.MiddleCenter);
            return active && TakeClick(rect);
        }
    }
}
