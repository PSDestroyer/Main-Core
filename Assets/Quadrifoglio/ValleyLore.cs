using UnityEngine;
using Gift=Quadrifoglio.CloverField.Gift;

namespace Quadrifoglio
{
    internal enum LoreSite { None, Dew, Copper, Reflection, Moon, Guests, Piskie, Wall, Crack, Rest, Drawing, Postcard, Restorer, Press, Plate, Wing, WellSeal, FamilyPhoto, OldPostcard, WoodenRabbit, MortarLeft, MortarMiddle, MortarRight, Vintner }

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
        internal bool HasLens=>game.Story.FirstDelivery && !game.Post.Discovered;
        internal bool CanSeeSecrets=>Lens || (game.Story.FirstDelivery && game.Post.Discovered);
        internal Vector3 TrailStart=>game.PlayerPosition;
        internal Vector3 TrailEnd=>game.Post.PostwomanPosition;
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
        [SerializeField] VineyardDancer vintner;
        internal bool VintageRequested {get;private set;}
        internal bool VintageBottled=>Finds.Has(Discovery.DancingVintage);
        internal void Look(Collider hit)=>Aim=hit && vintner && hit.transform==vintner.transform?LoreSite.Vintner:props.Hit(hit);
        internal bool CanUseLens=>HasLens && FreeHands;
        internal void ToggleLens()
        {
            if(!CanUseLens)return;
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
            if(vintner && vintner.AdvanceTasting(dt)){
                Finds.Discover(Discovery.DancingVintage,vintner.transform.position);
                game.CoinChime();
                tell("Adriano’s vintage is complete. Grape-stamped CloverCoin added to your album.");
            }
            props.PoseInspection(dt);clock+=dt;AdvanceKeepsakes(dt);
            if(!FreeHands || Lens && !HasLens)PutAway();
            spinTime=Mathf.Max(0,spinTime-dt);
            var origin=spinTime>0?Finds.Origin(Finds.Album[spinning]):Vector3.zero;
            props.Present(this,clock,spinTime,origin);
        }
        internal void AfterPost()
        {
            if(Lens && game.Post.Discovered)PutAway();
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
                case Gift.Green:Job=Commission.Fresh;props.Speak("Set the green leaf in the screw press.");break;
                case Gift.Silver:supperDay=DayNumber+(Night?1:0);
                    tell("Return to the saucer at the next sunset to meet the Folletti.");break;
                case Gift.Violet:tell("Follow Nino’s lantern to the mulberry beneath the treehouse.");break;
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
            Bowled?"Return to the little bowl on a later morning.":game.Post.Discovered?"After dark, inspect the shifted supper dish at the big rabbit farm.":"After dark, inspect the big rabbit farm’s shifted supper dish through Grandpa’s clover.";
        internal string Prompt
        {
            get{
                if(!FreeHands)return null;
                if(Recipient() is Gift gift)return $"E · Give the {gift.ToString().ToLowerInvariant()} quadrifoglio to {CloverField.Recipients[(int)gift]}";
                switch(Aim){
                    case LoreSite.Vintner:
                        if(vintner.Tasting)return "Adriano is tasting the vintage";
                        if(VintageBottled)return null;
                        if(!VintageRequested)return "E · Meet the dancing vintner";
                        if(Holding(Gift.Ivory))return "E · Give Adriano the ivory quadrifoglio";
                        return "E · Ask where to find the ivory clover";
                    case LoreSite.FamilyPhoto:return "E · Turn over Enzo’s photograph";
                    case LoreSite.OldPostcard:return "E · Read the loose postcard";
                    case LoreSite.WoodenRabbit:return "E · Examine the wooden rabbit";
                    case LoreSite.Dew:return "E · Pocket a dew clover";
                    case LoreSite.Copper:return WindTurns?"E · Pick the copper-backed clover":"Watch the leaves turn in the wind";
                    case LoreSite.Reflection:return "E · Follow the reflection to the bank";
                    case LoreSite.Moon:return "E · Reach under the bank for moon clover";
                    case LoreSite.Guests:return SupperTonight?"E · Sit with the three Folletti":GiftReady?"E · Collect the guests’ morning gift":CanSeeSecrets && Night && !Bowled?"E · Leave the Folletti a saucer":null;
                    case LoreSite.Piskie:return Guiding?"E · Speak to Nino":"E · Examine Nino’s tiny shoes";
                    case LoreSite.Wall:return Stones<3?$"E · Return a fallen stone  ({Stones}/3)":null;
                    case LoreSite.Crack:return "E · Gather the copper clover in the crack";
                    case LoreSite.Rest:return Night?"E · Rest until morning":"E · Rest until sunset";
                    case LoreSite.Drawing:return Finds.Drawing?"Nino’s sketch is in your field notes":"E · Buy Nino’s drawing  ·  1 CloverCoin";
                    case LoreSite.Postcard:return Finds.Postcard?"The hollow postcard is in your field notes":"E · Buy the well postcard  ·  3 CloverCoins";
                    case LoreSite.Restorer:
                        if(Job==Commission.Mounted)return null;
                        return Job==Commission.AwaitingVisit?"E · Meet Lorenzo, the restorer":"E · Ask Lorenzo about the badge";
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
                case LoreSite.Vintner:
                    if(vintner.Tasting)return true;
                    if(!VintageRequested){
                        VintageRequested=true;vintner.Speak();
                        tell("Adriano Vite: Bring me the ivory quadrifoglio from Pascolo del Crinale for this vintage.");
                    }else if(game.Field.Give(Gift.Ivory)){
                        vintner.StartTasting(game.Field.Plant(Gift.Ivory));
                        tell("Watch Adriano add the ivory leaf to the vat.");
                    }else{
                        vintner.Speak();tell("Adriano Vite: Look for the ivory quadrifoglio in Pascolo del Crinale.");
                    }
                    return true;
                case LoreSite.FamilyPhoto:case LoreSite.OldPostcard:case LoreSite.WoodenRabbit:OpenKeepsake(Aim);return true;
                case LoreSite.Dew:Pick(Variety.Dew);break;
                case LoreSite.Copper:if(WindTurns)Pick(Variety.Copper);break;
                case LoreSite.Moon:Pick(Variety.Moon);break;
                case LoreSite.Reflection:SawReflection=true;tell("Four pale ripples point to a three-leaf stem under the flat stone.");break;
                case LoreSite.Guests:
                    if(SupperTonight){OpenKeepsake(Aim);return true;}
                    if(GiftReady){Finds.Collect(Variety.Dew);Finds.Discover(Discovery.SupperGuests,props.Place(Aim));game.CoinChime();tell("A dew clover and your first CloverCoin. Grandpa might recognise it.");}
                    else if(!Bowled && Night && CanSeeSecrets){bowlDay=DayNumber;tell("Return on a later morning for the guests’ gift. The saucer also has a place for a silver leaf.");}break;
                case LoreSite.Piskie:if(Guiding){tell(AtRoot?"Nino points beneath the root.":"Nino waits for you on the path to the treehouse.");break;}
                    Finds.Discover(Discovery.PiskieTrail,props.Place(Aim));tell("Nino sketches a violet clover on his shoe. A second, longer set of prints leads on.");break;
                case LoreSite.Wall:
                    Stones++;if(Stones==3){Finds.Discover(Discovery.WallKeeper,props.Place(Aim));tell("The last stone settles. A copper clover peeks out of the crack.");}break;
                case LoreSite.Crack:if(!crackPicked){crackPicked=true;Finds.Collect(Variety.Copper);tell("Copper clover tucked into the rare pocket.");}break;
                case LoreSite.Rest:clock=Night?(DayNumber+1)*Day+.12f*Day:(DayNumber+.74f)*Day;tell(TimeName+" on the farm.");break;
                case LoreSite.Drawing:Trade(false);break;
                case LoreSite.Postcard:Trade(true);break;
                case LoreSite.Restorer:
                    if(Job==Commission.AwaitingVisit){
                        Job=Commission.SeekSpecimen;props.Speak("Pick the green quadrifoglio by hand in Poggio del Mulino and bring it here for the racing badge.");
                    }else props.Speak(JobText);
                    break;
                case LoreSite.Press:if(Job==Commission.Fresh){Job=Commission.Pressed;tell("Trace the pressed leaf onto the white plate.");}break;
                case LoreSite.Plate:if(Job==Commission.Pressed){if(Reserved is Variety tint){Finds.UsePigment(tint);props.TintBadge(tint);Reserved=null;}
                        Job=Commission.Traced;tell("The outline is on the white plate. Fit it to the near front wing.");}break;
                case LoreSite.Wing:if(Job==Commission.Traced){Job=Commission.Mounted;props.MountAndPhotograph(game);}break;
                case LoreSite.WellSeal:
                    if(!Finds.Has(Discovery.WellSeal)){Finds.Discover(Discovery.WellSeal,props.Place(Aim));props.TakeWellSeal();game.CoinChime();tell("The well seal is yours. Its impression is in your field notes.");}break;
                default:
                    ToldGrandpa=true;game.SayGrandpa("Look for the matchbox fair under the mill after sunset.");break;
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
