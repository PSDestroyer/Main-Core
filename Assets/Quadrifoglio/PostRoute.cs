using UnityEngine;

namespace Quadrifoglio
{
    // A new route book belongs to each new field, just like the basket and story.
    [System.Serializable]
    public sealed class PostRoute
    {
        PostRoute(){}

        public enum Stop { None, Ada, Mailbag, Mailbox, Cache, Rabbit, Mulberry, Apple, Sails, Sun }
        public static readonly string[] PinNames={"Rabbit","Mulberry","Apple","Mill sails","Setting sun"};
        public static readonly string[] PinHints={"Beside the rabbit pen","Under the mulberry trees","At the orchard packing bench","Beside the mill bank","Among the meadow hay bales"};
        static readonly string[] Titles={"Mailbag stowaway","The fallen mailbag","One last letter"};
        readonly bool[] album=new bool[PinNames.Length];
        HarvestLedger ledger;
        [SerializeField] PostRouteProps props;
        [SerializeField] AudioSource voice;
        [SerializeField] AudioClip paper,coins;
        public Stop Aim {get;private set;}
        public bool Discovered {get;private set;}
        public int JobsDone {get;private set;}
        public int Pins {get;private set;}
        public bool Accepted {get;private set;}
        public bool CacheFound {get;private set;}
        bool errandDone;
        public bool HasMillLetter=>JobsDone==2 && Accepted && !errandDone;
        public bool LetterPosted=>JobsDone==3 || JobsDone==2 && errandDone;
        const float LineSeconds=7f;
        float lineStart;
        string line;
        public string Line=>Time.time-lineStart<LineSeconds?line:null;
        public bool OwnsPin(int i)=>album[i];
        public bool Tracking {get;private set;}
        public void ToggleTracking()=>Tracking=Discovered && JobsDone<3 && !Tracking;
        public Stop Destination=>!Accepted || errandDone || JobsDone==0 && ledger.Stems>=6 ? Stop.Ada :
            JobsDone switch{0=>Stop.None,1=>Stop.Mailbag,_=>Stop.Mailbox};
        public Vector3 DestinationPosition=>props.Position(Destination);
        public string DestinationName=>Destination switch{Stop.Ada=>"Ada's desk",Stop.Mailbag=>"Grove mailbag",Stop.Mailbox=>"Mill mailbox",_=>"Prato dei Conigli"};
        public string Title=>JobsDone==3?"The route is open":Titles[JobsDone];
        public string Task
        {
            get
            {
                if(JobsDone==3)return "All three errands complete. Ada has a tip about the old packing bench.";
                if(!Accepted)return JobsDone==0?"Find the old post desk.":"Visit Ada for her next errand.";
                if(errandDone)return "Return to Ada at her desk for your reward.";
                return JobsDone switch{
                    0=>$"Bring six ordinary clovers to Ada in your basket ({Mathf.Min(6,ledger.Stems)}/6).",
                    1=>"Set the fallen mailbag upright at the entrance to Gelseto.",
                    _=>"Cross the wooden footbridge and post Lorenzo’s letter in the red mailbox by the windmill."};
            }
        }
        public string Reward=>JobsDone switch{0=>"Basket pocket  ·  +4 capacity",1=>"Postage refund  ·  $0.20",2=>"Delivery fee  ·  $0.35",_=>"Basket pocket fitted  ·  $0.55 earned"};
        public string Prompt=>Aim switch{
            Stop.Ada when !Discovered=>"E · Greet the stranger",
            Stop.Ada=>JobsDone==3?"E · Chat with Ada":Accepted && (errandDone || JobsDone==0 && ledger.Stems>=6)?"E · Finish Ada's errand":"E · Talk to Ada",
            Stop.Mailbag when JobsDone==1 && Accepted && !errandDone=>"E · Set the mailbag upright",
            Stop.Mailbox when HasMillLetter=>"E · Post Ada's letter",
            Stop.Cache when !CacheFound=>"E · Lift the loose brick",
            >=Stop.Rabbit and <=Stop.Sun=>"E · Take the "+PinNames[(int)Aim-(int)Stop.Rabbit]+" pin",
            _=>null};
        public PostRoute(Farmyard yard,HarvestLedger ledger,AudioClip paper,AudioClip coins)
        {
            this.ledger=ledger;this.paper=paper;this.coins=coins;
            props=new PostRouteProps(yard);
            voice=props.Root.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;voice.volume=.55f;
        }
        internal void Bind(HarvestLedger inventory)=>ledger=inventory;
        public void AimAt(Collider hit)=>Aim=props.Hit(hit);
        void Say(string message,AudioClip clip)
        {
            props.AdaMouth.Stop();
            line=message;lineStart=Time.time;
            if(clip)voice.PlayOneShot(clip);
        }
        public bool Interact()
        {
            if(Prompt==null)return false;
            if(Aim==Stop.Ada){Discovered=true;Talk();return true;}
            if(Aim==Stop.Mailbag || Aim==Stop.Mailbox){
                errandDone=true;
                if(Aim==Stop.Mailbag){props.LiftMailbag();Say("The letters are dry and the bag is upright. Let Ada know.",paper);}
                else {props.PostLetter();Say("The flag goes up. The restorer by the racing car waves you over.",paper);}
                return true;
            }
            if(Aim==Stop.Cache){
                CacheFound=true;ledger.Credit(27);props.OpenCache();
                Say("A scratched message: “Emergency carrot fund.” You found $0.27.",coins);
                return true;
            }
            int pin=(int)Aim-(int)Stop.Rabbit;
            if(album[pin])return false;
            album[pin]=true;Pins++;props.TakePin(pin);
            if(Pins==album.Length){
                ledger.CompletePinSet();
                Say("All five post-route pins! Your reward is an extra 25 cm of picking reach.",coins);
            }else Say($"{PinNames[pin]} pin collected   ·   {Pins}/5   ·   View the pin album in Tab.",paper);
            return true;
        }
        internal void PresentSpeech(bool inField)
        {
            if(inField)props.AdaMouth.Present(Time.time-lineStart);
            else props.AdaMouth.Rest();
            props.AdaFace.Present(Time.time,Time.deltaTime,inField && (Aim==Stop.Ada || props.AdaMouth.Delivering));
        }

