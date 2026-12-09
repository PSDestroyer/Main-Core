using System.Collections.Generic;
using UnityEngine;
using Gift=Quadrifoglio.CloverField.Gift;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        enum MissionHint { None, Homecoming, CounterClover, FeedingDish, Gelseto }
        readonly List<(string title,string giver,string step,MissionHint hint,Gift? leaf,bool harvest)> missions=new();
        readonly Dictionary<MissionHint,int> revealedHints=new();
        MissionHint openHint;
        int missionPage;

        void RefreshMissions()
        {
            missions.Clear();
            var story=game.Story;
            var post=game.Post;
            var lore=game.Lore;
            void Add(string title,string giver,string step,MissionHint hint=MissionHint.None,Gift? leaf=null,bool harvest=false)
                => missions.Add((title,giver,step,hint,leaf,harvest));

            void Leaf(Gift gift,string title,string giver,string search,string deliver){
                if(!game.Field.Delivered(gift))
                    Add(title,giver,game.Field.Carrying(gift)?deliver:search,leaf:gift);
            }

            if(!story.MetGrandpa)
                Add("Homecoming","Matteo","Find Nonno Enzo.", MissionHint.Homecoming);
            if(!story.Done)
                Add("A promise to Lucia","Matteo · personal",story.HasKeepsake?"Finish Lucia’s card in the treehouse.":"Find a golden four-leaf clover for Lucia’s housewarming card.",leaf:Gift.Gold);
            if(story.MetGrandpa){
                if(!story.FirstDelivery)
                    Add("The rabbits’ supper","Nonno Enzo",game.Ledger.Stems > 0
                            ? "Feed the rabbit beside Enzo’s counter." : "Pick a clover for the rabbit.",
                        game.Ledger.Stems > 0 ? MissionHint.FeedingDish : MissionHint.CounterClover);
                Leaf(Gift.Red,"Summer at the hutches","Nonno Enzo","Look for a red quadrifoglio in Prato dei Conigli.","Bring the red leaf to Enzo at his counter.");
            }
            if(story.FirstDelivery && !post.Discovered)
                Add("Tracks at Gelseto","Nonno Enzo","Follow Ada’s bootprints to the old post desk.", MissionHint.Gelseto);
            if(game.GrandpaHasHarvestTopic)
                Add("The valley harvest","Nonno Enzo",game.HarvestGoalStatus,harvest:true);
            if(post.Accepted)Add(post.Title,"Ada Bellini",post.Task);
            if(post.JobsDone>=2 || post.JobsDone==1 && post.Accepted)
                Leaf(Gift.Blue,"A card from Lucia","Ada Bellini","Look for a blue quadrifoglio for Ada’s book.","Return the blue leaf to Ada.");
            if(game.Field.Delivered(Gift.Red) && !lore.PhotoRead)
                Add("Summer at the hutches","Nonno Enzo","Turn over the photograph on Enzo’s counter and read Lucia’s note.");
            if(game.Field.Delivered(Gift.Blue) && !lore.CardFiled)
                Add("A card from Lucia","Ada Bellini","Read the postcard on Ada’s desk and file it in your journal.");
            if(game.Field.Delivered(Gift.Violet) && !lore.ToyKept)
                Add("The crooked rabbit","Nino",lore.AtRoot?"Look beneath the mulberry root. Turn the rabbit over.":"Follow Nino’s lantern to the mulberry below your childhood treehouse.");
            if(game.Field.Delivered(Gift.Silver) && !lore.SupperSeen)
                Add("A place at supper","The Folletti",lore.SupperTonight?"Sit beside the little saucer to see who comes to eat.":"Return to the little saucer at the rabbit farm after the next sunset.");
            if(post.JobsDone==3 && !post.CacheFound)
                Add("The packers’ change","Ada Bellini","Check beneath the old orchard packing bench.");
            if(lore.Job>=Commission.AwaitingVisit && lore.Job<Commission.Mounted)
                Add("The racing badge",lore.Job==Commission.AwaitingVisit?"Ada Bellini":"Lorenzo",lore.JobText,leaf:Gift.Green);
            if(lore.Finds.Has(Discovery.PiskieTrail))
                Leaf(Gift.Violet,"The crooked rabbit","Nino","Find the violet quadrifoglio from Nino’s sketch.","Bring the violet leaf to Nino at Gelseto.");
            if(lore.Stones>0 && lore.Stones<3)
                Add("Mend the mill wall","Matteo · personal",$"Return the fallen stones to the wall ({lore.Stones}/3).");
            if(lore.VintageRequested && !lore.VintageBottled)
                Add("Four leaves for the vintage","Adriano Vite",game.Field.Delivered(Gift.Ivory)
                    ? "Watch Adriano add the ivory leaf to his wine."
                    : game.Field.Carrying(Gift.Ivory) ? "Bring the ivory leaf to Adriano’s vat at Vigna del Mulino."
                    : "Find the ivory quadrifoglio in Pascolo del Crinale.",leaf:Gift.Ivory);
            if(lore.Bowled){
                Leaf(Gift.Silver,"A place at supper","The Folletti","Find a silver leaf for the little saucer.","Bring the silver leaf to the supper saucer.");
                if(!lore.ToldGrandpa)Add("The guests’ gift","The Folletti",lore.GuestsText);
            }
            if(lore.Finds.Postcard && !lore.Finds.Has(Discovery.WellSeal))
                Add("The old well","Matchbox fair","Follow the wooded path on the postcard and examine the old well.");
        }

        (string title,string giver) selectedMission;

        void MissionBook(Rect body)
        {
            var list = BookSplit(body,494,out var panel);
            RefreshMissions();
            if (missions.Count==0)
            {
                BookHeading(list,"No active missions");
                return;
            }

            const int perPage = 4;
            int pages = (missions.Count+perPage-1)/perPage;
            missionPage = Mathf.Clamp(missionPage,0,pages-1);
            BookHeading(list,"Active missions",$"{missions.Count} active");
            if (pages>1)
            {
                int page = missionPage;
                if (LinenButton(BookRect(list,0,242,106,29),"Previous",page>0,quiet:true)) missionPage--;
                LinenText(BookRect(list,112,242,64,29),$"{missionPage+1} / {pages}",14,oliveInk,
                    alignment:TextAnchor.MiddleCenter);
                if (LinenButton(BookRect(list,182,242,98,29),"Next",page<pages-1,quiet:true)) missionPage++;
            }

            int first = missionPage*perPage;
            int end = Mathf.Min(first+perPage,missions.Count);
            int selection = missions.FindIndex(first,end-first,entry=>(entry.title,entry.giver)==selectedMission);
            if (selection<0)
            {
                selection = first;
                selectedMission = (missions[first].title,missions[first].giver);
                openHint = MissionHint.None;
            }

            for (int i=first;i<end;i++)
            {
                var entry = missions[i];
                var row = BookRect(list,0,30+(i-first)*52,list.width,46);
                string subtitle = entry.harvest ? entry.step : entry.giver;
                JournalIcon? status = entry.harvest && game.HarvestGoalReached ? JournalIcon.Check
                    : i==selection ? JournalIcon.Arrow : null;
                if (BookRow(row,entry.title,subtitle,MissionIcon(entry.title,entry.hint),i==selection,status,entry.leaf))
                {
                    if (i!=selection) openHint = MissionHint.None;
                    selection = i;
                    selectedMission = (entry.title,entry.giver);
                }
                if (entry.harvest)
                    OliveProgress(BookRect(row,row.width-150,28,107,4),(float)game.HarvestGoalCount/FieldSession.HarvestGoal);
            }

            var mission = missions[selection];
            var icon = MissionIcon(mission.title,mission.hint);
            Color? tint = mission.leaf is Gift gift ? leafColors[(int)gift] : null;
            bool hintOpen = mission.hint!=MissionHint.None && openHint==mission.hint;
            var detail = BookDetail(panel,mission.title,icon,tint,mission.leaf.HasValue,compact:hintOpen);
            BookStatus(detail,0,JournalIcon.Player,mission.giver);
            BookCopy(detail,32,57,mission.step,16);
            if (mission.harvest)
            {
                OliveProgress(BookRect(detail,0,81,detail.width,6),(float)game.HarvestGoalCount/FieldSession.HarvestGoal);
                BookStatus(detail,101,JournalIcon.Pin,game.MapHarvestStatus);
                if (game.HarvestGoalReached) BookStatus(detail,129,JournalIcon.Check,"Complete");
            }

            if (mission.hint==MissionHint.None) return;
            if (openHint!=mission.hint)
            {
                if (LinenButton(BookRect(detail,0,detail.height-31,143,31),
                    revealedHints.ContainsKey(mission.hint)?"Read hints":"Show a hint",true,quiet:true))
                {
                    openHint = mission.hint;
                    revealedHints.TryAdd(openHint,1);
                }
            }
            else DrawSelectedMissionHint(detail);
        }

        static JournalIcon MissionIcon(string title,MissionHint hint) => hint switch
        {
            MissionHint.Homecoming=>JournalIcon.Tree, MissionHint.Gelseto=>JournalIcon.Footprints,
            MissionHint.CounterClover or MissionHint.FeedingDish=>JournalIcon.Rabbit,
            _=>title switch
            {
                "The valley harvest"=>JournalIcon.ThreeLeaf, "Summer at the hutches"=>JournalIcon.Photo,
                "A card from Lucia"=>JournalIcon.Mail, "The crooked rabbit"=>JournalIcon.Rabbit,
                "A place at supper" or "The guests’ gift"=>JournalIcon.Cup,
                "The packers’ change"=>JournalIcon.Coin, "Mend the mill wall"=>JournalIcon.Windmill,
                "The old well"=>JournalIcon.Well, _=>JournalIcon.Missions
            }
        };

        void DrawSelectedMissionHint(Rect detail)
        {
            var (landmark,action)=openHint switch
            {
                MissionHint.Homecoming => ("From the treehouse, follow the path down to the rabbit pen.",
                    "Look for Nonno Enzo behind the counter beside the hutches. Walk up to him and press {Interact}."),
                MissionHint.CounterClover => ("Enzo left a clover where he can watch you try it.",
                    "Aim at the sample on Enzo’s counter and press {Harvest} to pick it by hand. Press {Hand} to switch to your hand if needed."),
                MissionHint.FeedingDish => ("Look for the low bowl to the right of Enzo’s counter.",
                    "Walk up to the dish, look at it and press {Interact} to empty your basket."),
                MissionHint.Gelseto => ("Ada works at the old post desk.",
                    "On foot, raise Enzo’s clover with {Sight} anywhere on the farm. Follow the bootprints and greet Ada with {Interact}."),
                _ => ("","")
            };
            Fill(detail.x,detail.y+74,detail.width,1,rule);
            BookStatus(detail,81,JournalIcon.Pin,"Landmark");
            BookCopy(detail,106,42,landmark);
            if (revealedHints[openHint]==2)
            {
                BookStatus(detail,149,JournalIcon.Notes,"What to do");
                BookCopy(detail,173,49,action,14);
            }
            else if (LinenButton(BookRect(detail,0,detail.height-31,147,31),"More specific",true))
                revealedHints[openHint] = 2;
        }
    }
}
