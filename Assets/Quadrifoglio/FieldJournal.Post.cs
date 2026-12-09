using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        static readonly JournalIcon[] errandIcons = { JournalIcon.Rabbit, JournalIcon.Mailbag, JournalIcon.Mail };
        static readonly (JournalIcon Icon,JournalIllustration Art)[] pinIcons =
        {
            (JournalIcon.Rabbit,JournalIllustration.RabbitPin), (JournalIcon.Tree,JournalIllustration.MulberryPin),
            (JournalIcon.Apple,JournalIllustration.ApplePin), (JournalIcon.Windmill,JournalIllustration.WindmillPin),
            (JournalIcon.Sun,JournalIllustration.SunPin)
        };

        int selectedErrand = -1, selectedPin = -1, selectedStamp;
        int lastErrand = -1;

        void RouteBook(Rect body)
        {
            var post = game.Post;
            var list = BookSplit(body,494,out var panel);
            int active = post.Discovered ? post.JobsDone : -1;
            if (lastErrand!=active)
            {
                selectedErrand = active;
                lastErrand = active;
            }

            if (!post.Discovered)
            {
                BookHeading(list,"Finds");
                if (BookRow(BookRect(list,0,30,list.width,46),"An unsigned postcard","",JournalIcon.Mail,selectedPin<0))
                    selectedPin = -1;
            }
            else
            {
                BookHeading(list,"Ada’s errands",$"{active} / {errandIcons.Length} done");
                for (int i=0;i<errandIcons.Length;i++)
                {
                    bool selected = selectedPin<0 && selectedErrand==i;
                    var status = i<active?JournalIcon.Check:i>active?JournalIcon.Lock:selected?JournalIcon.Arrow:(JournalIcon?)null;
                    string location = i==active ? post.DestinationName : "";
                    if (BookRow(BookRect(list,0,30+i*51,list.width,46),PostRoute.Titles[i],location,errandIcons[i],selected,status))
                        SelectErrand(i);
                }
                if (active==errandIcons.Length &&
                    BookRow(BookRect(list,0,183,list.width,46),"The packers’ change","",JournalIcon.Coin,
                        selectedPin<0 && selectedErrand==active,post.CacheFound?JournalIcon.Check:null))
                    SelectErrand(active);
            }

            float pinsY = active==errandIcons.Length ? 232 : post.Discovered ? 189 : 98;
            var pins = BookRect(list,0,pinsY,list.width,list.height-pinsY);
            BookHeading(pins,"Enamel pins",$"{post.Pins} / {pinIcons.Length}");
            for (int i=0;i<pinIcons.Length;i++)
            {
                bool collected = post.OwnsPin(i);
                var (icon,art) = pinIcons[i];
                if (BookTile(BookGrid(pins,i,5,27,64),PostRoute.PinNames[i],icon,selectedPin==i,
                    collected?JournalIcon.Check:null,illustration:art,illustrationOpacity:collected?1f:.74f))
                    selectedPin = i;
            }

            if (selectedPin>=0)
            {
                var (icon,art) = pinIcons[selectedPin];
                var pin = BookDetail(panel,PostRoute.PinNames[selectedPin],icon,illustration:art);
                bool owned = post.OwnsPin(selectedPin);
                BookStatus(pin,0,owned?JournalIcon.Check:JournalIcon.Search,owned?"Collected":"Undiscovered");
                BookCopy(pin,35,49,PostRoute.PinHints[selectedPin],16);
                BookCopy(pin,94,65,post.Pins==pinIcons.Length?"Set complete  ·  +25 cm reach applied"
                    :"Complete the set for +25 cm picking reach.",14);
                return;
            }
            if (!post.Discovered)
            {
                var postcard = BookDetail(panel,"An unsigned postcard",JournalIcon.Mail);
                BookCopy(postcard,0,70,"Someone still collects the farm mail.",16);
                return;
            }
            if (selectedErrand==errandIcons.Length)
            {
                var cache = BookDetail(panel,"The packers’ change",JournalIcon.Coin,bookGold);
                BookCopy(cache,0,67,post.Task,16);
                BookStatus(cache,79,JournalIcon.Mail,post.Reward);
                if (post.CacheFound) BookStatus(cache,113,JournalIcon.Check,"Carrot fund  ·  0.27 CC");
                return;
            }

            var detail = BookDetail(panel,PostRoute.Titles[selectedErrand],errandIcons[selectedErrand]);
            if (selectedErrand!=active)
            {
                bool done = selectedErrand<active;
                BookStatus(detail,0,done?JournalIcon.Check:JournalIcon.Lock,done?"Complete":"Locked");
                return;
            }

            BookCopy(detail,0,65,post.Task,16);
            BookStatus(detail,75,JournalIcon.Coin,post.Reward);
            if (LinenButton(BookRect(detail,0,detail.height-31,detail.width,31),
                post.Tracking?"Stop tracking errand":"Track errand",true))
                game.TrackPost();
        }

        void SelectErrand(int index)
        {
            selectedErrand = index;
            selectedPin = -1;
        }

        void AchievementsBook(Rect body)
        {
            var achievements = game.Achievements;
            var entries = FarmAchievements.Entries;
            int count = 0;
            for (int i=0;i<entries.Length;i++)
            {
                var entry = entries[i];
                var row = BookRect(body,0,32+i*77,body.width,66);
                if (TakeClick(row)) selectedStamp = i;

                bool earned = achievements.IsUnlocked(entry);
                bool hidden = entry.Hidden && !earned;
                bool showDescription = !hidden && selectedStamp==i;
                if (earned) count++;
                if (earned || row.Contains(pointer)) Rounded(row,oliveWash);
                if (selectedStamp==i)
                    Rounded(BookRect(row,3,10,3,46),olive,1.5f);

                DrawAchievementStamp(row.x+14,row.y+9,48,hidden?JournalIcon.Book:AchievementIcon(entry),earned);
                BookLabel(BookRect(row,79,5,row.width-197,showDescription?29:55),
                    hidden?"Hidden achievement":entry.Title,19,oliveInk,true);
                if (showDescription)
                    BookCopy(BookRect(row,79,0,row.width-197,row.height),35,29,entry.Description);

                var status = BookRect(row,row.width-101,20,86,26);
                Rounded(status,earned?olive:oliveWash,6);
                BookLabel(status,earned?"Earned":"Locked",14,earned?linen:oliveInk,true,TextAnchor.MiddleCenter);
                Fill(row.x+13,row.y+70,row.width-26,1,rule);
            }
            LinenText(BookRect(body,body.width-238,0,224,25),$"{count} / {entries.Length} earned",15,oliveInk,
                alignment:TextAnchor.MiddleRight);
        }
    }
}
