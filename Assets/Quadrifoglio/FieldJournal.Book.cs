using UnityEngine;
using Gift=Quadrifoglio.CloverField.Gift;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        static readonly Color bookWash = new Color(.955f,.918f,.828f).linear;
        static readonly Color bookSelected = new Color(.901f,.903f,.796f).linear;
        static readonly Color bookMuted = new Color(.36f,.39f,.28f).linear;
        static readonly Color bookLocked = new Color(.52f,.51f,.39f).linear;
        static readonly Color bookGold = new Color(.73f,.51f,.22f).linear;
        static readonly Color[] leafColors =
        {
            new Color(.72f,.30f,.24f).linear, new Color(.31f,.52f,.71f).linear,
            new Color(.65f,.70f,.75f).linear, new Color(.40f,.56f,.29f).linear,
            new Color(.55f,.40f,.67f).linear, new Color(.95f,.88f,.67f).linear,
            new Color(.85f,.64f,.26f).linear
        };

        void DrawFieldBook(float x,float y)
        {
            DrawJournalIcon(new Rect(x+25,y+13,34,34),JournalIcon.Book,oliveInk);
            LinenText(new Rect(x+68,y+8,474,43),"Field Journal",27,oliveInk,true);
            DrawBalance(x,y);

            for (int i=0;i<bookTabs.Length;i++)
            {
                var tab = bookTabs[i];
                var rect = new Rect(x+26+i*134,y+54,123,32);
                string label = tab==BookTab.Post ? game.Post.Discovered?"Post route":"Finds" : tab.ToString();
                var icon = tab switch
                {
                    BookTab.Missions=>JournalIcon.Missions, BookTab.Notes=>JournalIcon.Notes,
                    BookTab.Post=>JournalIcon.Mail, _=>JournalIcon.Stamp
                };
                if (TakeClick(rect)) bookTab = tab;
                bool selected = bookTab==tab;
                if (selected || rect.Contains(pointer)) Rounded(rect,selected?bookSelected:bookWash,5);
                DrawJournalIcon(new Rect(rect.x+8,rect.y+5,21,21),icon,oliveInk);
                BookLabel(new Rect(rect.x+34,rect.y,rect.width-39,30),label,15,oliveInk,selected);
                if (selected) Rounded(new Rect(rect.x+3,rect.yMax-2,rect.width-6,3),olive,1.5f);
            }
            Fill(x+26,y+90,824,1,rule);
            var body = new Rect(x+26,y+104,824,322);
            switch (bookTab)
            {
                case BookTab.Missions: MissionBook(body); break;
                case BookTab.Notes: FieldNotes(body); break;
                case BookTab.Post: RouteBook(body); break;
                case BookTab.Stamps: AchievementsBook(body); break;
            }
        }

        // Offsets in all book screens are relative to the same scaled layout.
        static Rect BookRect(Rect area,float x,float y,float w,float h) => new(area.x+x,area.y+y,w,h);
        static Rect BookSplit(Rect area,float leftWidth,out Rect detail)
        {
            detail = BookRect(area,leftWidth+14,0,area.width-leftWidth-14,area.height);
            return BookRect(area,0,0,leftWidth,area.height);
        }

        void BookLabel(Rect rect,string words,int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            while (size>8 && LinenWidth(words,size,bold)>rect.width-3) size--;
            LinenText(rect,words,size,color,bold,anchor);
        }

        void BookHeading(Rect area,string title,string total="")
        {
            float countWidth = string.IsNullOrEmpty(total) ? 0 : LinenWidth(total,13)+10;
            BookLabel(BookRect(area,2,0,area.width-countWidth-4,25),title,19,oliveInk,true);
            if (countWidth>0)
                LinenText(BookRect(area,area.width-countWidth,0,countWidth-2,25),total,13,bookMuted,
                    alignment:TextAnchor.MiddleRight);
        }

        static void BookSurface(Rect rect,Color fill,Color edge)
        {
            Rounded(rect,edge,7);
            Rounded(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),fill,6);
        }

        bool BookSelection(Rect rect,bool selected)
        {
            bool clicked = TakeClick(rect);
            bool highlight = selected || clicked;
            BookSurface(rect,highlight?bookSelected:rect.Contains(pointer)?oliveWash:bookWash,highlight?olive:rule);
            return clicked;
        }

        void BookIcon(Rect rect,JournalIcon icon,Color color,Gift? leaf=null)
        {
            if (leaf is Gift gift) DrawBookClover(rect,leafColors[(int)gift]);
            else DrawJournalIcon(rect,icon,color);
        }

        void DrawBookClover(Rect rect,Color color)
        {
            DrawJournalIcon(rect,JournalIcon.BookLeaf,color);
            DrawJournalIcon(rect,JournalIcon.BookLeafOutline,oliveInk);
        }

        bool BookRow(Rect row,string title,string subtitle,JournalIcon icon,bool selected,
            JournalIcon? state=null,Gift? leaf=null)
        {
            bool clicked = BookSelection(row,selected);
            bool locked = state==JournalIcon.Lock;
            BookIcon(BookRect(row,10,8,30,30),icon,locked?bookLocked:oliveInk,leaf);
            float labelWidth = row.width-88;
            BookLabel(BookRect(row,51,4,labelWidth,string.IsNullOrEmpty(subtitle)?38:22),
                title,16,locked?bookMuted:oliveInk,true);
            if (!string.IsNullOrEmpty(subtitle))
                BookLabel(BookRect(row,52,26,labelWidth,16),subtitle,12,bookMuted);
            if (state is JournalIcon status)
                DrawJournalIcon(BookRect(row,row.width-32,13,19,19),status,locked?bookLocked:olive);
            return clicked;
        }

        bool BookTile(Rect tile,string caption,JournalIcon icon,bool selected,JournalIcon? state=null,
            Color? tint=null,bool clover=false,Texture art=null,string count="",
            JournalIllustration? illustration=null,float illustrationOpacity=1)
        {
            bool clicked = BookSelection(tile,selected);
            var color = tint ?? (state==JournalIcon.Lock ? bookLocked : oliveInk);
            if (art)
                GUI.DrawTexture(BookRect(tile,8,8,tile.width-16,tile.height-34),art,ScaleMode.ScaleToFit);
            else
            {
                float size = Mathf.Min(42,tile.height-31);
                var rect = BookRect(tile,(tile.width-size)*.5f,6,size,size);
                if (illustration is JournalIllustration rendered) DrawJournalIllustration(rect,rendered,illustrationOpacity);
                else if (clover) DrawBookClover(rect,color);
                else DrawJournalIcon(rect,icon,color);
            }
            if (state is JournalIcon status)
            {
                var rect = BookRect(tile,tile.width-23,5,18,18);
                Rounded(rect,selected||clicked?bookSelected:bookWash,4);
                DrawJournalIcon(rect,status,status==JournalIcon.Lock?bookLocked:oliveInk);
            }
            if (!string.IsNullOrEmpty(count))
                BookLabel(BookRect(tile,tile.width-31,5,25,16),count,12,oliveInk,true,TextAnchor.MiddleRight);
            BookLabel(BookRect(tile,4,tile.height-25,tile.width-8,21),caption,13,
                state==JournalIcon.Lock?bookMuted:oliveInk,true,TextAnchor.MiddleCenter);
            return clicked;
        }

        static Rect BookGrid(Rect area,int index,int columns,float top,float rowHeight)
        {
            const float gap = 8;
            float tileWidth = (area.width-gap*(columns-1))/columns;
            return BookRect(area,index%columns*(tileWidth+gap),top+index/columns*(rowHeight+gap),tileWidth,rowHeight);
        }

        Rect BookDetail(Rect panel,string title,JournalIcon icon,Color? tint=null,bool clover=false,
            bool compact=false,Texture art=null,JournalIllustration? illustration=null)
        {
            BookSurface(panel,bookWash,rule);
            var plaque = compact ? BookRect(panel,13,14,48,48) : BookRect(panel,13,13,panel.width-26,76);
            Rounded(plaque,oliveWash,8);
            float size = compact ? 36 : 57;
            var glyph = BookRect(plaque,(plaque.width-size)*.5f,(plaque.height-size)*.5f,size,size);
            if (art)
                GUI.DrawTexture(BookRect(plaque,4,3,plaque.width-8,plaque.height-6),art,ScaleMode.ScaleToFit);
            else if (illustration is JournalIllustration rendered) DrawJournalIllustration(glyph,rendered);
            else if (clover) DrawBookClover(glyph,tint ?? olive);
            else DrawJournalIcon(glyph,icon,tint ?? oliveInk);

            var heading = compact ? BookRect(panel,72,12,panel.width-84,50)
                : BookRect(panel,14,91,panel.width-28,39);
            LinenText(heading,title,BookWrapSize(heading,title,19,true),oliveInk,true,wrap:true);
            float line = compact ? 73 : 134;
            Fill(panel.x+14,panel.y+line,panel.width-28,1,rule);
            return BookRect(panel,14,line+13,panel.width-28,panel.height-line-27);
        }

        int BookWrapSize(Rect rect,string words,int size,bool bold)
        {
            journalType.wordWrap = true;
            journalType.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            var text = new GUIContent(Local(words));
            for (;size>12;size--)
            {
                journalType.fontSize = size;
                if (journalType.CalcHeight(text,rect.width)<=rect.height) break;
            }
            return size;
        }

        void BookCopy(Rect area,float y,float h,string words,int size=15)
        {
            var rect = BookRect(area,0,y,area.width,h);
            LinenText(rect,words,BookWrapSize(rect,words,size,false),oliveInk,alignment:TextAnchor.UpperLeft,wrap:true);
        }

        void BookStatus(Rect area,float y,JournalIcon icon,string caption)
        {
            if (icon==JournalIcon.Player && PortraitOf(caption) is JournalIllustration person)
            {
                DrawJournalIllustration(BookRect(area,0,y-4,30,30),person);
                BookLabel(BookRect(area,36,y,area.width-36,23),caption,14,oliveInk,true);
                return;
            }
            if (icon==JournalIcon.Player && caption=="Matchbox fair") icon = JournalIcon.Folklore;
            DrawJournalIcon(BookRect(area,0,y+2,19,19),icon,olive);
            BookLabel(BookRect(area,25,y,area.width-25,23),caption,14,oliveInk,true);
        }
    }
}
