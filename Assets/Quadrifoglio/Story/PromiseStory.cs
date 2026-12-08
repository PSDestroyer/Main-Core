using UnityEngine;

namespace Quadrifoglio
{
    public enum StoryFilm { None, Homecoming, Grandpa, Supper, Housewarming }

    public sealed class PromiseStory
    {
        const float Lens = 46f;
        readonly FieldSession game;
        readonly PromiseSet set;
        internal PromiseSet FarmProps => set;
        readonly Farmyard yard;
        readonly Camera eyes;
        readonly Transform player;
        readonly AudioSource foley;
        readonly AudioClip tin, paper, bucket;
        Vector3 savedPosition;
        Quaternion savedRotation;
        float savedFov, elapsed;
        int shot;
        public StoryFilm Film { get; private set; }
        public bool MetGrandpa { get; private set; }
        public bool FirstDelivery { get; private set; }
        public bool HasKeepsake { get; private set; }
        public bool FullBasketHint { get; private set; }
        public bool Done { get; private set; }
        public bool AtBench => Vector3.Distance(player.position + Vector3.up*.8f,set.Card.position)<2.25f
                            && player.position.y > set.House.y-.2f;

        public string Objective => !MetGrandpa ? "Talk to Grandpa at the rabbit farm." :
            HasKeepsake ? "Finish the card in the treehouse." :
            !FirstDelivery ? (game.Ledger.Stems > 0 ? "Bring Grandpa your first clover." : "Pick a clover for the rabbits.") :
            "Find a four-leaf clover for your sister.";

        public string Location => HasKeepsake && MetGrandpa
            ? $"Treehouse   ·   {Vector3.Distance(player.position,set.Spawn):0} m"
            : $"Rabbit farm   ·   {game.FarmerDistance:0} m";

        // Shot durations also give subtitles a minimum uninterrupted reading time at normal speed.
        readonly struct Line
        {
            public readonly string Speaker, Words;
            public readonly float Duration;
            public Line(string speaker,string words,float duration) { Speaker=speaker; Words=words; Duration=duration; }
        }
        static readonly Line[] Opening = {
            new("The mulberry treehouse", "Tomorrow my sister gets the keys to her first home. I came back for her present.", 6),
            new("The biscuit tin", "We kept everything here. Two marbles, a bent penny, and a card I never finished.", 6),
            new("My handwriting, age eight", "“I owe you one lucky clover.” Even saved a space for it.", 5),
            new("Down by the rabbit pen", "Grandpa still has the rabbits. One of them has his bucket.", 5)
        };
        static readonly Line[] Lesson = {
            new("Grandpa", "You drew that when you were eight. Terrible rabbit. Looks just like mine.", 6),
            new("Grandpa", "For her new place, is it? Keep the four-leaf one for your sister. The rabbits need the three-leaf ones.", 7),
            new("Grandpa", "Follow the stem. See these two? They look like one until you part them.", 6),
            new("Grandpa", "Take the basket. Aim at a stem and click to pick it. Bring me any amount and press E. A penny a stem.", 8)
        };
        static readonly Line[] Supper = {
            new("Grandpa", "There's your first pay. Now watch the bucket.", 4),
            new("Grandpa", "Wouldn't budge all morning. One whiff of supper and he's out.", 5),
            new("Grandpa", "Staying a while? There's a rake by the fence. Aim at it and press E to buy it. Tab opens your skills.", 7)
        };
        static readonly Line[] Ending = {
            new("Back in the treehouse", "Four leaves. Right where I said they'd go.", 4),
            new("For my sister", "It only took me a few summers.", 3),
            new("The next morning", "She hadn't unpacked the plates. She'd found two mugs, though.", 5),
            new("On her fridge", "Under my old promise, she'd written two words.", 4),
            new("In my sister's handwriting", "“Debt settled.”", 4)
        };
        Line[] Lines => Film switch { StoryFilm.Homecoming=>Opening, StoryFilm.Grandpa=>Lesson, StoryFilm.Supper=>Supper, _=>Ending };
        public bool AutoAdvance {get;set;}=true;
        public string Speaker => Lines[shot].Speaker;
        public string Caption => Lines[shot].Words;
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
            if (Film!=StoryFilm.None || Done) return;
            Film=film; shot=0;
            savedPosition=eyes.transform.localPosition;
            savedRotation=eyes.transform.localRotation;
            savedFov=eyes.fieldOfView;
            game.SetView(FieldSession.View.Film);
            EnterShot();
        }

