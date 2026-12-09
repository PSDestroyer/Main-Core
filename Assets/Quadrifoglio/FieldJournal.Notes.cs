using UnityEngine;
using Gift=Quadrifoglio.CloverField.Gift;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        enum NoteTab { Rare, Folklore, Coins, Workshop, Leaves, Keepsakes }

        static readonly (string Title,JournalIcon Icon)[] noteTabs =
        {
            ("Rare pocket",JournalIcon.Basket), ("Folklore",JournalIcon.Folklore),
            ("Coin album",JournalIcon.Coin), ("Mill workshop",JournalIcon.Wrench),
            ("Quadrifogli",JournalIcon.BookLeafOutline), ("Keepsakes",JournalIcon.Archive)
        };
        static readonly (string Label,Color Color)[] rareLeaves =
        {
            ("Dew",new Color(.46f,.62f,.52f).linear), ("Copper",new Color(.71f,.44f,.30f).linear),
            ("Moon",new Color(.52f,.60f,.75f).linear)
        };
        static readonly (string Name,string Title)[] giftNames =
        {
            ("Red","Red quadrifoglio"), ("Blue","Blue quadrifoglio"), ("Silver","Silver quadrifoglio"),
            ("Green","Green quadrifoglio"), ("Violet","Violet quadrifoglio"),
            ("Ivory leaf","Ivory quadrifoglio"), ("Gold","Gold quadrifoglio")
        };
        static readonly JournalIcon[] coinMotifs =
        {
            JournalIcon.Cup,JournalIcon.Footprints,JournalIcon.Windmill,JournalIcon.Droplet,
            JournalIcon.Leaf,JournalIcon.Moon,JournalIcon.Badge,JournalIcon.Flask
        };
        static readonly (string Label,JournalIcon Icon)[] workshopSteps =
        {
            ("Letter",JournalIcon.Mail), ("Green leaf",JournalIcon.BookLeafOutline), ("Press",JournalIcon.Press),
            ("Trace",JournalIcon.Notes), ("Mount",JournalIcon.Badge)
        };
        static readonly (string Title,string Giver,JournalIcon Icon)[] memories =
        {
            ("Lucia’s postcard","Ada Bellini",JournalIcon.Mail), ("Summer at the hutches","Nonno Enzo",JournalIcon.Photo),
            ("The crooked rabbit","Nino",JournalIcon.Rabbit), ("Four leaves for the vintage","Adriano Vite",JournalIcon.Flask),
            ("A place at supper","The Folletti",JournalIcon.Cup)
        };

        NoteTab note;
        int kind,folkPage,coinIndex,leafIndex;
        int keepsakePage = -1, workshopPage = -1, lastWorkshopStep = -1;
        bool showClue, showKeepsakeNote;

        void FieldNotes(Rect body)
        {
            const float railWidth = 130;
            for (int i=0;i<noteTabs.Length;i++)
            {
                var rect = BookRect(body,0,5+i*39,railWidth-9,34);
                if (TakeClick(rect)) note = (NoteTab)i;
                bool selected = note==(NoteTab)i;
                if (selected || rect.Contains(pointer))
                    Rounded(rect,selected?bookSelected:bookWash,5);
                var (label,icon) = noteTabs[i];
                var glyph = BookRect(rect,7,6,21,21);
                if (icon==JournalIcon.BookLeafOutline) DrawBookClover(glyph,olive);
                else DrawJournalIcon(glyph,icon,oliveInk);
                BookLabel(BookRect(rect,33,0,rect.width-38,34),label,14,oliveInk,selected);
            }
            Fill(body.x+railWidth,body.y,1,body.height,rule);
            var content = BookRect(body,railWidth+14,0,body.width-railWidth-14,body.height);
            var list = BookSplit(content,412,out var panel);
            switch (note)
            {
                case NoteTab.Rare: RarePocket(list,panel); break;
                case NoteTab.Folklore: FolkloreNotes(list,panel); break;
                case NoteTab.Coins: CoinAlbum(list,panel); break;
                case NoteTab.Workshop: WorkshopNotes(list,panel); break;
                case NoteTab.Leaves: QuadrifoglioNotes(list,panel); break;
                case NoteTab.Keepsakes: KeepsakeNotes(list,panel); break;
            }
        }

        void RarePocket(Rect list,Rect panel)
        {
            var lore = game.Lore;
            var finds = lore.Finds;
            int specimens = finds.Count(Variety.Dew)+finds.Count(Variety.Copper)+finds.Count(Variety.Moon);
            BookHeading(list,"Rare pocket",$"Specimens · {specimens}");
            for (int i=0;i<rareLeaves.Length;i++)
            {
                var variety = (Variety)i;
                if (BookTile(BookGrid(list,i,3,32,98),rareLeaves[i].Label,JournalIcon.Leaf,i==kind,
                    finds.Pressed(variety)?JournalIcon.Check:null,rareLeaves[i].Color,clover:true))
                    kind = i;
                BookLabel(BookGrid(list,i,3,135,23),$"×{finds.Count(variety)}",14,bookMuted,true,TextAnchor.MiddleCenter);
            }
            var chosen = (Variety)kind;
            bool pressed = finds.Pressed(chosen), reserved = lore.Reserved==chosen;
            bool available = lore.Available(chosen)>0;
            var detail = BookDetail(panel,FieldFinds.Names[kind],JournalIcon.Leaf,rareLeaves[kind].Color,clover:true,compact:true);
            BookCopy(detail,0,61,FieldFinds.Hints[kind]);
            if (pressed) BookStatus(detail,65,JournalIcon.Check,"Pressed page complete");
            if (reserved) BookStatus(detail,90,JournalIcon.Badge,"One reserved for the badge");

            if (finds.Count(chosen)==0) return;
            float buttonY = detail.height-90;
            if (!pressed && LinenButton(BookRect(detail,0,buttonY,detail.width,26),"Press one",available))
                lore.PressRare(chosen);
            if (LinenButton(BookRect(detail,0,buttonY+32,detail.width,26),
                $"Sell · {HarvestLedger.Money(FieldFinds.Values[kind])}",lore.AtBuyer && available,quiet:true))
                lore.SellRare(chosen);
            if (LinenButton(BookRect(detail,0,buttonY+64,detail.width,26),
                reserved?"Release reservation":"Reserve for the badge",finds.Count(chosen)>0 && lore.Job<Commission.Traced,quiet:true))
                lore.Reserve(chosen);
            if (available && !lore.AtBuyer)
                BookCopy(detail,104,28,"Sell at Enzo’s counter or the dish.",12);
        }

        void FolkloreNotes(Rect list,Rect panel)
        {
            var lore = game.Lore;
            var finds = lore.Finds;
            BookHeading(list,"Field folklore");
            fieldBookSketch ??= Resources.Load<Texture2D>("FieldBookSketch");
            if (BookTile(BookGrid(list,0,2,32,124),"Nino’s sketch",finds.Drawing?JournalIcon.Footprints:JournalIcon.Lock,
                folkPage==0,art:finds.Drawing?fieldBookSketch:null))
                SelectClue(0);
            if (BookTile(BookGrid(list,1,2,32,124),"Radura del Pozzo",finds.Postcard?JournalIcon.Well:JournalIcon.Lock,
                folkPage==1))
                SelectClue(1);
            if (BookRow(BookRect(list,0,170,list.width,46),"Hidden signs on the farm","",JournalIcon.Folklore,folkPage==2))
                SelectClue(2);

            if (folkPage==2)
            {
                var clues = BookDetail(panel,"Hidden signs on the farm",JournalIcon.Folklore);
                BookCopy(clues,0,59,lore.GuestsText);
                BookCopy(clues,70,89,"By the mailbag at Gelseto, look for Nino’s little shoeprints. At the broken mill wall, look for the fallen stones.");
                return;
            }

            bool well = folkPage==1;
            bool discovered = well ? finds.Postcard : finds.Drawing;
            var detail = BookDetail(panel,well?"Radura del Pozzo":"Nino’s sketch",
                discovered ? well?JournalIcon.Well:JournalIcon.Footprints : JournalIcon.Lock);
            if (!discovered)
            {
                BookStatus(detail,0,JournalIcon.Lock,"Undiscovered");
                BookCopy(detail,34,55,"Look for the matchbox fair under the mill after sunset.");
                return;
            }

            BookStatus(detail,0,JournalIcon.Pin,well?"The old well":"Gelseto");
            if (LinenButton(BookRect(detail,0,detail.height-30,detail.width,30),
                showClue?"Hide clue":"Read clue",true,quiet:true)) showClue = !showClue;
            if (showClue)
                BookCopy(detail,34,85,well?"Behind the farmhouse, take the wooded path to the old well."
                    :"Look for Nino’s little shoes by the fallen mailbag at Gelseto.",16);
        }

        void SelectClue(int page)
        {
            if (page!=folkPage) showClue = false;
            folkPage = page;
        }

        void CoinAlbum(Rect list,Rect panel)
        {
            var lore = game.Lore;
            var finds = lore.Finds;
            int count = finds.Album.Count;
            BookHeading(list,"Coin album",$"{count} / {coinMotifs.Length} impressions");
            for (int i=0;i<coinMotifs.Length;i++)
            {
                bool known = i<count;
                var icon = known ? coinMotifs[(int)finds.Album[i]] : JournalIcon.Lock;
                var tile = BookGrid(list,i,4,32,83);
                if (BookSelection(tile,coinIndex==i)) coinIndex = i;
                var medal = BookRect(tile,(tile.width-54)*.5f,(tile.height-54)*.5f,54,54);
                if (known)
                {
                    Rounded(medal,bookGold,27);
                    Rounded(BookRect(medal,2,2,50,50),oliveWash,25);
                    DrawJournalIcon(BookRect(medal,9,9,36,36),icon,oliveInk);
                }
                else DrawJournalIcon(BookRect(medal,9,9,36,36),icon,bookLocked);
            }
            if (coinIndex>=count)
            {
                var empty = BookDetail(panel,"Undiscovered impression",JournalIcon.Lock);
                if (count==0) BookCopy(empty,0,100,lore.GuestsText);
                return;
            }

            var coin = finds.Album[coinIndex];
            var origin = finds.Origin(coin);
            var detail = BookDetail(panel,FieldFinds.CoinNames[(int)coin],coinMotifs[(int)coin],bookGold);
            BookStatus(detail,0,JournalIcon.Coin,$"CloverCoins · {finds.Coins}");
            BookCopy(detail,35,43,$"Origin · {origin.x:0} east / {origin.z:0} north");
            if (!finds.Has(Discovery.SupperGuests))
                BookCopy(detail,77,48,lore.GuestsText,13);
            bool canSpin = finds.Has(Discovery.SupperGuests) && !game.Power.Powered && !game.Power.Mounted && !game.PushingCart;
            if (LinenButton(BookRect(detail,0,detail.height-31,detail.width,31),"Spin coin",canSpin))
            {
                game.SetView(FieldSession.View.Field);
                lore.Spin(coinIndex);
            }
        }

        void WorkshopNotes(Rect list,Rect panel)
        {
            var lore = game.Lore;
            int current = lore.Job switch
            {
                Commission.SealedLetter or Commission.AwaitingVisit=>0, Commission.SeekSpecimen=>1,
                Commission.Fresh=>2, Commission.Pressed=>3, Commission.Traced=>4, _=>5
            };
            if (lastWorkshopStep!=current)
            {
                workshopPage = Mathf.Min(current,4);
                lastWorkshopStep = current;
            }
            BookHeading(list,"Mill workshop",$"{current} / 5 steps");
            Fill(list.x+39,list.y+58,list.width-78,1,rule);
            for (int i=0;i<workshopSteps.Length;i++)
            {
                var tile = BookGrid(list,i,5,32,75);
                var (label,icon) = workshopSteps[i];
                if (BookTile(tile,label,icon,workshopPage==i,i<current?JournalIcon.Check:i>current?JournalIcon.Lock:null,
                    i==1?leafColors[(int)Gift.Green]:null,clover:i==1))
                    workshopPage = i;
            }

            var banner = BookRect(list,0,122,list.width,114);
            BookSurface(banner,bookWash,rule);
            if (lore.Job==Commission.Mounted && lore.CarPhoto)
                GUI.DrawTexture(BookRect(banner,8,8,146,98),lore.CarPhoto,ScaleMode.ScaleToFit);
            else
            {
                // Use just the illustration inside the mill's enamel sign.
                var millArt = new Rect(1061f/1536,311f/1024,137f/1536,152f/1024);
                GUI.DrawTextureWithTexCoords(BookRect(banner,30,8,90,100),game.ValleyPlates,millArt);
            }
            BookLabel(BookRect(banner,167,30,banner.width-181,25),"The racing badge",18,oliveInk,true);
            BookLabel(BookRect(banner,167,58,banner.width-181,22),"Poggio del Mulino",14,bookMuted);

            var step = workshopSteps[workshopPage];
            string title = workshopPage==2 ? "Press the green leaf" : step.Label;
            var detail = BookDetail(panel,title,step.Icon,workshopPage==1?leafColors[(int)Gift.Green]:null,workshopPage==1,compact:true);
            if (workshopPage>current)
            {
                BookStatus(detail,0,JournalIcon.Lock,"Locked");
                return;
            }
            if (workshopPage==current || current==5 && workshopPage==4)
            {
                BookCopy(detail,0,77,lore.JobText,16);
                if (current<5 && lore.Job>=Commission.AwaitingVisit)
                    BookStatus(detail,85,JournalIcon.Player,"Lorenzo");
            }
            if (workshopPage<current)
                BookStatus(detail,workshopPage==4?80:0,JournalIcon.Check,"Complete");
            if (lore.SitePhoto && workshopPage==1)
                GUI.DrawTexture(BookRect(detail,0,31,detail.width,137),lore.SitePhoto,ScaleMode.ScaleToFit);
            if (lore.CarPhoto && current==5 && workshopPage==4)
                GUI.DrawTexture(BookRect(detail,0,112,detail.width,106),lore.CarPhoto,ScaleMode.ScaleToFit);
        }

        void QuadrifoglioNotes(Rect list,Rect panel)
        {
            int delivered = 0;
            for (int i=0;i<giftNames.Length;i++)
            {
                var gift = (Gift)i;
                bool done = game.Field.Delivered(gift);
                if (done) delivered++;
                var status = done ? JournalIcon.Check : game.Field.Carrying(gift) ? JournalIcon.Basket : JournalIcon.Search;
                if (BookTile(BookGrid(list,i,4,32,83),giftNames[i].Name,JournalIcon.Leaf,i==leafIndex,status,
                    leafColors[i],clover:true)) leafIndex = i;
            }
            BookHeading(list,"Quadrifogli",$"{delivered} / {giftNames.Length} delivered");

            var selected = (Gift)leafIndex;
            bool sent = game.Field.Delivered(selected), carried = game.Field.Carrying(selected);
            string meadow = leafIndex==0 ? "Prato dei Conigli" : game.Field.Meadows.Parcels[leafIndex-1].Name;
            string recipient = selected==Gift.Blue && !game.Post.Discovered ?
                "the post carrier" : CloverField.Recipients[leafIndex];
            var detail = BookDetail(panel,giftNames[leafIndex].Title,JournalIcon.Leaf,leafColors[leafIndex],clover:true);
            BookStatus(detail,0,sent?JournalIcon.Check:carried?JournalIcon.Basket:JournalIcon.Search,
                sent?"Delivered":carried?"In your pocket":"In the meadow");
            BookStatus(detail,39,JournalIcon.Pin,meadow);
            BookStatus(detail,69,JournalIcon.Player,recipient);
        }

        void KeepsakeNotes(Rect list,Rect panel)
        {
            var lore = game.Lore;
            bool Kept(int i) => i switch
            {
                0=>lore.CardFiled, 1=>lore.PhotoRead, 2=>lore.ToyKept, 3=>lore.VintageBottled, _=>lore.SupperSeen
            };
            Texture Print(int i) => i==0 ? lore.PostcardPrint : i==1 ? lore.FamilyPrint : null;

            int collected = 0;
            for (int i=0;i<memories.Length;i++)
                if (Kept(i))
                {
                    if (keepsakePage<0) keepsakePage = i;
                    collected++;
                }
            BookHeading(list,"Keepsakes",$"{collected} / {memories.Length} collected");
            int index = 0;
            for (int i=0;i<memories.Length;i++)
            {
                if (!Kept(i)) continue;
                var memory = memories[i];
                if (BookTile(BookGrid(list,index++,2,32,88),memory.Title,memory.Icon,keepsakePage==i,art:Print(i)))
                    SelectKeepsake(i);
            }
            float lockedY = 32+Mathf.CeilToInt(index*.5f)*96;
            for (int i=0, locked=0;i<memories.Length;i++)
            {
                if (Kept(i)) continue;
                var tile = BookGrid(list,locked++,3,lockedY,58);
                if (BookTile(tile,"",JournalIcon.Lock,keepsakePage==i)) SelectKeepsake(i);
            }

            if (keepsakePage<0 || !Kept(keepsakePage))
            {
                var empty = BookDetail(panel,"Undiscovered keepsake",JournalIcon.Lock);
                BookCopy(empty,0,70,"Memories from the people you meet will go here.");
                return;
            }

            var selected = memories[keepsakePage];
            var detail = BookDetail(panel,selected.Title,selected.Icon,art:Print(keepsakePage));
            BookStatus(detail,0,JournalIcon.Player,selected.Giver);
            if (LinenButton(BookRect(detail,0,detail.height-30,detail.width,30),
                showKeepsakeNote?"Hide note":"Read note",true,quiet:showKeepsakeNote)) showKeepsakeNote = !showKeepsakeNote;
            if (!showKeepsakeNote) return;
            string line = keepsakePage switch
            {
                0=>ValleyLore.PostcardText, 1=>ValleyLore.PhotoText,
                2=>"Under the base, two initials: M + L. The crooked ear matches the old drawing.",
                3=>"An ivory quadrifoglio floats in Adriano’s wine at Vigna del Mulino.",
                _=>"Three guests shared one stem. The last one stayed to wash the saucer."
            };
            BookCopy(detail,33,91,line,16);
        }

        void SelectKeepsake(int page)
        {
            if (page!=keepsakePage) showKeepsakeNote = false;
            keepsakePage = page;
        }
    }
}
