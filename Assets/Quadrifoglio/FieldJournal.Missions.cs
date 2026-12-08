using System.Collections.Generic;
using UnityEngine;
using Gift=Quadrifoglio.CloverField.Gift;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        readonly List<(string title,string giver,string step)> missions=new();
        int missionPage;

        void RefreshMissions()
        {
            missions.Clear();
            var story=game.Story;
            var post=game.Post;
            var lore=game.Lore;
            void Leaf(Gift gift,string title,string giver,string search,string deliver){
                if(!game.Field.Delivered(gift))
                    missions.Add((title,giver,game.Field.Carrying(gift)?deliver:search));
            }

            if(!story.MetGrandpa)
                missions.Add(("Homecoming","Matteo","Go down to the rabbit pen and speak to Nonno Enzo."));
            if(!story.Done)
                missions.Add(("A promise to Lucia","Matteo · personal",story.HasKeepsake?"Finish Lucia’s card in the treehouse.":"Find a golden four-leaf clover for Lucia’s housewarming card."));
            if(story.MetGrandpa){
                if(!story.FirstDelivery)missions.Add(("The rabbits’ supper","Nonno Enzo",story.Objective));
                Leaf(Gift.Red,"Summer at the hutches","Nonno Enzo","Look for a red quadrifoglio in Prato dei Conigli.","Bring the red leaf to Enzo at his counter.");
            }
            if(story.FirstDelivery && !post.Discovered)
                missions.Add(("Tracks at Gelseto","Nonno Enzo","Raise Enzo’s clover with V near the fallen mailbag. See where the bootprints lead."));
            if(post.Accepted)missions.Add((post.Title,"Ada Bellini",post.Task));
            if(post.JobsDone>=2 || post.JobsDone==1 && post.Accepted)
                Leaf(Gift.Blue,"A card from Lucia","Ada Bellini","Look for a blue quadrifoglio for Ada’s book.","Return the blue leaf to Ada.");
            if(game.Field.Delivered(Gift.Red) && !lore.PhotoRead)
                missions.Add(("Summer at the hutches","Nonno Enzo","Turn over the photograph on Enzo’s counter and read Lucia’s note."));
            if(game.Field.Delivered(Gift.Blue) && !lore.CardFiled)
                missions.Add(("A card from Lucia","Ada Bellini","Read the postcard on Ada’s desk and file it in your journal."));
            if(game.Field.Delivered(Gift.Violet) && !lore.ToyKept)
                missions.Add(("The crooked rabbit","Nino",lore.AtRoot?"Look beneath the mulberry root. Turn the rabbit over.":"Follow Nino’s lantern to the mulberry below your childhood treehouse."));
            if(game.Field.Delivered(Gift.Ivory) && lore.Imprint<0)
                missions.Add(("A mark in the mortar","Pietro","Choose one of the three damp patches on the mill wall and press the leaf there."));
            if(game.Field.Delivered(Gift.Silver) && !lore.SupperSeen)
                missions.Add(("A place at supper","The Folletti",lore.SupperTonight?"Sit beside the little saucer to see who comes to eat.":"Return to the little saucer at the rabbit farm after the next sunset."));
            if(post.JobsDone==3 && !post.CacheFound)
                missions.Add(("The packers’ change","Ada Bellini","Check beneath the old orchard packing bench."));
            if(lore.Job>=Commission.AwaitingVisit && lore.Job<Commission.Mounted)
                missions.Add(("The racing badge",lore.Job==Commission.AwaitingVisit?"Ada Bellini":"Lorenzo",lore.JobText));
            if(lore.Finds.Has(Discovery.PiskieTrail))
                Leaf(Gift.Violet,"The crooked rabbit","Nino","Find the violet quadrifoglio from Nino’s sketch.","Raise the clover and bring Nino the violet leaf.");
            if(lore.Stones>0 && lore.Stones<3)
                missions.Add(("Mend the mill wall","Pietro",$"Return the fallen stones to the wall ({lore.Stones}/3)."));
            if(lore.Finds.Has(Discovery.WallKeeper))
                Leaf(Gift.Ivory,"A mark in the mortar","Pietro","Find an ivory quadrifoglio for the wall.","Show Pietro the ivory leaf through Enzo’s clover.");
            if(lore.Bowled){
                Leaf(Gift.Silver,"A place at supper","The Folletti","Find a silver leaf for the little saucer.","Bring the silver leaf to the supper saucer.");
                if(!lore.ToldGrandpa)missions.Add(("The guests’ gift","The Folletti",lore.GuestsText));
            }
            if(lore.Finds.Postcard && !lore.Finds.Has(Discovery.WellSeal))
                missions.Add(("The old well","Matchbox fair","Follow the wooded path on the postcard and examine the old well."));
        }

        void MissionBook(float x,float y)
        {
            RefreshMissions();
            const int perPage=4;
            int pages=Mathf.Max(1,(missions.Count+perPage-1)/perPage);
            missionPage=Mathf.Clamp(missionPage,0,pages-1);
            Text(x,y,220,20,"Mission",15,faint,true);
            Text(x+223,y,153,20,"Given by",15,faint,true);
            Text(x+388,y,425,20,"Next step",15,faint,true);
            for(int i=0;i<perPage && missionPage*perPage+i<missions.Count;i++){
                var item=missions[missionPage*perPage+i];
                float top=y+26+i*42;
                Fill(x,top-3,822,1,new Color(.33f,.31f,.22f,.28f));
                Text(x,top,220,32,item.title,15,ink,true);
                Text(x+223,top,159,32,item.giver,14,faint);
                BookText(x+388,top+1,434,39,item.step,15);
            }
            if(missions.Count==0)BookText(x,y+40,600,40,"Your journal is up to date. Enjoy the farm.");
            if(pages>1){
                if(Button(x+575,y+194,82,25,"Previous",missionPage>0))missionPage--;
                Text(x+662,y+194,68,25,$"{missionPage+1} / {pages}",14,faint,true,TextAnchor.MiddleCenter);
                if(Button(x+738,y+194,84,25,"Next",missionPage<pages-1))missionPage++;
            }
        }
    }
}
