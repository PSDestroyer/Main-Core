using UnityEngine;

namespace Quadrifoglio
{
    public enum StoryFilm { None, Homecoming, Grandpa, Supper, Housewarming, FamilyPhoto }

    [System.Serializable]
    public sealed class PromiseStory
    {
        PromiseStory(){}

        const float Lens = 46f;
        [SerializeField] FieldSession game;
        [SerializeField] PromiseSet set;
        public PromiseSet FarmProps => set;
        [SerializeField] Farmyard yard;
        [SerializeField] Camera eyes;
        [SerializeField] Transform player;
        [SerializeField] AudioSource foley;
        [SerializeField] AudioClip tin, paper, bucket;
        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedFov, elapsed;
        int shot;
        EnzoPhotoGesture photoGesture;
        public StoryFilm Film { get; private set; }
        public bool MetGrandpa { get; private set; }
        public bool FirstDelivery { get; private set; }
        public bool HasKeepsake { get; private set; }
        public bool FullBasketHint { get; private set; }
        public bool Done { get; private set; }
        public bool AtBench => Vector3.Distance(player.position + Vector3.up*.8f,set.Card.position)<2.25f
                            && player.position.y > set.House.y-.2f;

        public string Objective => !MetGrandpa ? "Talk to Grandpa at the field counter." :
            Done ? "A promise kept. Explore the farm." : HasKeepsake ? "Finish the card in the treehouse." :
            !FirstDelivery ? (game.Ledger.Stems > 0 ? "Feed the rabbit beside Grandpa’s counter." : "Pick a clover for the rabbits.") :
            "Find the golden quadrifoglio for Lucia.";

        public string Location => HasKeepsake && MetGrandpa
            ? $"Treehouse   ·   {Vector3.Distance(player.position,set.Spawn):0} m"
            : !MetGrandpa ? $"Grandpa   ·   {game.FarmerDistance:0} m" : $"Feeding dish   ·   {Vector3.Distance(player.position,yard.NearestDish(player.position).position):0} m";

        // Shot durations also give subtitles a minimum uninterrupted reading time at normal speed.
        readonly struct Line
        {
            public readonly string Speaker, Words;
            public readonly float Duration;
            public Line(string speaker,string words,float duration) { Speaker=speaker; Words=words; Duration=duration; }
            public Line(float duration):this("","",duration){}
        }
        static readonly Line[] Opening = {
            new("The mulberry treehouse", "My sister Lucia gets the keys to her first home tomorrow. I came back to finish her present.", 5.5f),
            new(1.4f),
            new("My handwriting, age eight", "“I owe you one lucky clover.”", 3.2f),
            new(1.3f)
        };
        static readonly Line[] Lesson = {
            new("Nonno Enzo", "A gold quadrifoglio for Lucia’s card.", 3),
            new("Nonno Enzo", "Bring me a red one if you find it in Prato dei Conigli.", 4),
            new("Nonno Enzo", "Follow the stem to see if all four leaves grow together.", 4),
            new("Nonno Enzo", "Pick the clover on my counter. Look at the dish and press {Interact} to feed the rabbit.", 5.4f)
        };
        static readonly Line[] Supper = {
            new(1.65f),
            new(1.4f),
            new("Nonno Enzo", "Look at the rake in the red equipment barn and press {Interact} to buy it.", 4.8f),
            new("Nonno Enzo", "Raise my clover with {Sight} wherever you are. Ada’s bootprints will lead you to her.", 5.6f)
        };
        static readonly Line[] Ending = {
            new(2.2f),
            new(1.25f),
            new(1.6f),
            new(1.1f),
            new("In Lucia's handwriting", "“Debt settled.”", 4)
        };
        static readonly Line[] Photograph = {
            new("Nonno Enzo", "Turn over the photograph on my counter. Lucia left a note on the back.", 4.8f)
        };
        Line[] Lines => Film switch { StoryFilm.Homecoming=>Opening, StoryFilm.Grandpa=>Lesson, StoryFilm.Supper=>Supper, StoryFilm.FamilyPhoto=>Photograph, _=>Ending };
        public bool AutoAdvance {get;set;}=true;
        public string Speaker => WaitingForCard?"Back in the treehouse":Lines[shot].Speaker;
        public bool WaitingForCard=>Film==StoryFilm.Housewarming && shot==0 && !game.Field.Delivered(CloverField.Gift.Gold);
        public string Caption => WaitingForCard?"Press {Harvest} to place the golden clover in Lucia’s card.":
            Film==StoryFilm.Supper && shot==Supper.Length-1 && game.Post.Discovered
                ?"I hear you’ve met Ada. She always has a letter or two tucked away for someone."
                :Lines[shot].Words;
        public Vector3 Spawn => set.Spawn;

