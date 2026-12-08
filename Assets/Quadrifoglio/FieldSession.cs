using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Quadrifoglio
{
    public sealed class FieldSession : MonoBehaviour
    {
        public enum View { Field, Journal, Pause, Found, Film, Discovery }
        public View ScreenMode { get; private set; }
        public HarvestLedger Ledger { get; } = new();
        public string Prompt { get; private set; }
        public float FarmerDistance => Vector2.Distance(new(player.position.x, player.position.z),new(yard.Counter.x,yard.Counter.z));
        public string Notice => Time.time < noticeUntil ? notice : "";
        [SerializeField] Material fieldMaterial;
        [SerializeField] AudioClip pluckSound, rakeScrape, scytheSwish;
        [SerializeField] Texture2D promiseCard, signedCard;
        [SerializeField] AudioClip tinSound, paperSound, bucketSound;
        [SerializeField] AudioClip saleCoins, gateClack, fodderThump;
        public SaleFeedback Sale { get; private set; }
        public PromiseStory Story { get; private set; }
        View resumeView;
        public readonly List<Vector3> StrokeMarks=new(48);
        public Vector3 ProjectMark(Vector3 point)=>eyes.WorldToViewportPoint(point);
        bool showStroke;
        Vector3 lastAim,lastEye,lastForward;
        int lastLimit,lastHarvested,lastBonus;
        float lastReach;
        FieldTool lastPreviewTool;
        AudioSource handling;
        public float RhythmPhase=>rhythm.Armed && rhythm.Tool==Ledger.Equipped && rhythm.Age(Time.time)<=ToolRhythm.Close
            ? Mathf.Clamp01(rhythm.Age(Time.time)/ToolRhythm.Close) : -1;
        public int GuidedPlot {get;private set;}
        public string Bearing {get;private set;}
        readonly List<Transform> picked = new(5);
        public HarvestFeedback Feedback { get; private set; }
        Farmyard yard;
        public PostRoute Post {get;private set;}
        public PoweredHarvest Power {get;private set;}
        public CloverField Field => yard.Field;
        internal Texture FarmStamp => yard.Paintbox.FarmStamp;
        internal Texture PaperGrain => yard.Paintbox.Get(Pigment.Linen).mainTexture;
        public Vector3 PlayerPosition=>player.position;
        Camera eyes;
        Transform player;
        CharacterController motor;
        Transform target;
        FieldTool? aimedTool;
        bool aimedCart;
        readonly ToolRhythm rhythm = new();
        public bool BeatReady => rhythm.Ready(Time.time, Ledger.Equipped);
        public bool PushingCart => yard.Cart.Pushing;
        bool CartAtSale => Ledger.OwnsCart && yard.Cart.AtFarmer(yard.Counter);
        int SaleCount => Ledger.Stems + (CartAtSale ? Ledger.CartLoad : 0);
        const float PurchaseReach = 3f;
        float pitch = 6, verticalSpeed, noticeUntil;
        string notice;

        void Start()
        {
            eyes = Camera.main;
            eyes.fieldOfView = 67; eyes.nearClipPlane = .04f;
            yard = gameObject.AddComponent<Farmyard>(); yard.Construct(fieldMaterial);
            yard.Paintbox.LightScene(eyes,FindFirstObjectByType<Light>());
            var cameraData=eyes.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cameraData.antialiasing=UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
            player = new GameObject("Player").transform; player.SetParent(transform,false);
            Story = new PromiseStory(this,yard,eyes,player,promiseCard,signedCard,tinSound,paperSound,bucketSound);
            player.position = Story.Spawn;
            motor = player.gameObject.AddComponent<CharacterController>();
            motor.height = 1.65f; motor.center = Vector3.up*.825f; motor.radius = .25f; motor.stepOffset = .18f;
            eyes.transform.SetParent(player,false); eyes.transform.localPosition = Vector3.up*1.48f;
            eyes.transform.localRotation = Quaternion.Euler(pitch,0,0);
            yard.Tools.AttachToCamera(eyes.transform,yard.Paintbox.Get(Pigment.Ochre),yard.Paintbox.Get(Pigment.Shutter));
            Feedback = gameObject.AddComponent<HarvestFeedback>();
            Feedback.Initialize(eyes,yard.Tools,rhythm,pluckSound,rakeScrape,scytheSwish);
            Sale = new SaleFeedback(Ledger,yard,Story.FarmProps,eyes,saleCoins,gateClack,pluckSound,fodderThump);
            handling=gameObject.AddComponent<AudioSource>();
            handling.playOnAwake=false;handling.volume=.29f;
            Post=new PostRoute(yard,Ledger,paperSound,saleCoins);
            Power=new PoweredHarvest(Ledger,yard,player,motor,eyes,Notify,FocusOn,DeliverCargo);
            yard.Paintbox.LetterSigns(yard.transform);
            gameObject.AddComponent<FieldJournal>().Initialize(this);
            Story.Begin(StoryFilm.Homecoming);
        }

        public void Resume() => SetView(resumeView);

        public void SetView(View view)
        {
            if (view == View.Pause) resumeView = ScreenMode;
            ScreenMode = view;
            if(view!=View.Film)yard?.GrandpaMouth?.Rest();
            if(view!=View.Field)Power?.Suspend();
            rhythm.Reset();
            bool locked = view is View.Field or View.Film or View.Discovery;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
        public void Restart() => SceneManager.LoadScene(gameObject.scene.buildIndex);
        public void ExitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys == null || mouse == null || ScreenMode == View.Found) return;
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (ScreenMode == View.Pause) Resume();
                else if (ScreenMode == View.Journal) SetView(View.Field);
                else SetView(View.Pause);
                return;
            }
            if (ScreenMode == View.Film)
            {
                if(keys.tKey.wasPressedThisFrame)Story.AutoAdvance=!Story.AutoAdvance;
                Story.Tick(Time.unscaledDeltaTime,keys.spaceKey.wasPressedThisFrame,keys.enterKey.wasPressedThisFrame);
                return;
            }
            if (ScreenMode == View.Discovery)
            {
                if (!Feedback.RevealingLucky)
                {
                    SetView(View.Field);
                    Notify("Four leaves. This one's for my sister.");
                }
                return;
            }
            if (keys.tabKey.wasPressedThisFrame && ScreenMode != View.Pause)
            {
                SetView(ScreenMode == View.Journal ? View.Field : View.Journal); return;
            }
            if (ScreenMode != View.Field) return;
            var previousTool = Ledger.Equipped;
            if(keys.gKey.wasPressedThisFrame && Power.Mounted){Power.Leave();UpdateAim();return;}
            if(!Power.Mounted){
                if(keys.digit1Key.wasPressedThisFrame)Ledger.Equip(FieldTool.Hand);
                else if(keys.digit2Key.wasPressedThisFrame)Ledger.Equip(FieldTool.Rake);
                else if(keys.digit3Key.wasPressedThisFrame)Ledger.Equip(FieldTool.Scythe);
                else if(keys.digit4Key.wasPressedThisFrame)Ledger.Equip(FieldTool.Brush);
            }
            if(previousTool!=Ledger.Equipped){Power.EquipChanged();rhythm.Reset();}
            if(keys.qKey.wasPressedThisFrame)Power.Ignition();
            var look = mouse.delta.ReadValue() * .105f;
            if(Power.Mounted){
                float steer=(keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0);
                look.x=Mathf.Clamp(look.x,-90*Time.deltaTime,90*Time.deltaTime)+steer*68*Time.deltaTime;
            }
            player.Rotate(0,look.x,0); pitch = Mathf.Clamp(pitch-look.y,-80,88);
            eyes.transform.localRotation = Quaternion.Euler(pitch,0,0);
            var movement = new Vector2((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),(keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
            if(Power.Mounted)movement.x=0;
            var direction = Vector2.ClampMagnitude(movement,1);
            float haul=1+Ledger.Level(Upgrade.Hauling)*.16f;
            yard.Cart.HaulFactor=haul;yard.Cart.Capacity=Ledger.CartCapacity;
            var speed=Power.Mounted ? Power.DriveSpeed : PushingCart ? 2.9f*haul :
                (keys.leftShiftKey.isPressed?5.6f:3.6f)*Ledger.Size(Upgrade.Stride)/100f;
            verticalSpeed = motor.isGrounded ? -2 : verticalSpeed - 18*Time.deltaTime;
            motor.Move((player.TransformDirection(new Vector3(direction.x,0,direction.y))*speed + Vector3.up*verticalSpeed)*Time.deltaTime);
            yard.Cart.Follow(player,Time.deltaTime);
            UpdateAim();
            Power.Tick(Time.deltaTime,mouse.leftButton.isPressed && !PushingCart,keys.eKey.isPressed,keys.leftShiftKey.isPressed,keys.rKey.isPressed,player.eulerAngles.y);
            if (keys.fKey.wasPressedThisFrame && !Power.Mounted && Ledger.OwnsCart && (aimedCart || PushingCart))
            {
                yard.Cart.TogglePush();handling.PlayOneShot(gateClack,.65f);
                Notify(PushingCart?"Pushing cart. Press F to park.":"Cart parked.");
                rhythm.Reset();
                UpdateAim();
            }
            else if (keys.eKey.wasPressedThisFrame) Interact();
            else if (mouse.leftButton.wasPressedThisFrame && !Power.Powered && !PushingCart)
            {
                if (target) Harvest();
                else rhythm.Reset();
            }
        }

        void LateUpdate()
        {
            Post.PresentSpeech(ScreenMode==View.Field);
            if (ScreenMode is View.Field or View.Discovery || Story.Film==StoryFilm.Supper && ScreenMode==View.Film)
                Sale.Tick(Time.deltaTime);
            bool showTool=ScreenMode==View.Field || ScreenMode==View.Discovery && rhythm.Age(Time.time)<ToolRhythm.Open;
            Power.Present(ScreenMode==View.Field && !PushingCart && !Sale.HoldingBasket);
            Field.Meadows.Draw(eyes.transform.position);
            yard.Tools.Present(Power.Powered?FieldTool.Hand:Ledger.Equipped,showTool && !Power.Powered && !PushingCart && !Sale.HoldingBasket,rhythm);
            Feedback.Present();
            if(ScreenMode==View.Field){PreviewStroke();UpdateBearing();}
            else StrokeMarks.Clear();
        }

        void Interact()
        {
            if(Post.Interact()){UpdateAim();return;}
            if(Power.Interact()){UpdateAim();return;}
            if (Story.HasKeepsake && Story.MetGrandpa && Story.AtBench)
                StartConversation(StoryFilm.Housewarming);
            else if (!Story.MetGrandpa && FarmerDistance < 2.35f)
                StartConversation(StoryFilm.Grandpa);
            else if (aimedCart)
            {
                if (!Ledger.OwnsCart)
                {
                    if (Ledger.BuyCart()){handling.PlayOneShot(saleCoins);Notify("Cart purchased. Press F to push it.");}
                }
                else if (FarmerDistance < 2.35f && CartAtSale) Sell();
                else{
                    int moved=Ledger.LoadCart();
                    if(moved>0){yard.Cart.ShowLoad(Ledger.CartLoad);handling.PlayOneShot(pluckSound);Notify($"{moved:N0} stems moved from basket to cart.");}
                }
                UpdateAim();
            }
            else if (!Power.Mounted && aimedTool is FieldTool tool)
            {
                if (Ledger.Owns(tool)) Ledger.Equip(tool);
                else if (!Ledger.BuyTool(tool)) return;
                else handling.PlayOneShot(saleCoins);
                rhythm.Reset();
                Power.EquipChanged();Notify($"{HarvestLedger.ToolName(tool)} equipped.");
                UpdateAim();
            }
            else if (FarmerDistance < 2.35f) Sell();
        }

        void StartConversation(StoryFilm film)
        {
            if(Power.Mounted)Power.Leave();
            if (PushingCart) yard.Cart.TogglePush();
            if (film!=StoryFilm.Supper) Sale.Finish();
            Story.Begin(film);
        }

        string OfferPrompt(FieldTool tool)
        {
            string name = HarvestLedger.ToolName(tool);
            if (Ledger.Equipped == tool) return $"{name}  ·  Already equipped";
            if (Ledger.Owns(tool)) return $"E  ·  Equip {name}";
            int price = HarvestLedger.ToolPrice(tool);
            return Ledger.Cents >= price ? $"E  ·  Buy {name}   {HarvestLedger.Money(price)}" :
                $"{name}   {HarvestLedger.Money(price)}  ·  Need {HarvestLedger.Money(price - Ledger.Cents)} more";
        }


        string CartPrompt()
        {
            if (!Ledger.OwnsCart)
            {
                return Ledger.Cents >= HarvestLedger.CartPrice ? $"E · Buy fodder cart   {HarvestLedger.Money(HarvestLedger.CartPrice)}" :
                    $"Fodder cart   {HarvestLedger.Money(HarvestLedger.CartPrice)}  ·  Need {HarvestLedger.Money(HarvestLedger.CartPrice-Ledger.Cents)} more";
            }
            string use = PushingCart ? "F · Park" : "F · Push";
            if (FarmerDistance < 2.35f && CartAtSale && SaleCount > 0)
                return $"E · Sell {SaleCount} for {HarvestLedger.Money(SaleCount)}     {use}";
            int transfer = Mathf.Min(Ledger.Stems, Ledger.CartCapacity - Ledger.CartLoad);
            if(transfer==0 && Ledger.CartLoad>=Ledger.CartCapacity)return $"Cart full   ·   Take it to Grandpa     {use}";
            return transfer > 0 ? $"E · Load {transfer} into cart     {use}" : $"Cart {Ledger.CartLoad}/{Ledger.CartCapacity}     {use}";
        }

        void UpdateAim()
        {
            showStroke=false;
            Post.AimAt(null);
            Power.Station=FarmStation.None;
            target = null;
            aimedTool = null;
            aimedCart = false;
            var sight = new Ray(eyes.transform.position,eyes.transform.forward);
            float reach = Ledger.HarvestReach;
            if (Physics.Raycast(sight, out var hit, Mathf.Max(reach, PurchaseReach), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if(hit.distance<=PurchaseReach){
                    Power.Station=Power.Hit(hit.transform);
                    if(!Power.Mounted)Post.AimAt(hit.collider);
                }
                if (hit.distance <= PurchaseReach && hit.transform.IsChildOf(yard.Cart.transform)) aimedCart = true;
                else if (hit.distance <= PurchaseReach && yard.Tools.TryGetOffer(hit.collider, out var tool))
                    aimedTool = tool;
                else if (hit.distance <= reach)
                {
                    if (yard.Field.Contains(hit.transform)) target = hit.transform;
                    else if(hit.transform==yard.Plot || hit.transform==yard.Ground)
                        target=Field.AimAt(hit.point,eyes.transform.position,reach,Ledger.Equipped!=FieldTool.Hand);
                }
            }
            string machinery=Power.Prompt(Keyboard.current!=null && Keyboard.current.leftShiftKey.isPressed);
            if(Post.Prompt is string routePrompt)Prompt=routePrompt;
            else if(machinery.Length>0)Prompt=machinery;
            else if (Story.HasKeepsake && Story.MetGrandpa && Story.AtBench) Prompt = "E  ·  Tuck the clover into the card";
            else if (!Story.MetGrandpa && FarmerDistance < 2.35f) Prompt = "E  ·  Talk to Grandpa";
            else if (aimedCart) Prompt = CartPrompt();
            else if (!Power.Mounted && aimedTool is FieldTool offer) Prompt = OfferPrompt(offer);
            else if (FarmerDistance < 2.35f && SaleCount > 0) Prompt = $"E · Sell {SaleCount} for {HarvestLedger.Money(SaleCount)}";
            else if (PushingCart) Prompt = "F · Park cart";
            else if (target == yard.Field.Lucky) Prompt = Ledger.Equipped==FieldTool.Hand?"Click  ·  Pick the four-leaf clover":Power.Mounted?"G · Step down to pick the four-leaf clover":"1 · Pick the four-leaf clover by hand";
            else if (Power.LuckyBrake) Prompt=Power.Mounted?"G · Step down and pick the clover":"1 · Pick the clover by hand";
            else if (Power.Powered){
                if(Power.Reserve<=0)Prompt=Power.CanPour?"Hold R · Refill from your can":"Tank empty   ·   Get petrol from the pump";
                else if(Ledger.Space(Ledger.Equipped)<=0)Prompt=Power.Mounted?"Load full   ·   Return to the delivery bay":Ledger.OwnsCart?"Basket full   ·   Load your cart or sell to Grandpa":"Basket full   ·   Sell to Grandpa";
                else if(!Power.Running)Prompt="Q · Start engine";
                else Prompt=target && !Power.Cutting?"Hold click · Cut while moving":"";
            }
            else if (target && Ledger.Stems < Ledger.Capacity){
                showStroke=true;Prompt = Ledger.Equipped switch {
                    FieldTool.Rake => "Click  ·  Rake the row",
                    FieldTool.Scythe => "Click  ·  Cut a swath",
                    _ => "Click  ·  Pick clover"
                };
            }
            else if (FarmerDistance < 2.35f) Prompt = "The farmer pays $0.01 per stem";
            else Prompt = Ledger.Stems == Ledger.Capacity ? "Basket full  ·  Return to the farmer" : "";
        }

        void PreviewStroke()
        {
            if(!showStroke || !target){StrokeMarks.Clear();return;}
            int bonus=BeatReady?2:0;
            int limit=Mathf.Min(Ledger.Capacity-Ledger.Stems,Ledger.HarvestLimit+bonus);
            bool changed=target.position!=lastAim || Field.Harvested!=lastHarvested || lastLimit!=limit || lastBonus!=bonus || lastReach!=Ledger.HarvestReach || Ledger.Equipped!=lastPreviewTool;
            bool moved=eyes.transform.position!=lastEye || player.forward!=lastForward;
            if(!changed && StrokeMarks.Count>0 && !moved)return;
            Field.Preview(target,eyes.transform.position,player.forward,Ledger,bonus,StrokeMarks);
            lastAim=target.position;lastEye=eyes.transform.position;lastForward=player.forward;
            lastHarvested=Field.Harvested;lastLimit=limit;lastBonus=bonus;lastReach=Ledger.HarvestReach;lastPreviewTool=Ledger.Equipped;
        }

        public void GuideToPlot(int page)
        {
            GuidedPlot=GuidedPlot==page?0:page;
            if(Post.Tracking)Post.ToggleTracking();
        }
        public void TrackPost(){GuidedPlot=0;Post.ToggleTracking();}

        void UpdateBearing()
        {
            string name;Vector3 point;
            if(Post.Tracking){
                name=Post.DestinationName;
                point=Post.Destination==PostRoute.Stop.None?Vector3.zero:Post.DestinationPosition;
            }
            else if(GuidedPlot>0){
                var parcel=GuidedPlot==1?null:Field.Meadows.Parcels[GuidedPlot-2];
                name=parcel==null?"Rabbit Fold":parcel.Name;
                point=parcel==null?Vector3.zero:parcel.Origin+new Vector3(.7f,0,-.8f);
                if(Vector3.Distance(player.position,point)<2.5f){Notify("Arrived at "+name);GuidedPlot=0;}
            }
            else if(Story.HasKeepsake && Story.MetGrandpa){name="Treehouse";point=Story.Spawn;}
            else if(Power.Mounted && Ledger.Space(Ledger.Equipped)==0){name="Delivery bay";point=Power.DeliveryBay;}
            else if(!Story.MetGrandpa || Ledger.Stems>0 && (!Story.FirstDelivery || Ledger.Stems==Ledger.Capacity) || PushingCart && Ledger.CartLoad>0){
                name="Grandpa";point=yard.Counter;
            }
            else {Bearing=Field.Meadows.At(player.position)?.Name ?? "Rabbit farm";return;}
            var local=player.InverseTransformPoint(point);
            int sector=Mathf.RoundToInt(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg/45f);
            string turn=sector switch{0=>"ahead",1=>"ahead right",2=>"right",3=>"back right",-1=>"ahead left",-2=>"left",-3=>"back left",_=>"behind"};
            float distance=new Vector2(local.x,local.z).magnitude;
            Bearing=distance<2.5f?$"{name}   ·   Here":$"{name}   ·   {turn}   ·   {distance:0} m";
        }

        void Sell()
        {
            bool includeCart=CartAtSale;
            int hand=Ledger.Stems, cart=includeCart ? Ledger.CartLoad : 0;
            int payment = Ledger.Sell(includeCart);
            if (payment <= 0) return;
            bool first=Story.MetGrandpa && !Story.FirstDelivery;
            Sale.Begin(hand,cart,payment,first);
            if (first) StartConversation(StoryFilm.Supper);
            else UpdateAim();
        }

        void Harvest()
        {
            bool linked = BeatReady;
            bool found = yard.Field.Pick(target, eyes.transform.position, player.forward, Ledger, picked, linked ? 2 : 0);
            if (picked.Count == 0) { rhythm.Reset(); return; }
            rhythm.Record(Time.time, Ledger.Equipped, Ledger.RhythmLevel, linked);
            yard.Tools.Begin(picked,player.forward,rhythm,linked);
            if (linked) Notify("On beat!");
            Feedback.Show(picked, yard.Field.Lucky);
            if (found)
            {
                Story.KeepClover();
                SetView(View.Discovery);
            }
            else if (Story.TeachFullBasket()) Notify("Basket full. Sell to Grandpa, or train Basket in Skills (Tab).");
            UpdateAim();
        }

        public void Buy(Upgrade item)
        {
            if (!Ledger.Buy(item)) return;
            handling.PlayOneShot(saleCoins,.75f);
            Notify(item switch {
                Upgrade.Hand => $"Pick up to {Ledger.Hand} stems by hand.",
                Upgrade.Basket => $"Your basket now holds {Ledger.Capacity} stems.",
                Upgrade.Rhythm => Ledger.RhythmLevel == 1 ? "You can now link two swings." : "Keep swinging on beat to continue the chain.",
                Upgrade.Rake or Upgrade.Scythe => $"{HarvestLedger.SkillName(item)} upgraded to level {Ledger.Level(item)}/{Ledger.MaxLevel(item)}.",
                Upgrade.Reach=>$"Picking reach is now {HarvestLedger.Quantity(item,Ledger.Size(item))}.",
                _=>$"{HarvestLedger.SkillName(item)} trained   ·   {HarvestLedger.Quantity(item,Ledger.Size(item))}"
            });
        }

        void FocusOn(Vector3 point)
        {
            var d=point-eyes.transform.position;
            player.rotation=Quaternion.Euler(0,Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,0);
            pitch=-Mathf.Atan2(d.y,new Vector2(d.x,d.z).magnitude)*Mathf.Rad2Deg;
            eyes.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }
        void DeliverCargo(int count)
        {
            bool first=Story.MetGrandpa && !Story.FirstDelivery;
            Sale.Begin(0,0,count,first,count);
            if(first)StartConversation(StoryFilm.Supper);
        }
        void Notify(string message) { notice = message; noticeUntil = Time.time + 3; }
        void OnApplicationFocus(bool focus) { if (!focus && player && (ScreenMode is View.Field or View.Film or View.Discovery)) SetView(View.Pause); }
        void OnDestroy() { Power?.Dispose(); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
}
