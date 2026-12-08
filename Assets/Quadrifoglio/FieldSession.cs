using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
        readonly List<Transform> picked = new(5);
        public HarvestFeedback Feedback { get; private set; }
        Farmyard yard;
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
            eyes.clearFlags = CameraClearFlags.SolidColor; eyes.backgroundColor = new Color(.72f,.72f,.72f);
            eyes.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            eyes.fieldOfView = 67; eyes.nearClipPlane = .04f;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.68f,.68f,.68f);
            var light = FindFirstObjectByType<Light>();
            if (light) { light.useColorTemperature = false; light.color = Color.white; light.intensity = 1.15f; }
            yard = gameObject.AddComponent<Farmyard>(); yard.Construct(fieldMaterial);
            player = new GameObject("Player").transform; player.SetParent(transform,false);
            Story = new PromiseStory(this,yard,eyes,player,promiseCard,signedCard,tinSound,paperSound,bucketSound);
            player.position = Story.Spawn;
            motor = player.gameObject.AddComponent<CharacterController>();
            motor.height = 1.65f; motor.center = Vector3.up*.825f; motor.radius = .25f; motor.stepOffset = .18f;
            eyes.transform.SetParent(player,false); eyes.transform.localPosition = Vector3.up*1.48f;
            eyes.transform.localRotation = Quaternion.Euler(pitch,0,0);
            yard.Tools.AttachToCamera(eyes.transform,yard.Paint(new Color(.59f,.48f,.38f)));
            Feedback = gameObject.AddComponent<HarvestFeedback>();
            Feedback.Initialize(eyes,yard.Tools,rhythm,pluckSound,rakeScrape,scytheSwish);
            Sale = new SaleFeedback(Ledger,yard,Story.FarmProps,eyes,saleCoins,gateClack,pluckSound,fodderThump);
            gameObject.AddComponent<FieldJournal>().Initialize(this);
            Story.Begin(StoryFilm.Homecoming);
        }

        public void Resume() => SetView(resumeView);

        public void SetView(View view)
        {
            if (view == View.Pause) resumeView = ScreenMode;
            ScreenMode = view;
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
            if (keys.digit1Key.wasPressedThisFrame) Ledger.Equip(FieldTool.Hand);
            else if (keys.digit2Key.wasPressedThisFrame) Ledger.Equip(FieldTool.Rake);
            else if (keys.digit3Key.wasPressedThisFrame) Ledger.Equip(FieldTool.Scythe);
            if (previousTool != Ledger.Equipped) rhythm.Reset();
            var look = mouse.delta.ReadValue() * .105f;
            player.Rotate(0,look.x,0); pitch = Mathf.Clamp(pitch-look.y,-80,88);
            eyes.transform.localRotation = Quaternion.Euler(pitch,0,0);
            var movement = new Vector2((keys.dKey.isPressed?1:0)-(keys.aKey.isPressed?1:0),(keys.wKey.isPressed?1:0)-(keys.sKey.isPressed?1:0));
            var direction = Vector2.ClampMagnitude(movement,1);
            var speed = PushingCart ? 2.9f : keys.leftShiftKey.isPressed ? 5.6f : 3.6f;
            verticalSpeed = motor.isGrounded ? -2 : verticalSpeed - 18*Time.deltaTime;
            motor.Move((player.TransformDirection(new Vector3(direction.x,0,direction.y))*speed + Vector3.up*verticalSpeed)*Time.deltaTime);
            yard.Cart.Follow(player,Time.deltaTime);
            UpdateAim();
            if (keys.fKey.wasPressedThisFrame && Ledger.OwnsCart && (aimedCart || PushingCart))
            {
                yard.Cart.TogglePush();
                rhythm.Reset();
                UpdateAim();
            }
            else if (keys.eKey.wasPressedThisFrame) Interact();
            else if (mouse.leftButton.wasPressedThisFrame && !PushingCart)
            {
                if (target) Harvest();
                else rhythm.Reset();
            }
        }

        void LateUpdate()
        {
            if (ScreenMode is View.Field or View.Discovery || Story.Film==StoryFilm.Supper && ScreenMode==View.Film)
                Sale.Tick(Time.deltaTime);
            bool showTool=ScreenMode==View.Field || ScreenMode==View.Discovery && rhythm.Age(Time.time)<ToolRhythm.Open;
            yard.Tools.Present(Ledger.Equipped,showTool && !PushingCart && !Sale.HoldingBasket,rhythm);
            Feedback.Present();
        }

        void Interact()
        {
            if (Story.HasKeepsake && Story.MetGrandpa && Story.AtBench)
                StartConversation(StoryFilm.Housewarming);
            else if (!Story.MetGrandpa && FarmerDistance < 2.35f)
                StartConversation(StoryFilm.Grandpa);
            else if (aimedCart)
            {
                if (!Ledger.OwnsCart)
                {
                    if (Ledger.BuyCart()) Notify("Cart purchased. Press F to push it.");
                }
                else if (FarmerDistance < 2.35f && CartAtSale) Sell();
                else if (Ledger.LoadCart() > 0) yard.Cart.ShowLoad(Ledger.CartLoad);
                UpdateAim();
            }
            else if (aimedTool is FieldTool tool)
            {
                if (Ledger.Owns(tool)) Ledger.Equip(tool);
                else if (!Ledger.BuyTool(tool)) return;
                rhythm.Reset();
                Notify($"{HarvestLedger.ToolName(tool)} equipped.");
                UpdateAim();
            }
            else if (FarmerDistance < 2.35f) Sell();
        }

        void StartConversation(StoryFilm film)
        {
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
            int transfer = Mathf.Min(Ledger.Stems, HarvestLedger.CartCapacity - Ledger.CartLoad);
            return transfer > 0 ? $"E · Load {transfer} into cart     {use}" : $"Cart {Ledger.CartLoad}/{HarvestLedger.CartCapacity}     {use}";
        }

        void UpdateAim()
        {
            target = null;
            aimedTool = null;
            aimedCart = false;
            var sight = new Ray(eyes.transform.position,eyes.transform.forward);
            float reach = Ledger.HarvestReach;
            if (Physics.Raycast(sight, out var hit, Mathf.Max(reach, PurchaseReach), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if (hit.distance <= PurchaseReach && hit.transform.IsChildOf(yard.Cart.transform)) aimedCart = true;
                else if (hit.distance <= PurchaseReach && yard.Tools.TryGetOffer(hit.collider, out var tool))
                    aimedTool = tool;
                else if (hit.distance <= reach)
                {
                    if (yard.Field.Contains(hit.transform)) target = hit.transform;
                    else if (Ledger.Equipped != FieldTool.Hand && hit.transform == yard.Plot)
                        target = yard.Field.NearestToGroundHit(hit.point, eyes.transform.position, reach);
                }
            }
            if (Story.HasKeepsake && Story.MetGrandpa && Story.AtBench) Prompt = "E  ·  Tuck the clover into the card";
            else if (!Story.MetGrandpa && FarmerDistance < 2.35f) Prompt = "E  ·  Talk to Grandpa";
            else if (aimedCart) Prompt = CartPrompt();
            else if (aimedTool is FieldTool offer) Prompt = OfferPrompt(offer);
            else if (FarmerDistance < 2.35f && SaleCount > 0) Prompt = $"E · Sell {SaleCount} for {HarvestLedger.Money(SaleCount)}";
            else if (PushingCart) Prompt = "F · Park cart";
            else if (target == yard.Field.Lucky) Prompt = "Click  ·  Pick the four-leaf clover";
            else if (target && Ledger.Stems < Ledger.Capacity)
                Prompt = Ledger.Equipped switch {
                    FieldTool.Rake => "Click  ·  Rake the row",
                    FieldTool.Scythe => "Click  ·  Cut a swath",
                    _ => "Click  ·  Pick clover"
                };
            else if (FarmerDistance < 2.35f) Prompt = "The farmer pays $0.01 per stem";
            else Prompt = Ledger.Stems == Ledger.Capacity ? "Basket full  ·  Return to the farmer" : "";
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
            Notify(item switch {
                Upgrade.Hand => $"Pick up to {Ledger.Hand} stems by hand.",
                Upgrade.Basket => $"Your basket now holds {Ledger.Capacity} stems.",
                Upgrade.Rhythm => Ledger.RhythmLevel == 1 ? "You can now link two swings." : "Keep swinging on beat to continue the chain.",
                Upgrade.Rake or Upgrade.Scythe => $"{HarvestLedger.SkillName(item)} upgraded to level {Ledger.Level(item)}/{Ledger.MaxLevel(item)}.",
                _ => $"You can now reach {HarvestLedger.Quantity(item, Ledger.Size(item))}."
            });
        }

        void Notify(string message) { notice = message; noticeUntil = Time.time + 3; }
        void OnApplicationFocus(bool focus) { if (!focus && player && (ScreenMode is View.Field or View.Film or View.Discovery)) SetView(View.Pause); }
        void OnDestroy() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
}