        public PromiseStory(FieldSession game,Farmyard yard,Camera camera,Transform player,
                            Texture2D drawing,Texture2D signed,AudioClip tin,AudioClip paper,AudioClip bucket)
        {
            this.game=game; this.yard=yard; eyes=camera; this.player=player;
            this.tin=tin; this.paper=paper; this.bucket=bucket;
            set=new PromiseSet(yard,drawing,signed);
            foley=game.gameObject.AddComponent<AudioSource>();
            foley.playOnAwake=false; foley.volume=.5f;
        }

        public void Begin(StoryFilm film)
        {
            if (Film!=StoryFilm.None || Done && film is not (StoryFilm.Supper or StoryFilm.FamilyPhoto)) return;
            Film=film; shot=0;
            savedPosition=eyes.transform.localPosition;
            savedRotation=eyes.transform.localRotation;
            savedFov=eyes.fieldOfView;
            game.SetView(FieldSession.View.Film);
            if(film==StoryFilm.FamilyPhoto)photoGesture=new EnzoPhotoGesture(yard.Grandpa,set.Arm,game.Lore.FamilyPhotograph);
            EnterShot();
        }

        void EnterShot()
        {
            elapsed=0f;
            if(Film is StoryFilm.Grandpa or StoryFilm.Supper or StoryFilm.FamilyPhoto)
            {
                if (Caption.Length>0) yard.GrandpaMouth.BeginLine(Caption,Lines[shot].Duration);
                else yard.GrandpaMouth.Stop();
            }
            if (Film==StoryFilm.Homecoming && shot==1) Sound(tin);
            if (Film==StoryFilm.Grandpa && shot==0) Sound(paper);
            if (Film==StoryFilm.Supper && shot==1) Sound(bucket);
            if (Film==StoryFilm.Housewarming && shot==1) Sound(paper);
            Pose(0);
        }

        void Sound(AudioClip clip) { if (clip) foley.PlayOneShot(clip); }

        public void Tick(float dt,bool next,bool skip,bool place=false)
        {
            if (Film==StoryFilm.None) return;
            if(WaitingForCard){
                CardShot(0);
                set.Pressed.gameObject.SetActive(true);
                set.Pressed.localPosition=new(.16f,.04f,-.09f);
                set.PlacingHand.position=set.Pressed.position;set.PlacingHand.gameObject.SetActive(true);
                if(!place || !game.Field.Give(CloverField.Gift.Gold))return;
                Sound(paper);
                elapsed=0;skip=next=false;
            }
            float previous=elapsed;
            elapsed+=dt;
            if(Film==StoryFilm.FamilyPhoto && previous<1.05f && elapsed>=1.05f)Sound(paper);
            float duration=Film==StoryFilm.Housewarming && shot==1 && HasWellSeal ? 4.1f : Lines[shot].Duration;
            float t=Mathf.Clamp01(elapsed/duration);
            Pose(t);
            yard.GrandpaMouth.Present(elapsed);
            if (skip) { if(Film==StoryFilm.Supper) game.Sale.Finish(); Finish(); return; }
            if (!((AutoAdvance || Caption.Length==0) && t>=1) && !(next && elapsed>.15f)) return;
            if (Film==StoryFilm.Supper && shot==0) game.Sale.Finish();
            Pose(1);
            if (shot+1==Lines.Length) Finish();
            else { shot++; EnterShot(); }
        }

