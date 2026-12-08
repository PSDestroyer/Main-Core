using UnityEngine;

namespace Quadrifoglio
{
    public sealed partial class FieldJournal
    {
        static readonly string[] NoteTabs={"Rare pocket","Field folklore","Coin album","Mill workshop","Quadrifogli","Keepsakes"};
        static readonly string[] MemoryTitles={"Summer at the hutches","A card from Lucia","The crooked rabbit","A mark in the mortar","A place at supper"};
        static readonly string[] MemoryGivers={"Nonno Enzo","Ada Bellini","Nino","Pietro","The Folletti"};
        int note,coinIndex,kind,keepsakePage;
        bool showCard;
        void BookText(float x,float y,float w,float h,string words,int size=15)
        {
            type.wordWrap=true;Text(x,y,w,h,words,size,ink,false,TextAnchor.UpperLeft);type.wordWrap=false;
        }
        void FieldNotes(float x,float y)
        {
            for(int i=0;i<NoteTabs.Length;i++)
                if(Button(x+137*i,y,132,25,NoteTabs[i],note!=i))note=i;
            y+=34;
            var lore=game.Lore;var finds=lore.Finds;
            if(note==0){
                for(int i=0;i<3;i++){
                    var v=(Variety)i;
                    if(Button(x,y+i*34,163,29,FieldFinds.Names[i]+"   ×"+finds.Count(v),kind!=i))kind=i;
                }
                var chosen=(Variety)kind;
                bool owned=finds.Count(chosen)>0;
                float left=x+181;
                Text(left,y,607,24,FieldFinds.Names[kind]+"   ·   "+HarvestLedger.Money(FieldFinds.Values[kind]),20,ink,true);
                BookText(left,y+29,583,45,FieldFinds.Hints[kind]);
                Text(left,y+74,620,23,(finds.Pressed(chosen)?"Pressed page complete":"Press one specimen to complete this page")+
                    (lore.Reserved==chosen?"   ·   One reserved for the badge":""),15,faint,true);
                if(Button(left,y+102,151,30,finds.Pressed(chosen)?"Filed":"Press one",lore.Available(chosen)>0 && !finds.Pressed(chosen)))lore.PressRare(chosen);
                if(Button(left+159,y+102,183,30,"Sell one   "+HarvestLedger.Money(FieldFinds.Values[kind]),lore.AtBuyer && lore.Available(chosen)>0))lore.SellRare(chosen);
                if(Button(left+350,y+102,210,30,lore.Reserved==chosen?"Release reservation":"Reserve for the badge",owned && lore.Job<Commission.Traced))lore.Reserve(chosen);
                BookText(left,y+142,616,38,"Kept in your pocket until you choose. Sell specimens at Grandpa’s counter or the rabbits’ dish.",14);
                if(finds.Pressed(chosen))DrawSprig(x+62,y+124,kind);
            }else if(note==1){
                Text(x,y,415,26,"Through the sight clover",20,ink,true);
                BookText(x,y+31,378,55,lore.GuestsText);
                BookText(x,y+88,378,71,"By the mailbag at Gelseto, look for Nino’s little shoeprints. At the broken mill wall, look for Pietro and the missing stones.",15);
                for(int i=0;i<2;i++)if(Button(x+398+i*209,y,198,27,i==0?"Nino’s sketch":"Radura del Pozzo",showCard!=(i==1)))showCard=i==1;
                if(showCard?finds.Postcard:finds.Drawing)DrawClue(x+400,y+34,showCard);
                else BookText(x+405,y+46,388,92,"A space for an illustrated "+(showCard?"postcard.":"trail drawing.")+" Look for the matchbox fair under the mill after sunset.",16);
            }else if(note==2){
                if(finds.Album.Count==0){
                    BookText(x,y,645,84,"An empty coin sleeve, embossed with four leaves. "+lore.GuestsText,17);return;
                }
                coinIndex=Mathf.Clamp(coinIndex,0,finds.Album.Count-1);
                var entry=finds.Album[coinIndex];var p=finds.Origin(entry);
                Text(x,y,523,30,"CloverCoins   "+finds.Coins+"     ·     Impressions   "+finds.Album.Count+"/"+FieldFinds.CoinNames.Length,21,ink,true);
                for(int i=0;i<finds.Album.Count;i++)
                    if(Button(x+(i/4)*190,y+39+(i%4)*34,182,29,FieldFinds.CoinNames[(int)finds.Album[i]],i!=coinIndex))coinIndex=i;
                BookText(x+405,y+38,407,53,"Four leaves in relief. The pale one remembers where this coin was earned.",16);
                Text(x+405,y+94,393,23,$"Origin   {p.x:0} east   /   {p.z:0} north",15,faint);
                if(Button(x+405,y+124,240,30,"Spin this coin on your finger",finds.Has(Discovery.SupperGuests) && !game.Power.Powered && !game.PushingCart)){
                    game.SetView(FieldSession.View.Field);lore.Spin(coinIndex);
                }
            }else if(note==5){
                bool Kept(int i)=>i switch{0=>lore.PhotoRead,1=>lore.CardFiled,2=>lore.ToyKept,3=>lore.Imprint>=0,_=>lore.SupperSeen};
                if(!Kept(keepsakePage)){
                    for(int i=0;i<MemoryTitles.Length;i++)if(Kept(i)){keepsakePage=i;break;}
                }
                for(int i=0;i<MemoryTitles.Length;i++)
                    if(Button(x,y+i*30,217,27,Kept(i)?MemoryTitles[i]:"—",Kept(i)&&keepsakePage!=i))keepsakePage=i;
                if(!Kept(keepsakePage)){BookText(x+242,y+4,540,52,"Memories from the people you meet will go here.");return;}
                Text(x+242,y,556,25,"Given by   ·   "+MemoryGivers[keepsakePage],17,ink,true);
                if(keepsakePage==1)GUI.DrawTexture(new Rect(x+241,y+38,168,111),lore.PostcardPrint,ScaleMode.ScaleToFit);
                string line=keepsakePage switch{0=>ValleyLore.PhotoText,1=>ValleyLore.PostcardText,2=>"Under the base, two initials: M + L. The crooked ear matches the old drawing.",
                    3=>"Four leaves pressed into the lime of Pietro’s wall.",_=>"Three guests shared one stem. The last one stayed to wash the saucer."};
                BookText(x+(keepsakePage==1?425:242),y+38,keepsakePage==1?375:545,100,line,17);
            }else if(note==4){
                for(int i=0;i<CloverField.Recipients.Length;i++){
                    var gift=(CloverField.Gift)i;
                    var meadow=i==0?"Prato dei Conigli":game.Field.Meadows.Parcels[i-1].Name;
                    var recipient=gift==CloverField.Gift.Blue && !game.Post.Discovered?"the post carrier":CloverField.Recipients[i];
                    var state=game.Field.Delivered(gift)?"Delivered":game.Field.Carrying(gift)?"In your pocket":"In the meadow";
                    Text(x,y+i*24,197,23,meadow,15,ink,true);
                    Text(x+201,y+i*24,332,23,gift+" · "+recipient,15,ink);
                    Text(x+546,y+i*24,231,23,state,15,faint);
                }
            }else{
                Text(x,y,800,27,"The windmill commission",20,ink,true);
                if(lore.Job==Commission.Mounted){
                    if(lore.CarPhoto)GUI.DrawTexture(new Rect(x,y+32,196,130),lore.CarPhoto,ScaleMode.ScaleToFit);
                    GUI.DrawTexture(new Rect(x+207,y+32,196,130),lore.SitePhoto,ScaleMode.ScaleToFit);
                    BookText(x+423,y+40,365,110,"Brookside racing special, with the commemorative badge on its front wing.\n\nGreen quadrifoglio, photographed where it grew in Poggio del Mulino.",16);
                }else{
                    BookText(x,y+34,416,84,lore.JobText,17);
                    BookText(x+445,y+34,365,110,"In 1923 Ugo Sivocci won the Targa Florio with a four-leaf clover painted on his car. The restorer wants a local leaf for a commemorative plate.",16);
                    Text(x,y+131,822,25,"Letter    ·    Cutting    ·    Press    ·    Trace    ·    Mount",16,faint,true);
                }
            }
        }
        void DrawSprig(float x,float y,int variety)
        {
            var leaf=variety==0?new Color(.29f,.52f,.38f):variety==1?new Color(.63f,.36f,.20f):new Color(.43f,.54f,.66f);
            InkLine(new(x,y+29),new(x+9,y),2,ink);
            foreach(float turn in new[]{-48f,66f,182f}){
                var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(turn,new(x+9,y));
                InkLine(new(x+9,y),new(x+6,y-13),7,leaf);InkLine(new(x+9,y),new(x+12,y-13),7,leaf);GUI.matrix=matrix;
            }
        }
        void InkLine(Vector2 a,Vector2 b,float thickness,Color color)
        {
            var matrix=GUI.matrix;GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);
            Fill(a.x,a.y-thickness*.5f,(b-a).magnitude,thickness,color);GUI.matrix=matrix;
        }
        void DrawClue(float x,float y,bool card)
        {
            Fill(x,y,410,118,new Color(.85f,.79f,.64f));
            Vector2 a=new(x+52,y+51),b=new(x+315,y+49);
            for(int i=0;i<13;i++){
                float t=i/12f;var mark=Vector2.Lerp(a,b,t)+Vector2.up*(17*Mathf.Sin(t*6)+(i%2)*4);
                InkLine(mark,mark+new Vector2(6,-3),3,faint);
            }
            if(card){
                for(int i=0;i<6;i++)Fill(x+21+i%3*14+(i/3)*4,y+31+i/3*9,13,8,faint);
                for(int i=0;i<5;i++)InkLine(new(x+323+i*6,y+61),new(x+320+i*6,y+24+i%2*7),4,track);
            }else{
                Fill(x+19,y+39,31,23,faint);InkLine(new(x+20,y+39),new(x+34,y+49),3,paper);
                InkLine(new(x+34,y+49),new(x+49,y+39),3,paper);
                Fill(x+313,y+25,39,24,paper);
                InkLine(new(x+313,y+25),new(x+332,y+40),2,faint);InkLine(new(x+332,y+40),new(x+352,y+25),2,faint);
            }
            BookText(x+12,y+78,388,35,card?"Behind the farmhouse, take the wooded path to the old well.":"Raise Enzo’s clover by the fallen mailbag. Look for bootprints.",15);
        }
    }
}