        internal void AcceptBlue()=>AdaSays("Just right for my route book. Oh! That loose card is in Lucia’s handwriting. Why don’t you keep it?",paper);

        void AdaSays(string words,AudioClip cue)
        {
            Say("Ada Bellini: "+words,cue);
            props.AdaMouth.BeginLine(words,LineSeconds);
        }

        void Talk()
        {
            if(JobsDone==3){AdaSays("The orchard packers never trusted banks. Try the loose brick under their bench.",paper);return;}
            if(!Accepted){
                Accepted=true;
                AdaSays(JobsDone switch{
                    0=>"Hear that chewing? A kit's asleep in my mailbag. Bring six clovers to coax him out. I'll sew a pocket onto your basket.",
                    1=>"My spare mailbag tipped over at Gelseto. Could you set it upright? Twenty cents for the trouble. I’m also looking for a blue leaf for my route book.",
                    _=>"This one’s for Lorenzo. Take the wooden footbridge over the brook. His red mailbox is just beyond it, beneath the sails."},paper);
                return;
            }
            if(JobsDone==0){
                if(!ledger.TradeForPocket()){AdaSays("Six stems from your basket should tempt him. Listen, he's eating the envelopes again.",paper);return;}
                props.FreeRabbit();
                AdaSays("Out you come, little stamp thief. There's your new pocket. Four more stems will fit.",coins);
            }
            else{
                if(!errandDone){AdaSays(Task,paper);return;}
                int cents=JobsDone==1?20:35;ledger.Credit(cents);
                AdaSays(JobsDone==1?"The post cart can find the turn again. Here's your $0.20.":
                    "Here's $0.35. Between us, the orchard packers used to hide their change under the packing bench.",coins);
            }
            Accepted=false;errandDone=false;JobsDone++;if(JobsDone==3)Tracking=false;
        }
    }
}
