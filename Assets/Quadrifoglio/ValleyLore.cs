using UnityEngine;
using Gift=Quadrifoglio.CloverField.Gift;

namespace Quadrifoglio
{
    internal enum LoreSite { None, Dew, Copper, Reflection, Moon, Guests, Piskie, Wall, Crack, Rest, Drawing, Postcard, Restorer, Press, Plate, Wing, WellSeal, FamilyPhoto, OldPostcard, WoodenRabbit, MortarLeft, MortarMiddle, MortarRight }

    [System.Serializable]
    internal sealed partial class ValleyLore
    {
        ValleyLore(){}

        [SerializeField] FieldSession game;
        [SerializeField] Farmyard yard;
        [SerializeField] LoreProps props;
        System.Action<string> tell;
        internal readonly FieldFinds Finds=new();
        internal LoreSite Aim {get;private set;}
        internal Commission Job {get;private set;}
        internal bool Lens {get;private set;}
        internal bool ToldGrandpa {get;private set;}
        internal bool SawReflection {get;private set;}
        internal int Stones {get;private set;}
        internal bool HasLens=>game.Story.FirstDelivery;
        internal string Dialogue=>props.RestorerLine;
        internal Texture CarPhoto=>props.CarPhoto;
        internal Texture SitePhoto=>props.SitePhoto;
        int bowlDay=-1;
        readonly int[] lastPicked={-1,-1,-1};
        bool crackPicked;
        float clock=36,spinTime;
        int spinning;
        const float Day=240f;
        internal int DayNumber=>Mathf.FloorToInt(clock/Day);
        float Phase=>Mathf.Repeat(clock,Day)/Day;
        internal float Nightfall=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(.56f,.71f,Phase))*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.94f,1,Phase)));
        internal bool Morning=>Phase<.32f;
        internal bool Night=>Phase>=.64f;
        internal string TimeName=>Morning?"Morning":Night?"After sunset":"Afternoon";
        internal bool AtBuyer=>game.Story.MetGrandpa && (game.FarmerDistance<2.6f || game.BesideDish) && !game.Power.Mounted;
        bool FreeHands=>!game.Power.Mounted && !game.PushingCart && !game.Power.Powered;
        internal bool Bowled=>bowlDay>=0;
        internal bool GiftReady=>Bowled && DayNumber>bowlDay && Morning && !Finds.Has(Discovery.SupperGuests);
        internal bool MarketOpen=>ToldGrandpa && Night;
        internal bool PiskieAwake=>!Finds.Has(Discovery.PiskieTrail) || Holding(Gift.Violet);
        internal bool WindTurns=>Mathf.Sin(clock*1.8f)>.12f;
        internal bool Growing(Variety v)=>lastPicked[(int)v]!=DayNumber;
        internal ValleyLore(FieldSession session,Farmyard farm,Camera eye,System.Action<string> notify)
        {
            game=session;yard=farm;tell=notify;
            props=new LoreProps(farm,eye);
            props.Present(this,clock,0,Vector3.zero);
        }
        internal void Bind(System.Action<string> message){tell=message;}
        internal void Look(Collider hit)=>Aim=props.Hit(hit);
        internal void ToggleLens()
        {
            if(!HasLens || !FreeHands)return;
            Lens=!Lens;spinTime=0;
        }
        internal void PutAway(){Lens=false;spinTime=0;props.HideHands();}
        internal void Spin(int i)
        {
            if(!FreeHands || !Finds.Has(Discovery.SupperGuests) || Finds.Album.Count==0)return;
            spinning=Mathf.Clamp(i,0,Finds.Album.Count-1);Lens=false;spinTime=3.5f;
            var coin=Finds.Album[spinning];
            tell("The bright leaf points back to "+FieldFinds.CoinNames[(int)coin]+".");
        }
        internal void Tick(float dt)
        {
            props.PoseInspection(dt);clock+=dt;AdvanceKeepsakes(dt);
            if(!FreeHands)PutAway();
            spinTime=Mathf.Max(0,spinTime-dt);
            var origin=spinTime>0?Finds.Origin(Finds.Album[spinning]):Vector3.zero;
            props.Present(this,clock,spinTime,origin);
        }
        internal void AfterPost()
        {
            if(game.Post.LetterPosted && Job==Commission.SealedLetter)Job=Commission.AwaitingVisit;
        }
        internal void RecordGreen(Transform plant)
        {
            // Include the real plant and its surroundings in the location print.
            plant.gameObject.SetActive(true);
            try { props.TakeSitePhoto(plant.position); }
            finally { plant.gameObject.SetActive(false); }
        }
        internal bool Holding(Gift gift)=>game.Field.Carrying(gift);
        Gift? Recipient(){
            if(!FreeHands)return null;
            if(Aim==LoreSite.Restorer && Job>=Commission.AwaitingVisit && Job<=Commission.SeekSpecimen && Holding(Gift.Green))return Gift.Green;
            if(Aim==LoreSite.Guests && Bowled && Holding(Gift.Silver))return Gift.Silver;
            if(Aim==LoreSite.Piskie && Holding(Gift.Violet))return Gift.Violet;
            if(Aim==LoreSite.Wall && Stones==3 && Lens && Holding(Gift.Ivory))return Gift.Ivory;
            if(game.Post.Aim==PostRoute.Stop.Ada && game.Post.Discovered && Holding(Gift.Blue))return Gift.Blue;
            if(Aim==LoreSite.None && game.AtGrandpa && game.Story.MetGrandpa && Holding(Gift.Red))return Gift.Red;
            return null;
        }
        void HandOver(Gift gift){
            if(!game.Field.Give(gift))return;
            props.DisplayGift(gift);
            if(gift!=Gift.Red)game.PaperRustle();
            switch(gift){
                case Gift.Red:game.StartConversation(StoryFilm.FamilyPhoto);break;
                case Gift.Blue:game.Post.AcceptBlue();break;
                case Gift.Green:Job=Commission.Fresh;props.Speak("That green leaf is just the shape I need. Set it in the screw press.");break;
                case Gift.Silver:supperDay=DayNumber+(Night?1:0);
                    tell("Three tiny seats appear. Come back to the saucer at the next sunset.");break;
                case Gift.Violet:tell("Nino slips the leaf into his shoe. “Come on! Under your old treehouse. I kept something for you.”");break;
                case Gift.Ivory:tell("Pietro holds up the ivory leaf. “Your wall too, now. Pick a patch of wet mortar and press it in.”");break;
            }
        }
        internal string JobText=>Job switch{
            Commission.SealedLetter=>game.Post.Discovered?"Ada carries a sealed envelope addressed to the workshop by the windmill.":"A letter for the mill workshop has yet to arrive.",
            Commission.AwaitingVisit=>"Speak to Lorenzo beside the racing car at the mill.",
            Commission.SeekSpecimen=>"Pick the green quadrifoglio in Poggio del Mulino by hand and bring it to the restorer.",
            Commission.Fresh=>"Lay the cutting in the screw press at the mill workshop.",
            Commission.Pressed=>"Trace the pressed outline onto the white plate beside the press.",
            Commission.Traced=>"Fit the finished badge to the front wing of the car.",
            _=>"The badge is fitted. Both photographs are in your field notes."};
        internal string GuestsText=>Finds.Has(Discovery.SupperGuests)?ToldGrandpa?"The fair trades under the mill after sunset.":"Show the first CloverCoin to Grandpa at his counter.":
            Bowled?"Return to the little bowl on a later morning.":"After dark, inspect the big rabbit farm’s shifted supper dish through Grandpa’s clover.";
        internal string Prompt
        {
            get{
                if(!FreeHands)return null;
                if(Recipient() is Gift gift)return $"E · Give the {gift.ToString().ToLowerInvariant()} quadrifoglio to {CloverField.Recipients[(int)gift]}";
                switch(Aim){
                    case LoreSite.FamilyPhoto:return "E · Turn over Enzo’s photograph";
                    case LoreSite.OldPostcard:return "E · Read the loose postcard";
                    case LoreSite.WoodenRabbit:return "E · Examine the wooden rabbit";
                    case >=LoreSite.MortarLeft and <=LoreSite.MortarRight:return Imprint<0?"E · Press the ivory leaf here":"E · Examine your imprint";
                    case LoreSite.Dew:return "E · Pocket a dew clover";
                    case LoreSite.Copper:return WindTurns?"E · Pick the copper-backed clover":"Watch the leaves turn in the wind";
                    case LoreSite.Reflection:return "E · Follow the reflection to the bank";
                    case LoreSite.Moon:return "E · Reach under the bank for moon clover";
                    case LoreSite.Guests:return SupperTonight?"E · Sit with the three Folletti":GiftReady?"E · Collect the guests’ morning gift":Lens && Night && !Bowled?"E · Leave the Folletti a saucer":null;
                    case LoreSite.Piskie:return Guiding?"E · Speak to Nino":"E · Examine Nino’s tiny shoes";
                    case LoreSite.Wall:return Stones<3?$"E · Return a fallen stone  ({Stones}/3)":null;
                    case LoreSite.Crack:return "E · Gather the wall keeper’s copper clover";
                    case LoreSite.Rest:return Night?"E · Rest until morning":"E · Rest until sunset";
                    case LoreSite.Drawing:return Finds.Drawing?"Nino’s sketch is in your field notes":"E · Buy Nino’s drawing  ·  1 CloverCoin";
                    case LoreSite.Postcard:return Finds.Postcard?"The hollow postcard is in your field notes":"E · Buy the well postcard  ·  3 CloverCoins";
                    case LoreSite.Restorer:return Job==Commission.AwaitingVisit?"E · Meet Lorenzo, the restorer":"E · Speak with Lorenzo";
                    case LoreSite.Press:return Job==Commission.Fresh?"E · Press the green cutting":null;
                    case LoreSite.Plate:return Job==Commission.Pressed?"E · Transfer the contour onto the white plate":null;
                    case LoreSite.Wing:return Job==Commission.Traced?"E · Mount the badge on the front wing":null;
                    case LoreSite.WellSeal:return Finds.Has(Discovery.WellSeal)?"The empty seal socket":"E · Take the brass clover seal";
                }
                if(game.FarmerDistance<2.35f && game.Story.MetGrandpa && Finds.Has(Discovery.SupperGuests) && !ToldGrandpa)
                    return "E · Show Grandpa the four-leaf coin";
                return null;
            }
        }
        internal bool Use()
        {
            if(Recipient() is Gift gift){HandOver(gift);return true;}
            if(Prompt==null)return false;
            switch(Aim){
                case LoreSite.FamilyPhoto:case LoreSite.OldPostcard:case LoreSite.WoodenRabbit:OpenKeepsake(Aim);return true;
                case >=LoreSite.MortarLeft and <=LoreSite.MortarRight:
                    if(Imprint<0){Imprint=Aim-LoreSite.MortarLeft;StampAge=0;game.PaperRustle();tell("Pietro peels the leaf away. Four little hollows in the lime.");}
                    else tell("Your four-leaf imprint in Pietro’s mill wall.");
                    break;
                case LoreSite.Dew:Pick(Variety.Dew);break;
                case LoreSite.Copper:if(WindTurns)Pick(Variety.Copper);break;
                case LoreSite.Moon:Pick(Variety.Moon);break;
                case LoreSite.Reflection:SawReflection=true;tell("Four pale ripples point to a three-leaf stem under the flat stone.");break;
                case LoreSite.Guests:
                    if(SupperTonight){OpenKeepsake(Aim);return true;}
                    if(GiftReady){Finds.Collect(Variety.Dew);Finds.Discover(Discovery.SupperGuests,props.Place(Aim));game.CoinChime();tell("A dew clover and your first CloverCoin. Grandpa might recognise it.");}
                    else if(!Bowled && Night && Lens){bowlDay=DayNumber;tell("A saucer of their own. There’s a space for a silver leaf at its rim. Come back in the morning.");}break;
                case LoreSite.Piskie:if(Guiding){tell(AtRoot?"Nino points beneath the root.":"Nino waits for you on the path to the treehouse.");break;}
                    Finds.Discover(Discovery.PiskieTrail,props.Place(Aim));tell("Nino sketches a violet clover on his shoe. A second, longer set of prints leads on.");break;
                case LoreSite.Wall:
                    Stones++;if(Stones==3){Finds.Discover(Discovery.WallKeeper,props.Place(Aim));tell("Pietro shows you a copper leaf. An ivory four-leaf would fit the empty niche.");}break;
                case LoreSite.Crack:if(!crackPicked){crackPicked=true;Finds.Collect(Variety.Copper);tell("Copper clover tucked into the rare pocket.");}break;
                case LoreSite.Rest:clock=Night?(DayNumber+1)*Day+.12f*Day:(DayNumber+.74f)*Day;tell(TimeName+" on the farm.");break;
                case LoreSite.Drawing:Trade(false);break;
                case LoreSite.Postcard:Trade(true);break;
                case LoreSite.Restorer:
                    if(Job==Commission.AwaitingVisit){
                        Job=Commission.SeekSpecimen;props.Speak("Ada said you might help. Look for the green quadrifoglio in Poggio del Mulino. Its outline would fit my car perfectly.");
                    }else props.Speak(JobText);
                    break;
                case LoreSite.Press:if(Job==Commission.Fresh){Job=Commission.Pressed;tell("The press opens on four paper-thin leaves.");}break;
                case LoreSite.Plate:if(Job==Commission.Pressed){if(Reserved is Variety tint){Finds.UsePigment(tint);props.TintBadge(tint);Reserved=null;}
                        Job=Commission.Traced;tell("The outline is on the white plate. Fit it to the near front wing.");}break;
                case LoreSite.Wing:if(Job==Commission.Traced){Job=Commission.Mounted;props.MountAndPhotograph(game);tell("The badge slides onto the wing. The restorer raises his camera.");}break;
                case LoreSite.WellSeal:
                    if(!Finds.Has(Discovery.WellSeal)){Finds.Discover(Discovery.WellSeal,props.Place(Aim));props.TakeWellSeal();game.CoinChime();tell("The well seal is yours. Its impression is in your field notes.");}break;
                default:
                    ToldGrandpa=true;game.SayGrandpa("A four-leaf penny! Try under the mill after sunset. Look low.");break;
            }
            props.Present(this,clock,0,Vector3.zero);
            if(!props.Visible(Aim))Aim=LoreSite.None;
            return true;
        }
        void Pick(Variety v)
        {
            if(!Growing(v))return;
            props.Inspect(v);lastPicked[(int)v]=DayNumber;Finds.Collect(v);game.SpecimenPluck();
            tell(FieldFinds.Names[(int)v]+" tucked into your basket’s rare pocket.");
        }
        void Trade(bool card)
        {
            if(Finds.Buy(card)){game.CoinChime();tell(card?"Radura del Pozzo postcard filed. Read it in Field notes.":"Nino’s sketch filed. Read it in Field notes.");}
            else tell("CloverCoins come from encounters and pressed pages.");
        }
        internal bool CrackReady=>Stones==3 && !crackPicked;
        internal Variety? Reserved {get;private set;}
        internal int Available(Variety v)=>Finds.Count(v)-(Reserved==v?1:0);
        internal void Reserve(Variety v)
        {
            if(Job>=Commission.Traced || Finds.Count(v)==0)return;
            Reserved=Reserved==v?null:v;
        }
        internal void SellRare(Variety v){if(AtBuyer && Available(v)>0 && Finds.Sell(v,game.Ledger))game.RarePayment(FieldFinds.Values[(int)v]);}
        internal void PressRare(Variety v){if(Available(v)>0 && Finds.Press(v,game.PlayerPosition)){game.PaperRustle();tell("Pressed into the journal. A new discovery is recorded.");}}
        internal void Dispose(){Shader.SetGlobalFloat(LoreProps.FarmNightfall,0);props.Dispose();}
    }
}
