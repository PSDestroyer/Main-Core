using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Quadrifoglio
{
    public sealed partial class FieldSession : MonoBehaviour
    {
        public enum View { Field, Journal, Pause, Found, Film, Discovery, Settings, Keepsake }
        public View ScreenMode { get; private set; }
        public HarvestLedger Ledger { get; } = new();
        public string Prompt { get; private set; }
        public float FarmerDistance => Vector2.Distance(new(player.position.x, player.position.z),new(yard.Counter.x,yard.Counter.z));
        internal bool AtGrandpa {get;private set;}
        public string Notice => Time.time < noticeUntil ? notice : "";
        [SerializeField] Material fieldMaterial;
        [SerializeField] AudioClip pluckSound, rakeScrape, scytheSwish;
        [SerializeField] Texture2D promiseCard, signedCard;
        [SerializeField] AudioClip tinSound, paperSound, bucketSound;
        [SerializeField] AudioClip saleCoins, gateClack, fodderThump;
        [field: SerializeField] public SaleFeedback Sale { get; private set; }
        [field: SerializeField] public PromiseStory Story { get; private set; }
        View resumeView;
        public readonly List<Vector3> StrokeMarks=new(48);
        public Vector3 ProjectMark(Vector3 point)=>eyes.WorldToViewportPoint(point);
        bool showStroke;
        Vector3 lastAim,lastEye,lastForward;
        int lastLimit,lastHarvested,lastBonus;
        float lastReach;
        FieldTool lastPreviewTool;
        [SerializeField] AudioSource handling;
        public float RhythmPhase=>rhythm.Armed && rhythm.Tool==Ledger.Equipped && rhythm.Age(Time.time)<=ToolRhythm.Close
            ? Mathf.Clamp01(rhythm.Age(Time.time)/ToolRhythm.Close) : -1;
        public int GuidedPlot {get;private set;}
        public string Bearing {get;private set;}
        readonly List<Transform> picked = new(5);
        [field: SerializeField] public HarvestFeedback Feedback { get; private set; }
        [SerializeField] Farmyard yard;
        [field: SerializeField] internal ValleyLore Lore {get;private set;}
        float grandpaLineAt=float.NegativeInfinity;
        internal string GrandpaLine {get;private set;}
        internal string SpokenLine=>Time.time-grandpaLineAt<5?GrandpaLine:Lore.Dialogue??Post.Line;
        [field: SerializeField] public PostRoute Post {get;private set;}
        [field: SerializeField] public PoweredHarvest Power {get;private set;}
        public CloverField Field => yard.Field;
        internal Texture ValleyPlates=>yard.Paintbox.PlateSheet;
        internal Texture FarmStamp => yard.Paintbox.FarmStamp;
        internal Texture PaperGrain => yard.Paintbox.Get(Pigment.Linen).mainTexture;
        public Vector3 PlayerPosition=>player.position;
        [SerializeField] Camera eyes;
        [SerializeField] Transform player;
        [SerializeField] CharacterController motor;
        Transform target;
        FieldTool? aimedTool;
        bool aimedCart;
        MeadowGate aimedGate;
        int announcedQuota;
        bool[] visitedMeadows;
        int activeMeadow=-1;
        float revealTime;
        internal bool InMeadow=>activeMeadow>=0;
        internal string MeadowName=>activeMeadow==0?"Prato dei Conigli":Field.Meadows.Parcels[activeMeadow-1].Name;
        internal int MeadowCut=>activeMeadow==0?Field.StarterCut:Field.Meadows.Parcels[activeMeadow-1].Harvested;
        internal int MeadowSize=>activeMeadow==0?CloverField.StarterCount:Field.Meadows.Parcels[activeMeadow-1].Count;
        internal FarmPlate MeadowEmblem=>activeMeadow==0?FarmPlate.Rabbits:Field.Meadows.Parcels[activeMeadow-1].Plate;
        internal float RevealTime=>revealTime;
        internal float HandRecovery=>Ledger.Equipped==FieldTool.Hand && showStroke?Mathf.Clamp01((Time.time-lastHandPick)/(Ledger.Size(Upgrade.QuickPicking)*.01f)):1;
        float lastHandPick=float.NegativeInfinity;
        readonly ToolRhythm rhythm = new();
        public bool BeatReady => rhythm.Ready(Time.time, Ledger.Equipped);
        public bool PushingCart => yard.Cart.Pushing;
        Transform aimedDish;
        Transform NearbyDish=>yard.NearestDish(player.position);
        bool Beside(Transform dish)=>!Power.Mounted && (player.position-dish.position).sqrMagnitude<10;
        internal bool BesideDish=>Beside(NearbyDish);
        bool CartAtSale => Ledger.OwnsCart && yard.Cart.AtFarmer(NearbyDish.position);
        int SaleCount => Ledger.Stems + (CartAtSale ? Ledger.CartLoad : 0);
        const float PurchaseReach = 3f;
        const float Gravity = 18f, JumpHeight = .68f;
        float pumpGlance,trailerGlance,driverLookYaw;
        float pitch = 6, verticalSpeed, noticeUntil;
        string notice;

        public bool HasSceneLayout=>yard && player && eyes;
        bool sessionStarted;
        void Start()
        {
            if(!HasSceneLayout){Debug.LogError("The farm layout is missing from this scene.",this);enabled=false;return;}
            visitedMeadows=new bool[Field.Meadows.Parcels.Length+1];
            Field.BeginSeason();
            yard.Paintbox.BeginSession(eyes);
            yard.Tools.BindStand();
            Feedback.BindTools(yard.Tools,rhythm);
            Sale.Bind(Ledger,Story.FarmProps);
            Post.Bind(Ledger);
            Power.Bind(Ledger,Notify,FocusOn,DeliverCargo);
            Lore.Bind(Notify);
            GetComponent<FieldJournal>().Initialize(this);
            sessionStarted=true;
            Story.Begin(StoryFilm.Homecoming);
        }

#if UNITY_EDITOR
        public void BuildCloverKeepsakes(Texture2D family,Texture2D postcard)=>Lore.BuildKeepsakes(family,postcard);
        public void CreateSceneLayout()
        {
            if(Application.isPlaying || HasSceneLayout)throw new System.InvalidOperationException("Populate an empty farm in Edit Mode.");
            eyes = Camera.main;
            eyes.fieldOfView = 67; eyes.nearClipPlane = .04f;
            yard = gameObject.AddComponent<Farmyard>(); yard.Construct(fieldMaterial);
            yard.Cart.Creak=gateClack;
            visitedMeadows=new bool[Field.Meadows.Parcels.Length+1];
            yard.Paintbox.LightScene(eyes,RenderSettings.sun ? RenderSettings.sun : FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(light=>light.type==LightType.Directional));
            var cameraData=eyes.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            cameraData.antialiasing=UnityEngine.Rendering.Universal.AntialiasingMode.FastApproximateAntialiasing;
            player = new GameObject("Player").transform; player.SetParent(transform,false);
            Story = new PromiseStory(this,yard,eyes,player,promiseCard,signedCard,tinSound,paperSound,bucketSound);
            player.position = Story.Spawn;
            motor = player.gameObject.AddComponent<CharacterController>();
            motor.height = 1.65f; motor.center = Vector3.up*.825f; motor.radius = .25f; motor.stepOffset = .18f;
            eyes.transform.SetParent(player,false); eyes.transform.localPosition = Vector3.up*1.48f;
            eyes.transform.localRotation = Quaternion.Euler(pitch,0,0);
            yard.Tools.AttachToCamera(eyes.transform,yard.Paintbox.Get(Pigment.Ochre),yard.Paintbox.Get(Pigment.Serge));
            Feedback = gameObject.AddComponent<HarvestFeedback>();
            Feedback.Initialize(eyes,yard.Tools,rhythm,pluckSound,rakeScrape,scytheSwish);
            Sale = new SaleFeedback(Ledger,yard,Story.FarmProps,eyes,saleCoins,gateClack,pluckSound,fodderThump);
            handling=gameObject.AddComponent<AudioSource>();
            handling.playOnAwake=false;handling.volume=.29f;
            Post=new PostRoute(yard,Ledger,paperSound,saleCoins);
            Power=new PoweredHarvest(Ledger,yard,player,motor,eyes,Notify,FocusOn,DeliverCargo,gateClack);
            Lore=new ValleyLore(this,yard,eyes,Notify);
            yard.Paintbox.LetterSigns(yard.transform);
            gameObject.AddComponent<FieldJournal>().Initialize(this);
        }
#endif

        public void Resume() => SetView(resumeView);

        public void SetView(View view)
        {
            if (view == View.Pause && ScreenMode!=View.Settings) resumeView = ScreenMode;
            ScreenMode = view;
            if(view!=View.Film)yard?.GrandpaMouth?.Rest();
            if(view!=View.Field){Power?.Suspend();Lore?.PutAway();}
            rhythm.Reset();
            bool locked = view is View.Field or View.Film or View.Discovery or View.Keepsake;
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
            if(ScreenMode==View.Keepsake){
                Lore.ReadKeepsake(Time.unscaledDeltaTime,keys.fKey.wasPressedThisFrame,keys.eKey.wasPressedThisFrame,keys.escapeKey.wasPressedThisFrame);
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame)
            {
                if (ScreenMode == View.Settings) SetView(View.Pause);
                else if (ScreenMode == View.Pause) Resume();
                else if (ScreenMode == View.Journal) SetView(View.Field);
                else SetView(View.Pause);
                return;
            }
            if (ScreenMode == View.Film)
            {
                if(keys.tKey.wasPressedThisFrame)Story.AutoAdvance=!Story.AutoAdvance;
                Story.Tick(Time.unscaledDeltaTime,keys.spaceKey.wasPressedThisFrame,keys.enterKey.wasPressedThisFrame,mouse.leftButton.wasPressedThisFrame);
                return;
            }
            if (ScreenMode == View.Discovery)
            {
                if (!Feedback.RevealingLucky)
                {
                    SetView(View.Field);
                    Notify($"{lastGift} quadrifoglio · Kept for {CloverField.Recipients[(int)lastGift]}.");
                }
                return;
            }
            if (keys.tabKey.wasPressedThisFrame && ScreenMode is View.Field or View.Journal)
            {
                SetView(ScreenMode == View.Journal ? View.Field : View.Journal); return;
            }
#if UNITY_EDITOR
            if ((ScreenMode is View.Field or View.Journal) && keys.mKey.wasPressedThisFrame)
            {
                const int testCredit = 10000;
                Ledger.Credit(testCredit);
                Notify($"Test funds +{HarvestLedger.Money(testCredit)}");
            }
#endif
            if (ScreenMode != View.Field) return;
            var previousTool = Ledger.Equipped;
            if(stepDuration>0){
                if(stepFlower && stepDuration-stepElapsed<=.18f && mouse.leftButton.wasPressedThisFrame)pickOnLanding=true;
                AdvanceStep(Time.deltaTime);
                return;
            }
            if(keys.gKey.wasPressedThisFrame && Power.Mounted){
                BeginStepToHand();
                return;
            }
            if(!Power.Mounted && !Lore.Lens && previousTool!=FieldTool.Hand && keys.digit1Key.wasPressedThisFrame &&
                (Power.LuckyBrake || Field.IsQuest(target))){
                BeginStepToHand();
                return;
            }
            if(keys.vKey.wasPressedThisFrame)Lore.ToggleLens();
            if(keys.cKey.wasPressedThisFrame)Lore.Spin(Lore.Finds.Album.Count-1);
            if(!Lore.Lens && !Power.Mounted){
                if(keys.digit1Key.wasPressedThisFrame)Ledger.Equip(FieldTool.Hand);
                else if(keys.digit2Key.wasPressedThisFrame)Ledger.Equip(FieldTool.Rake);
                else if(keys.digit3Key.wasPressedThisFrame)Ledger.Equip(FieldTool.Scythe);
                else if(keys.digit4Key.wasPressedThisFrame)Ledger.Equip(FieldTool.Brush);
            }
            if(previousTool!=Ledger.Equipped){Power.EquipChanged();rhythm.Reset();}
            if(keys.qKey.wasPressedThisFrame)Power.Ignition();
            var look = mouse.delta.ReadValue() * .105f;
            bool readingPump=Power.Mounted && Farmyard.InPumpLane(player.position) && keys.eKey.isPressed &&
                !keys.wKey.isPressed && !keys.sKey.isPressed;
            bool tractor=Ledger.Equipped==FieldTool.Tractor;
            bool lookBack=tractor && mouse.rightButton.isPressed && !readingPump;
            float steer=(keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0);
            if(readingPump)look=Vector2.zero;
            if(tractor){
                if(!lookBack)driverLookYaw=Mathf.Clamp(driverLookYaw+look.x,-135,135);
            }else{
                driverLookYaw=0;
                float yaw=Power.Mounted?Mathf.Clamp(look.x,-90*Time.deltaTime,90*Time.deltaTime)+steer*68*Time.deltaTime:look.x;
                if(!readingPump)player.Rotate(0,yaw,0);
            }
            if(!lookBack)pitch=Mathf.Clamp(pitch-look.y,-80,88);
            trailerGlance=tractor?Mathf.MoveTowards(trailerGlance,lookBack?1:0,Time.deltaTime*3.8f):0;
            float headYaw=driverLookYaw;
            eyes.transform.localRotation=Quaternion.Euler(pitch,headYaw,0);
            if(trailerGlance>0){
                var toward=player.InverseTransformDirection(Power.TrailerBedPosition+Vector3.up*.37f-eyes.transform.position);
                // Use the nearer shoulder and keep the turn continuous if the tongue crosses centre.
                float yaw=Mathf.Repeat(Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg,360);
                if(driverLookYaw<0)yaw-=360;
                float tilt=-Mathf.Atan2(toward.y,new Vector2(toward.x,toward.z).magnitude)*Mathf.Rad2Deg;
                float glance=Mathf.SmoothStep(0,1,trailerGlance);
                headYaw=Mathf.Lerp(driverLookYaw,yaw,glance);
                eyes.transform.localRotation=Quaternion.Euler(Mathf.Lerp(pitch,tilt,glance),headYaw,0);
            }
            if(tractor)Power.PoseDriverEyes(pitch*(1-trailerGlance),headYaw);
            float previousGlance=pumpGlance;
            pumpGlance=Power.Mounted?Mathf.MoveTowards(pumpGlance,readingPump?1:0,Time.deltaTime*3.6f):0;
            if(pumpGlance>0 || previousGlance>0)eyes.fieldOfView=Mathf.Lerp(tractor?PoweredHarvest.DriverFov:67,39,Mathf.SmoothStep(0,1,pumpGlance));
            if(pumpGlance>0){
                var toward=Farmyard.PumpIsland+Vector3.up*1.57f-eyes.transform.position;
                eyes.transform.rotation=Quaternion.Slerp(eyes.transform.rotation,Quaternion.LookRotation(toward),Mathf.SmoothStep(0,1,pumpGlance));
            }
            var movement = new Vector2(steer,(keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
            if(Power.Mounted)movement.x=0;
            var direction = Vector2.ClampMagnitude(movement,1);
            float haul=1+Ledger.Level(Upgrade.Hauling)*.16f;
            yard.Cart.HaulFactor=haul;yard.Cart.Capacity=Ledger.CartCapacity;
            var speed=Power.Mounted ? Power.DriveSpeed : PushingCart ? 2.9f*haul :
                (keys.leftShiftKey.isPressed?5.6f:3.6f)*Ledger.Size(Upgrade.Stride)/100f;
            float dt=Time.deltaTime;
            bool grounded=motor.isGrounded;
            bool jump=grounded && !Power.Mounted && !PushingCart && keys.spaceKey.wasPressedThisFrame;
            if(Power.Mounted)verticalSpeed=Mathf.Min(0,verticalSpeed);
            if(grounded)verticalSpeed=jump?Mathf.Sqrt(2*Gravity*JumpHeight):-2f;
            float startSpeed=verticalSpeed;
            if(jump || !grounded)verticalSpeed-=Gravity*dt;
            float fallSpeed=(startSpeed+verticalSpeed)*.5f;
            if(tractor)Power.DriveTractor(direction.y,steer,fallSpeed,dt);
            else{
                var travel=player.TransformDirection(new Vector3(direction.x,0,direction.y))*speed;
                var contact=motor.Move((travel+Vector3.up*fallSpeed)*dt);
                if((contact&CollisionFlags.Above)!=0 && verticalSpeed>0)verticalSpeed=0;
            }
            yard.Cart.Follow(player,Time.deltaTime);
            Lore.Tick(Time.deltaTime);
            UpdateAim();
            Power.Tick(Time.deltaTime,(tractor?keys.spaceKey.isPressed:mouse.leftButton.isPressed) && !PushingCart,keys.eKey.isPressed,keys.leftShiftKey.isPressed,keys.rKey.isPressed,player.eulerAngles.y);
            if (keys.fKey.wasPressedThisFrame && !Power.Mounted && Ledger.OwnsCart && (aimedCart || PushingCart))
            {
                yard.Cart.TogglePush();handling.PlayOneShot(gateClack,.65f);
                Notify(PushingCart?"Pushing cart. Press F to park.":"Cart parked.");
                rhythm.Reset();
                UpdateAim();
            }
            else if (keys.eKey.wasPressedThisFrame) Interact();
            else if (!Lore.Lens && !Power.Powered && !PushingCart && (mouse.leftButton.wasPressedThisFrame ||
                Ledger.Equipped==FieldTool.Hand && mouse.leftButton.isPressed && target && !Field.IsQuest(target)))
            {
                if (target) Harvest();
                else rhythm.Reset();
            }
        }

        void LateUpdate()
        {
            Sale.PourCargo(Power.UnloadProgress,Power.CargoOutlet);
            if(ScreenMode==View.Field && Time.time-grandpaLineAt<5)yard.GrandpaMouth.Present(Time.time-grandpaLineAt);
            Post.PresentSpeech(ScreenMode==View.Field);
            yard.GrandpaFace.Present(Time.time,Time.deltaTime,yard.GrandpaMouth.Delivering);
            if (ScreenMode is View.Field or View.Discovery || Story.Film==StoryFilm.Supper && ScreenMode==View.Film)
                Sale.Tick(Time.deltaTime);
            bool showTool=ScreenMode==View.Field || ScreenMode==View.Discovery && rhythm.Age(Time.time)<ToolRhythm.Open;
            Power.Present(ScreenMode==View.Field && !PushingCart && !Sale.HoldingBasket);
            Field.Draw(eyes.transform.position);
            if(ScreenMode==View.Keepsake && Lore.HasItemInHand)Lore.PresentReadingHand();
            else yard.Tools.Present(Power.Powered?FieldTool.Hand:Ledger.Equipped,showTool && !Lore.Lens && !Power.Powered && !PushingCart && !Sale.HoldingBasket,rhythm);
            if(stepDuration>0 && !stepFromRig){
                float lower=Mathf.SmoothStep(0,1,stepElapsed/stepDuration);
                if(Ledger.Equipped==FieldTool.Brush)Power.LowerBrush(lower);
                else yard.Tools.LowerForPicking(lower);
            }
            Feedback.Present();
            if(ScreenMode==View.Field){
                UpdateMeadow();PreviewStroke();UpdateBearing();
                if(announcedQuota<Field.Meadows.Parcels.Length && Field.GateReady(announcedQuota)){
                    var parcel=Field.Meadows.Parcels[announcedQuota++];
                    if(!parcel.IsOpen)Notify(parcel.Name+" is ready. Open its gate with E. See the field map in Tab.");
                }
            }
            else StrokeMarks.Clear();
        }

        readonly int[] quarters=new int[7];
        float milestoneUntil;
        int milestoneField=-1,previousTotal=-1;
        internal int MeadowMilestone=>activeMeadow==milestoneField && activeMeadow>=0 && Time.time<milestoneUntil?quarters[activeMeadow]*25:0;
        void UpdateMeadow()
        {
            var pos=new Vector2(player.position.x,player.position.z);
            int meadow=-1;
            if(Mathf.Abs(pos.x)<=yard.Plot.localScale.x*.5f && Mathf.Abs(pos.y)<=yard.Plot.localScale.z*.5f)meadow=0;
            else{
                var plots=Field.Meadows.Parcels;
                for(int i=0;i<plots.Length;i++)
                    if(plots[i].IsOpen && plots[i].Bounds.Contains(pos)){meadow=i+1;break;}
            }
            if(previousTotal!=Field.Harvested){
                previousTotal=Field.Harvested;
                for(int i=0;i<quarters.Length;i++){
                    var plot=i==0?null:Field.Meadows.Parcels[i-1];
                    int quarter=(plot==null?Field.StarterCut:plot.Harvested)*4/(plot==null?CloverField.StarterCount:plot.Count);
                    if(quarter<=quarters[i])continue;
                    quarters[i]=quarter;milestoneField=i;milestoneUntil=Time.time+2.5f;
                }
            }
            if(meadow==activeMeadow){revealTime=Mathf.Max(0,revealTime-Time.deltaTime);return;}
            activeMeadow=meadow;revealTime=0;
            if(meadow>=0 && !visitedMeadows[meadow]){
                visitedMeadows[meadow]=true;revealTime=3.2f;
            }
        }

        void Interact()
        {
            if(aimedGate){
                if(aimedGate.Open()){handling.PlayOneShot(gateClack);Notify(aimedGate.Prompt);}
                UpdateAim();return;
            }
            if(aimedDish && Beside(aimedDish)){Sell();UpdateAim();return;}
            if(Lore.Use()){UpdateAim();return;}
            if(Post.Interact()){Lore.AfterPost();UpdateAim();return;}
            bool boarding=Power.Station==FarmStation.Tractor && !Power.Mounted;
            if(Power.Interact()){
                if(boarding && Power.Mounted){
                    driverLookYaw=0;pitch=16;trailerGlance=0;
                    Power.PoseDriverEyes(pitch,0);
                    eyes.transform.localRotation=Quaternion.Euler(pitch,0,0);
                }
                UpdateAim();return;
            }
            if (!Story.Done && Story.HasKeepsake && Story.MetGrandpa && Story.AtBench)
                StartConversation(StoryFilm.Housewarming);
            else if (!Story.MetGrandpa && FarmerDistance < 2.35f)
                StartConversation(StoryFilm.Grandpa);
            else if (aimedCart)
            {
                if (!Ledger.OwnsCart)
                {
                    if (Ledger.BuyCart()){handling.PlayOneShot(saleCoins);Notify("Cart purchased. Press F to push it.");}
                }
                else if (BesideDish && CartAtSale) Sell();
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
                else {handling.PlayOneShot(saleCoins);yard.Tools.LiftFromStand(tool);}
                rhythm.Reset();
                Power.EquipChanged();Notify($"{HarvestLedger.ToolName(tool)} equipped.");
                UpdateAim();
            }

        }

        internal void StartConversation(StoryFilm film)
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
            if (BesideDish && CartAtSale && SaleCount > 0)
                return $"E · Sell {SaleCount} for {HarvestLedger.Money(SaleCount)}     {use}";
            int transfer = Mathf.Min(Ledger.Stems, Ledger.CartCapacity - Ledger.CartLoad);
            if(transfer==0 && Ledger.CartLoad>=Ledger.CartCapacity)return $"Cart full   ·   Take it to the rabbit farm     {use}";
            return transfer > 0 ? $"E · Load {transfer} into cart     {use}" : $"Cart {Ledger.CartLoad}/{Ledger.CartCapacity}     {use}";
        }

        void UpdateAim()
        {
            showStroke=false;
            Post.AimAt(null);Lore.Look(null);
            Power.Station=FarmStation.None;
            AtGrandpa=false;
            target = null;
            aimedTool = null;
            aimedCart = false;aimedDish=null;
            aimedGate=null;
            var sight = new Ray(eyes.transform.position,eyes.transform.forward);
            float reach = Ledger.HarvestReach;
            if (Physics.Raycast(sight, out var hit, Mathf.Max(reach, PurchaseReach), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if(hit.distance<=PurchaseReach){
                    AtGrandpa=hit.transform.IsChildOf(yard.Grandpa) || (FarmerDistance<2.35f && (hit.point-yard.Grandpa.position-Vector3.up).sqrMagnitude<1.6f);
                    if(hit.transform==yard.Dish || hit.transform==yard.FoldDish)aimedDish=hit.transform;
                    aimedGate=hit.collider.GetComponentInParent<MeadowGate>();
                    Power.Station=Power.Hit(hit.transform);
                    if(!Power.Mounted){Post.AimAt(hit.collider);Lore.Look(hit.collider);}
                }
                if (hit.distance <= PurchaseReach && hit.transform.IsChildOf(yard.Cart.transform)) aimedCart = true;
                else if (hit.distance <= PurchaseReach && yard.Tools.TryGetOffer(hit.collider, out var tool))
                    aimedTool = tool;
                else if (hit.distance <= reach)
                {
                    if(Story.MetGrandpa && hit.transform==Story.FarmProps.PracticeStem)target=hit.transform;
                    else if (yard.Field.Contains(hit.transform)) target = hit.transform;
                    else if(hit.transform==yard.Plot || hit.transform==yard.Ground)
                        target=Field.AimAt(hit.point,eyes.transform.position,reach,Ledger.Equipped!=FieldTool.Hand);
                }
            }
            if(Power.Mounted && Farmyard.InPumpLane(player.position))Power.Station=FarmStation.Pump;
            string machinery=Power.Prompt(Keyboard.current!=null && Keyboard.current.leftShiftKey.isPressed);
            if(aimedGate)Prompt=aimedGate.Prompt;
            else if(aimedDish && Beside(aimedDish))Prompt=SaleCount>0?$"E · Feed {SaleCount:N0} clovers   +{HarvestLedger.Money(SaleCount)}":
                aimedDish==yard.FoldDish?"Grandpa’s feeding dish · Bring clover here":"Rabbits’ feeding dish · Bring clover here";
            else if(Lore.Prompt is string lorePrompt)Prompt=lorePrompt;
            else if(Post.Prompt is string routePrompt)Prompt=routePrompt;
            else if(machinery.Length>0)Prompt=machinery;
            else if (!Story.Done && Story.HasKeepsake && Story.MetGrandpa && Story.AtBench) Prompt = "E  ·  Tuck the clover into the card";
            else if (!Story.MetGrandpa && FarmerDistance < 2.35f) Prompt = "E  ·  Talk to Grandpa";
            else if (aimedCart) Prompt = CartPrompt();
            else if (!Power.Mounted && aimedTool is FieldTool offer) Prompt = OfferPrompt(offer);
            else if (PushingCart) Prompt = "F · Park cart";
            else if(Lore.Lens)Prompt="V · Lower sight clover";
            else if(target && target==Story.FarmProps.PracticeStem)Prompt=Ledger.Equipped!=FieldTool.Hand?"1 · Use your hand":Ledger.Stems>=Ledger.Capacity?"Basket full · Feed the rabbit first":"Click · Pick Grandpa’s sample";
            else if (target && Field.IsQuest(target)) Prompt = Ledger.Equipped==FieldTool.Hand?$"Click · Pick the {Field.GiftOf(target).ToString().ToLowerInvariant()} quadrifoglio":Power.Mounted?"G · Step down to pick the four-leaf clover":"1 · Pick the four-leaf clover by hand";
            else if (Power.LuckyBrake) Prompt=Power.Mounted?"G · Step down and pick the clover":"1 · Pick the clover by hand";
            else if (Power.Powered){
                if(Power.Reserve<=0)Prompt=Power.CanPour?"Hold R · Refill from your can":"Tank empty   ·   Get petrol from the pump";
                else if(Ledger.Space(Ledger.Equipped)<=0)Prompt=Power.Mounted?"Load full   ·   Follow the lane to the rabbit farm":Ledger.OwnsCart?"Basket full   ·   Load your cart or fill the rabbits’ dish":"Basket full   ·   Visit the rabbits’ dish";
                else if(!Power.Running)Prompt="Q · Start engine";
                else Prompt=target && !Power.Cutting?"Hold click · Cut while moving":"";
            }
            else if(target && Field.IsPractice(target)){showStroke=true;Prompt="Click · Practice stroke";}
            else if (target && Ledger.Stems < Ledger.Capacity){
                showStroke=true;Prompt = Ledger.Equipped switch {
                    FieldTool.Rake => "Click  ·  Rake the row",
                    FieldTool.Scythe => "Click  ·  Cut a swath",
                    _ => "Hold click  ·  Pick clover"
                };
            }
            else if (FarmerDistance < 2.35f) Prompt = "Grandpa’s feeding dish · $0.01 per stem";
            else Prompt = Ledger.Stems == Ledger.Capacity ? "Basket full  ·  Return to the feeding dish" : "";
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
            else if(GuidedPlot==-2){
                name="Rabbit farm";point=yard.FeedingWaypoint(player.position,Power.Mounted?player.forward:Vector3.zero);
                if(Beside(yard.Dish) || Power.ByBay){GuidedPlot=0;Notify("Rabbit farm · Unload at the feeding dish.");}
            }
            else if(GuidedPlot==-3){
                name="Grandpa’s dish";point=yard.FoldDish.position;
                if(Beside(yard.FoldDish)){GuidedPlot=0;Notify("Grandpa’s dish · Look at the bowl and press E.");}
            }
            else if(GuidedPlot==-1){
                name="Petrol lane";point=Farmyard.PumpLane;
                if(Farmyard.InPumpLane(player.position)){GuidedPlot=0;Notify("Petrol lane · Hold E to refuel.");}
            }
            else if(GuidedPlot>0){
                var parcel=GuidedPlot==1?null:Field.Meadows.Parcels[GuidedPlot-2];
                name=parcel==null?"Prato dei Conigli":parcel.Name;
                point=parcel==null?Vector3.zero:parcel.Entrance;
                if(Vector3.Distance(player.position,point)<2.5f){Notify("Arrived at "+name);GuidedPlot=0;}
            }
            else if(!Story.Done && Story.HasKeepsake && Story.MetGrandpa){name="Treehouse";point=Story.Spawn;}
            else if(Power.Mounted && Ledger.Cargo(Ledger.Equipped)>0 || PushingCart && Ledger.CartLoad>0 || Ledger.Stems>0 && (!Story.FirstDelivery || Ledger.Stems==Ledger.Capacity)){
                if(!Power.Mounted && NearbyDish==yard.FoldDish){name="Grandpa’s dish";point=yard.FoldDish.position;}
                else{name="Rabbit farm";point=yard.FeedingWaypoint(player.position,Power.Mounted?player.forward:Vector3.zero);}
            }
            else if(!Story.MetGrandpa){name="Grandpa";point=yard.Counter;}
            else {Bearing=Field.Meadows.At(player.position)?.Name ?? "Farm lanes";return;}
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
            Sale.Begin(hand,cart,payment,first,dish:NearbyDish);
            if (first) StartConversation(StoryFilm.Supper);
            else UpdateAim();
        }

        CloverField.Gift lastGift;
        void Harvest()
        {
            bool hand=Ledger.Equipped==FieldTool.Hand;
            if(hand && Time.time-lastHandPick<Ledger.Size(Upgrade.QuickPicking)/100f)return;
            bool linked = BeatReady;
            bool lesson=target==Story.FarmProps.PracticeStem;
            bool found=false;
            if(lesson){
                if(!hand || !Ledger.StoreStem())return;
                picked.Clear();picked.Add(target);target.gameObject.SetActive(false);
                StartCoroutine(PerkRabbit());
            }else found = yard.Field.Pick(target, eyes.transform.position, player.forward, Ledger, picked, linked ? 2 : 0);
            if (picked.Count == 0) { rhythm.Reset(); return; }
            if(hand)lastHandPick=Time.time;
            rhythm.Record(Time.time, Ledger.Equipped, Ledger.RhythmLevel, linked);
            rhythm.HandTempo=hand?Mathf.Clamp(60f/Ledger.Size(Upgrade.QuickPicking),1,2.4f):1;
            yard.Tools.Begin(picked,player.forward,rhythm,linked);
            if (linked) Notify("On beat!");
            Feedback.Show(picked,found?target:null);
            if (found)
            {
                lastGift=Field.GiftOf(target);
                if(lastGift==CloverField.Gift.Gold)Story.KeepClover();
                if(lastGift==CloverField.Gift.Green)Lore.RecordGreen(target);

                SetView(View.Discovery);
            }
            else if(!Field.IsPractice(target) && Story.TeachFullBasket()) Notify("Basket full. Visit the rabbits’ dish, or train Basket in Skills (Tab).");
            UpdateAim();
        }

        System.Collections.IEnumerator PerkRabbit(){
            var ears=yard.FoldRabbit.GetComponentsInChildren<Transform>().Where(t=>t.name=="Ear").ToArray();
            var rest=ears.Select(t=>t.localRotation).ToArray();
            for(float t=0;t<.55f;t+=Time.deltaTime){
                for(int i=0;i<ears.Length;i++)ears[i].localRotation=rest[i]*Quaternion.Euler(-24*Mathf.Sin(t/.55f*Mathf.PI),0,0);
                yield return null;
            }
            for(int i=0;i<ears.Length;i++)ears[i].localRotation=rest[i];
        }

        public void Buy(Upgrade item)
        {
            if (!Ledger.Buy(item)) return;
            if(item==Upgrade.Basket)Sale.BindBasket(Ledger.Level(item));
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

        internal void SayGrandpa(string line)
        {
            grandpaLineAt=Time.time;GrandpaLine="Nonno Enzo: "+line;yard.GrandpaMouth.BeginLine(line,5);
            if(paperSound)handling.PlayOneShot(paperSound);
        }
        internal void FastenRivet(){if(gateClack)handling.PlayOneShot(gateClack,.78f);}
        internal void PaperRustle(){if(paperSound)handling.PlayOneShot(paperSound,.74f);}
        internal void CoinChime(){if(saleCoins)handling.PlayOneShot(saleCoins,.75f);}
        internal void SpecimenPluck(){if(pluckSound)handling.PlayOneShot(pluckSound,.85f);}
        internal void RarePayment(int cents)
        {
            CoinChime();
            Notify("Grandpa paid "+HarvestLedger.Money(cents)+" for the specimen.");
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
        void OnDestroy() { if(!sessionStarted)return; Story?.ReleasePhotoMesh(); Lore?.Dispose(); Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
}
