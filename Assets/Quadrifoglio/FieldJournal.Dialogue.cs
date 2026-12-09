using System;
using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        const float DialogueWidth = 724, DialogueInset = 18, NamedLineTop = 46;
        static readonly string[] talkingCharacters = { "Nonno Enzo", "Ada Bellini", "Lorenzo" };

        bool RouteDialogue()
        {
            string line = game.SpokenLine;
            if (string.IsNullOrEmpty(line)) return false;

            string speaker = "";
            int colon = line.IndexOf(':');
            if (colon>=0)
            {
                // Unattributed route updates can also contain a colon.
                foreach (string name in talkingCharacters)
                {
                    if (colon!=name.Length || !line.StartsWith(name,StringComparison.Ordinal)) continue;
                    speaker = name;
                    line = line.Substring(colon+1).TrimStart();
                    break;
                }
            }

            const float w = 700;
            const int size = 17;
            float body = DialogueLineHeight(line,w,size);
            float cardHeight = (speaker.Length>0?NamedLineTop:14)+body+13;
            float bottomMargin = CartBadgeVisible && !game.Power.Mounted ? 140 : 108;
            var rect = new Rect((width-w)*.5f,height-cardHeight-bottomMargin,w,cardHeight);
            DrawDialogueCard(rect,speaker,line,size,body);
            return true;
        }

        void Subtitles()
        {
            var story = game.Story;
            string line = story.Caption;
            if (string.IsNullOrEmpty(line))
            {
                var skip = new Rect(width-166,height-53,146,32);
                LinenCard(skip);
                DialogueKeyHint(skip.x+7,skip.y+4,43,"{Confirm}","Skip scene");
                return;
            }
            const int size = 20;
            float body = DialogueLineHeight(line,DialogueWidth,size);
            float cardHeight = NamedLineTop+body+46;
            var rect = new Rect((width-DialogueWidth)*.5f,height-cardHeight-21,DialogueWidth,cardHeight);
            DrawDialogueCard(rect,story.Speaker,line,size,body);

            float left = rect.x+DialogueInset;
            float footer = rect.yMax-33;
            Fill(left,footer-5,rect.width-2*DialogueInset,1,rule);
            if (story.WaitingForCard)
            {
                DialogueKeyHint(left,footer,39,"{Harvest}","Place the gold clover");
                return;
            }

            DialogueKeyHint(left,footer,22,"{AutoAdvance}",story.AutoAdvance?"Auto-advance on":"Auto-advance off");
            DialogueKeyHint(left+168,footer,43,"{Jump}","Next line");
            DialogueKeyHint(left+301,footer,43,"{Confirm}","Skip scene");
        }

        void GrandpaConversation()
        {
            const float gap = 8;
            bool answered = game.GrandpaAnswered;
            float body = answered?DialogueLineHeight(game.GrandpaConversationLine,DialogueWidth,20):0;
            int topics=(game.GrandpaHasRouteTopic?1:0)+(game.GrandpaHasRedTopic?1:0)+(game.GrandpaHasHarvestTopic?1:0);
            int columns=topics==3 && !answered?2:3;
            float cardHeight = answered?NamedLineTop+body+57:columns==2?136:94;
            var rect = new Rect((width-DialogueWidth)*.5f,height-cardHeight-22,DialogueWidth,cardHeight);
            DrawDialogueCard(rect,"Nonno Enzo",game.GrandpaConversationLine,20,body);

            float x = rect.x+DialogueInset;
            float y = answered?rect.yMax-47:rect.y+47;
            float w = (rect.width-2*DialogueInset-(columns-1)*gap)/columns;
            Rect Choice(int index) => new(x+(index%columns)*(w+gap),y+(index/columns)*42,w,34);
            if (answered)
            {
                Fill(x,y-7,rect.width-2*DialogueInset,1,rule);
                if (DialogueChoice(Choice(0),"{Jump}",43,"Back to topics")) game.GrandpaTopics();
                if (DialogueChoice(Choice(2),"Esc",31,"See you later")) game.CloseGrandpaConversation();
                return;
            }
            int next=0;
            if (game.GrandpaHasRouteTopic && DialogueChoice(Choice(next++),"{Hand}",22,game.GrandpaRouteTopic))
                game.AskGrandpaAboutRoute();
            if (game.GrandpaHasRedTopic && DialogueChoice(Choice(next++),"{Rake}",22,"Ask about the red leaf"))
                game.AskGrandpaAboutRedClover();
            if (game.GrandpaHasHarvestTopic && DialogueChoice(Choice(next),"{Brush}",22,"Ask about the harvest"))
                game.AskGrandpaAboutHarvest();
            if (DialogueChoice(Choice(columns==2?3:2),"{Scythe}",22,"See you later")) game.CloseGrandpaConversation();
        }

        void KeepsakeCard()
        {
            var lore=game.Lore;
            const int size=18;
            string line=lore.ReadingLine;
            bool hasLine=!string.IsNullOrEmpty(line);
            float body=hasLine?DialogueLineHeight(line,DialogueWidth,size):0;
            float cardHeight=hasLine?NamedLineTop+body+42:82;
            var rect=new Rect((width-DialogueWidth)*.5f,height-cardHeight-20,DialogueWidth,cardHeight);
            DrawDialogueCard(rect,lore.ReadingTitle,line,size,body);

            float x=rect.x+DialogueInset, y=rect.yMax-31;
            if (hasLine) Fill(x,y-5,rect.width-2*DialogueInset,1,rule);
            if (lore.ReadingAtTable)
            {
                DialogueKeyHint(x,y,31,"Esc","Leave the table");
                return;
            }
            x+=DialogueKeyHint(x,y,31,"{Cart}","Turn over")+25;
            if (lore.ReadingKeepAction is string keep)
                x+=DialogueKeyHint(x,y,31,"{Interact}",keep)+25;
            DialogueKeyHint(x,y,31,"Esc","Put back");
        }

        void DrawDialogueCard(Rect rect,string speaker,string line,int size,float bodyHeight)
        {
            LinenCard(rect,10);
            float left = rect.x+DialogueInset;
            float available = rect.width-2*DialogueInset;
            float bodyTop = rect.y+14;
            if (!string.IsNullOrEmpty(speaker))
            {
                Rounded(new Rect(left,rect.y+13,3,20),olive,1.5f);
                LinenText(new Rect(left+11,rect.y+8,available-11,29),speaker,18,oliveInk,true);
                Fill(left,rect.y+39,available,1,rule);
                bodyTop = rect.y+NamedLineTop;
            }
            if (!string.IsNullOrEmpty(line))
                LinenText(new Rect(left,bodyTop,available,bodyHeight),line,size,oliveInk,
                    alignment:TextAnchor.UpperLeft,wrap:true);
        }

        float DialogueLineHeight(string line,float cardWidth,int fontSize)
        {
            journalType.fontSize = fontSize;
            journalType.fontStyle = FontStyle.Normal;
            journalType.wordWrap = true;
            return Mathf.Max(26,Mathf.Ceil(journalType.CalcHeight(new GUIContent(Local(line)),cardWidth-2*DialogueInset))+3);
        }

        float DialogueKeyHint(float x,float y,float keyWidth,string key,string label)
        {
            keyWidth=Mathf.Max(keyWidth,LinenWidth(key,12,true)+9);
            Keycap(x,y+2,keyWidth,key);
            float labelWidth = LinenWidth(label,14)+4;
            LinenText(new Rect(x+keyWidth+7,y,labelWidth,23),label,14,oliveInk);
            return keyWidth+7+labelWidth;
        }

        bool DialogueChoice(Rect rect,string key,float keyWidth,string text)
        {
            Rounded(rect,rule,6);
            Rounded(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),
                rect.Contains(pointer)?oliveWash:linen,5);
            keyWidth=Mathf.Max(keyWidth,LinenWidth(key,12,true)+9);
            Keycap(rect.x+8,rect.y+7,keyWidth,key);
            LinenText(new Rect(rect.x+keyWidth+16,rect.y,rect.width-keyWidth-23,rect.height),text,15,oliveInk,true);
            return TakeClick(rect);
        }
    }
}