        void EnterShot()
        {
            elapsed=0f;
            if(Film is StoryFilm.Grandpa or StoryFilm.Supper)
                yard.GrandpaMouth.BeginLine(Caption,Lines[shot].Duration);
            if (Film==StoryFilm.Homecoming && shot==1) Sound(tin);
            if (Film==StoryFilm.Grandpa && shot==0) Sound(paper);
            if (Film==StoryFilm.Supper && shot==1) Sound(bucket);
            if (Film==StoryFilm.Housewarming && (shot==0 || shot==1)) Sound(paper);
            Pose(0);
        }

        void Sound(AudioClip clip) { if (clip) foley.PlayOneShot(clip); }

        public void Tick(float dt,bool next,bool skip)
        {
            if (Film==StoryFilm.None) return;
            elapsed+=dt;
            float t=Mathf.Clamp01(elapsed/Lines[shot].Duration);
            Pose(t);
            yard.GrandpaMouth.Present(elapsed);
            if (skip) { if(Film==StoryFilm.Supper) game.Sale.Finish(); Finish(); return; }
            if (!(AutoAdvance && t>=1) && !(next && elapsed>.15f)) return;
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
                case StoryFilm.Homecoming:
                    set.Lid.localRotation=Quaternion.Euler(-101,0,0);
                    set.Bucket.localRotation=Quaternion.identity;
                    set.Rabbit.localRotation=Quaternion.identity;
                    break;
                case StoryFilm.Grandpa:
                    MetGrandpa=true;
                    set.ShownCard.gameObject.SetActive(false);
                    set.LessonStem.position=new Vector3(1.58f,1.055f,8.70f);
                    set.Basket.position=new Vector3(.24f,1.06f,8.49f);
                    break;
                case StoryFilm.Supper:
                    FirstDelivery=true;
                    set.Hay.gameObject.SetActive(true);
                    set.Hay.position=set.MangerPosition+Vector3.up*.405f;
                    set.Rabbit.position=RabbitLanding;
                    set.Rabbit.localRotation=Quaternion.identity;
                    set.Bucket.localRotation=Quaternion.identity;
                    break;
                case StoryFilm.Housewarming:
                    // Skipping lands on the same signed card as watching the whole sequence.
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

        Vector3 RabbitLanding => set.MangerPosition + new Vector3(.03f,0,.49f);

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
                    CameraAt(set.PailPosition+new Vector3(.77f-.14f*t,1.18f,-1.68f),set.PailPosition+Vector3.up*.55f,44);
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
                    set.LessonStem.position=new(1.42f+.16f*t,1.055f,8.70f);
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
                    set.Hay.position=set.MangerPosition+Vector3.up*.405f;
                    CameraAt(new(2.85f,1.60f,6.54f),new(2.18f,.98f,8.98f));
                }
                if (shot==1)
                {
                    float hop=Mathf.SmoothStep(0,1,Mathf.Clamp01((progress-.12f)/.42f));
                    set.Rabbit.position=Vector3.Lerp(set.PailPosition+Vector3.up*.28f,RabbitLanding,hop)
                                       +Vector3.up*(.52f*Mathf.Sin(Mathf.PI*hop));
                    set.Bucket.localRotation=Quaternion.Euler(0,0,8f*Mathf.Sin(hop*2*Mathf.PI));
                    set.Rabbit.rotation=Quaternion.Euler(8*Mathf.Sin(hop*2*Mathf.PI),-19*Mathf.Sin(hop*Mathf.PI),0);
                    CameraAt(new(4.56f-.12f*t,1.24f,6.28f),new(3.19f,.72f,9.07f),47);
                }
                if (shot==2) CameraAt(new(-2.2f,1.58f,5.20f),yard.ToolCounter+new Vector3(0,1.47f,.5f),47);
            }
            else EpilogueShot(shot,t);
        }

        void CardShot(float t)
        {
            var c=set.Card.position;
            CameraAt(c+new Vector3(.025f*(1-t),1.32f-.10f*t,.40f),c,44);
        }

        void EpilogueShot(int index,float t)
        {
            if (index==0)
            {
                set.Pressed.gameObject.SetActive(true);
                set.Pressed.localPosition=Vector3.Lerp(new(.05f,-.18f,-.33f),new(.27f,0,.115f),t);
                CardShot(t);
            }
            if (index==1)
            {
                set.Cover.gameObject.SetActive(true);
                set.Cover.localRotation=Quaternion.Euler(0,178f*(1-t),0);
                if(t>.98f) set.Pressed.gameObject.SetActive(false);
                CameraAt(set.Card.position+new Vector3(.68f,1.23f,1.04f),set.Card.position);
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