        void Finish()
        {
            StoryFilm finished=Film;
            Film=StoryFilm.None;
            yard.GrandpaMouth.Stop();
            foley.Stop();
            switch(finished)
            {
                case StoryFilm.FamilyPhoto:
                    photoGesture.Finish();photoGesture=null;
                    break;
                case StoryFilm.Homecoming:
                    set.Lid.localRotation=Quaternion.Euler(-101,0,0);
                    set.Bucket.localRotation=Quaternion.identity;
                    set.Rabbit.localRotation=Quaternion.identity;
                    break;
                case StoryFilm.Grandpa:
                    MetGrandpa=true;
                    set.ShownCard.gameObject.SetActive(false);
                    set.LessonStem.gameObject.SetActive(false);
                    set.Basket.position=new Vector3(.24f,1.06f,8.49f);
                    break;
                case StoryFilm.Supper:
                    FirstDelivery=true;
                    set.Hay.gameObject.SetActive(true);
                    set.Hay.localPosition=Vector3.up*.255f;
                    set.Rabbit.position=RabbitLanding;
                    set.Rabbit.localRotation=Quaternion.identity;
                    set.Bucket.localRotation=Quaternion.identity;
                    break;
                case StoryFilm.Housewarming:
                    // Skipping lands on the same signed card as watching the whole sequence.
                    PoseEnvelope(1);
                    set.PlacingHand.gameObject.SetActive(false);
                    set.Pressed.gameObject.SetActive(false);set.Cover.gameObject.SetActive(true);set.Cover.localRotation=Quaternion.identity;
                    set.Apartment.SetActive(true);
                    EpilogueShot(4,1);
                    Done=true; game.SetView(FieldSession.View.Found); return;
            }
            yard.Grandpa.localRotation=Quaternion.identity;
            set.Arm.localRotation=Quaternion.identity;
            eyes.transform.localPosition=savedPosition;
            eyes.transform.localRotation=savedRotation;
            eyes.fieldOfView=savedFov;
            game.SetView(FieldSession.View.Field);
        }

        internal void ReleasePhotoMesh()=>photoGesture?.ReleaseMesh();

        public void ReturnToFarm()
        {
            if(!Done)return;
            set.Apartment.SetActive(false);
            eyes.transform.localPosition=savedPosition;eyes.transform.localRotation=savedRotation;eyes.fieldOfView=savedFov;
            game.SetView(FieldSession.View.Field);
        }

        public void KeepClover() => HasKeepsake=true;
        public bool TeachFullBasket()
        {
            if (FullBasketHint || game.Ledger.Stems<game.Ledger.Capacity) return false;
            FullBasketHint=true;
            return true;
        }

        void CameraAt(Vector3 position,Vector3 focus,float fov=Lens)
        {
            eyes.transform.SetPositionAndRotation(position,Quaternion.LookRotation(focus-position,Vector3.up));
            eyes.fieldOfView=fov;
        }

        Vector3 RabbitLanding => set.MangerPosition + new Vector3(.03f,0,.92f);

        void Pose(float progress)
        {
            float t=Mathf.SmoothStep(0,1,progress);
            Vector3 h=set.House;
            if (Film==StoryFilm.Homecoming)
            {
                if (shot==0) CameraAt(h+new Vector3(-.46f+t*.30f,1.63f,.13f+t*.3f),yard.Counter+Vector3.up,56);
                if (shot==1)
                {
                    set.Lid.localRotation=Quaternion.Euler(-101*t,0,0);
                    CameraAt(h+new Vector3(.70f-.16f*t,1.75f,-.05f-.14f*t),set.Card.position);
                }
                if (shot==2) CardShot(t);
                if (shot==3)
                {
                    set.Rabbit.localRotation=Quaternion.Euler(0,14*Mathf.Sin(t*6),0);
                    set.Bucket.localRotation=Quaternion.Euler(0,0,3*Mathf.Sin(t*9));
                    CameraAt(set.PailPosition+new Vector3(.77f-.14f*t,1.18f,-1.68f),set.PailPosition+new Vector3(.25f,.40f,-.05f),44);
                }
            }
            else if (Film==StoryFilm.Grandpa)
            {
                set.ShownCard.gameObject.SetActive(shot==0);
                yard.Grandpa.localRotation=Quaternion.Euler(-5*Mathf.Sin(t*Mathf.PI),0,0);
                if (shot==0) CameraAt(new(.40f,1.75f,7.47f),new(.80f,1.70f,9.09f));
                if (shot==1) CameraAt(new(1.05f+.12f*t,1.81f,7.88f),new(1,1.87f,9.55f),39);
                if (shot==2)
                {
                    yard.Grandpa.localRotation=Quaternion.Euler(-18*t,0,0);
                    set.Arm.localRotation=Quaternion.Euler(46*t,0,0);
                    float lift=Mathf.SmoothStep(0,1,(t-.38f)/.55f);
                    set.PracticeStem.localRotation=Quaternion.Euler(0,0,17*Mathf.Sin(Mathf.PI*t));
                    set.LessonStem.position=new(1.42f+.16f*t,1.055f+.28f*lift,8.70f+.10f*lift);
                    CameraAt(new(1.38f+.06f*t,1.53f,8.05f),new(1.42f,1.19f,8.72f),38);
                }
                if (shot==3)
                {
                    set.Arm.localRotation=Quaternion.Euler(29*Mathf.Sin(t*Mathf.PI),0,0);
                    set.Basket.position=new(.24f,1.06f,8.75f-.26f*t);
                    CameraAt(new(.12f,1.58f,7.12f),new(.62f,1.48f,9.05f),50);
                }
            }
            else if (Film==StoryFilm.Supper)
            {
                if (shot==0)
                {
                    // Keep the sale in first person for the basket tip before cutting to Grandpa.
                    if (progress < .30f) return;
                    t=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,1,progress));
                    set.Arm.localRotation=Quaternion.Euler(36*Mathf.Sin(t*Mathf.PI),0,0);
                    set.Hay.gameObject.SetActive(true);
                    set.Hay.localPosition=Vector3.up*.255f;
                    CameraAt(set.MangerPosition+new Vector3(-1.3f,1.45f,-2f),set.MangerPosition+Vector3.up*.32f);
                }
                if (shot==1)
                {
                    float hop=Mathf.SmoothStep(0,1,Mathf.Clamp01((progress-.12f)/.42f));
                    set.Rabbit.position=Vector3.Lerp(PromiseSet.BesidePail(set.PailPosition),RabbitLanding,hop)
                                       +Vector3.up*(.52f*Mathf.Sin(Mathf.PI*hop));
                    set.Bucket.localRotation=Quaternion.Euler(0,0,8f*Mathf.Sin(hop*2*Mathf.PI));
                    set.Rabbit.rotation=Quaternion.Euler(8*Mathf.Sin(hop*2*Mathf.PI),-19*Mathf.Sin(hop*Mathf.PI),0);
                    CameraAt(set.MangerPosition+new Vector3(1.23f-.12f*t,1.24f,-2.23f),set.MangerPosition+new Vector3(-.25f,.60f,.76f),47);
                }
                if (shot==2) CameraAt(yard.Tools.CounterShotPoint(new(1.18f,.86f,-4.14f)),yard.Tools.CounterShotPoint(new(-.07f,.55f,.01f)),47);
                if (shot==3) CameraAt(new(1.05f+.12f*t,1.81f,7.88f),new(1,1.87f,9.55f),39);
            }
            else if(Film==StoryFilm.FamilyPhoto){
                photoGesture.Pose(progress);
                float lower=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.27f,.79f,progress));
                var focus=Vector3.Lerp(yard.Grandpa.position+new Vector3(.03f,.80f,-.16f),photoGesture.TablePosition+Vector3.up*.09f,lower);
                CameraAt(yard.Counter+Vector3.Lerp(new(.59f,1.78f,-.59f),new(.53f,1.79f,-.35f),lower),focus,Mathf.Lerp(46,39,lower));
            }
            else EpilogueShot(shot,t);
        }

        void CardShot(float t)
        {
            var c=set.Card.position;
            CameraAt(c+new Vector3(.025f*(1-t),1.32f-.10f*t,.40f),c,44);
        }

        bool HasWellSeal=>game.Lore.Finds.Has(Discovery.WellSeal);

        void PoseEnvelope(float t)
        {
            set.Envelope.gameObject.SetActive(HasWellSeal && t>.32f);
            set.LuciaEnvelope.gameObject.SetActive(HasWellSeal);
            if(!set.Envelope.gameObject.activeSelf)return;
            float Ease(float start,float end)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));
            set.Envelope.localPosition=new(.98f*(1-Ease(.32f,.51f)),0,-.052f);
            set.EnvelopeFlap.localRotation=Quaternion.Euler(140*(1-Ease(.48f,.63f)),0,0);
            float wax=Ease(.61f,.73f);
            set.Wax.localScale=new(wax,wax,1);
            set.Wax.gameObject.SetActive(wax>0);
            float lift=1-Ease(.65f,.79f)+Ease(.84f,.97f);
            set.WellStamp.localPosition=set.Wax.localPosition+new Vector3(.26f*lift,0,-.033f-.32f*lift);
            set.WellStamp.gameObject.SetActive(t>=.65f && t<.97f);
            for(int i=1;i<set.Wax.childCount;i++)set.Wax.GetChild(i).gameObject.SetActive(t>=.84f);
            set.PlacingHand.gameObject.SetActive(set.WellStamp.gameObject.activeSelf);
            if(set.PlacingHand.gameObject.activeSelf)set.PlacingHand.position=set.WellStamp.position+Vector3.up*.045f;
        }

        void EpilogueShot(int index,float t)
        {
            if (index==0)
            {
                set.Pressed.gameObject.SetActive(true);
                set.Pressed.localPosition=Vector3.Lerp(new(.16f,.04f,-.09f),new(.27f,0,.115f),t);
                set.PlacingHand.position=set.Pressed.position+Vector3.right*(Mathf.SmoothStep(0,1,(t-.60f)/.38f)*.75f);
                set.PlacingHand.gameObject.SetActive(t<.97f);
                CardShot(t);
            }
            if (index==1)
            {
                set.Cover.gameObject.SetActive(true);
                float close=HasWellSeal?Mathf.Clamp01(t/.32f):t;
                set.Cover.localRotation=Quaternion.Euler(0,178f*(1-close),0);
                if(close>.98f) set.Pressed.gameObject.SetActive(false);
                PoseEnvelope(t);
                if(HasWellSeal)CardShot(t);
                else CameraAt(set.Card.position+new Vector3(.68f,1.23f,1.04f),set.Card.position);
            }
            if(index<2) return;
            set.Apartment.SetActive(true);
            Vector3 room=set.Flat;
            if(index==2) CameraAt(room+new Vector3(-2.04f+.20f*t,1.32f,-3.3f),room+new Vector3(-.50f,.80f,.46f),52);
            if(index==3) CameraAt(room+Vector3.Lerp(new(-.75f,1.55f,-2.4f),new(.38f,1.45f,-1.48f),t),set.FridgeCard.position,45);
            if(index==4) CameraAt(set.FridgeCard.position+new Vector3(0,.02f,-1.55f+t*.08f),set.FridgeCard.position,43);
        }
    }
}
