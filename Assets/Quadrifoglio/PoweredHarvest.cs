using UnityEngine;

namespace Quadrifoglio
{
    [System.Serializable]
    public sealed class PoweredHarvest
    {
        PoweredHarvest(){}

        HarvestLedger ledger;
        [SerializeField] Farmyard yard;
        [SerializeField] MachineYard shop;
        [SerializeField] Transform player;
        [SerializeField] CharacterController controller;
        [SerializeField] Camera eyes;
        [SerializeField] AudioSource motor;
        readonly AudioClip loop;
        [SerializeField] AudioSource register;
        [SerializeField] AudioClip tick;
        float cropLoad;
        System.Action<string> notify;
        FieldTool current;
        public FarmStation Station {get;set;}
        public bool Running {get;private set;}
        public bool Cutting {get;private set;}
        public bool CabVehicle=>current is FieldTool.Tractor or FieldTool.Combine;
        internal string CutControl=>CabVehicle?"Hold Space":"Hold click";
        internal string CutHint=>CabVehicle?"Hold {Jump}":"Hold {Harvest}";
        public bool Mounted=>current==FieldTool.Mower || CabVehicle;
        float UnloadSeconds=>current==FieldTool.Combine?5f:current==FieldTool.Tractor?ledger.Size(Upgrade.Unload):1.4f;
        public bool Powered=>HarvestLedger.IsPowered(current);
        public bool Unloading=>unload>0;
        public float Reserve=>Powered ? ledger.Fuel(current)/HarvestLedger.Tank(current) : 0;
        public float UnloadProgress=>Mathf.Clamp01(unload/UnloadSeconds);
        public bool CanPour=>Powered && CanAccess && ledger.CanFuel>0 && Reserve<.99999f;
        public Vector3 DeliveryBay=>yard.Dish.position;
        public Vector3 CargoOutlet=>current==FieldTool.Combine?shop.combine.Outlet.position:current==FieldTool.Tractor?shop.TrailerLip:player.position+Vector3.up*.55f;
        public bool LuckyBrake=>luckyBrake;
        float litresAtPump,steering,tractorSpeed;
        Pose driveStart,previousCut;
        bool hasCutStart;
        internal const float SteeringLock=28f;
        const float Wheelbase=1.49f; // Front axle at +0.91 m, rear axle at -0.58 m.
        int spentAtPump;
        public int SpentAtPump=>spentAtPump;
        bool fillCanLast;
        bool PumpCan(bool shift)=>CanAccess && (shift || !Powered);
        public float PumpLevel(bool shift)=>PumpCan(shift)?ledger.CanFuel/HarvestLedger.CanCapacity:Reserve;
        public bool CanOnRack {get;private set;}
        float cycle,stemsDue,sweep,previousYaw,turnTime=-10,unload,pumpCredit,pumpHold;
        System.Action<Vector3> focus;
        System.Action<int> delivered;
        bool luckyBrake;
        public string Status
        {
            get{
                if(!Powered)return "";
                var t=current;
                string cargo=Mounted?$"   ·   Load {ledger.Cargo(t):N0}/{ledger.CargoMax(t):N0}":"";
                string state=Reserve<=0?"EMPTY":Reserve<=.12f?"RESERVE":Running?(Cutting?"Cutting":"Idle"):"Off";
                if(t==FieldTool.Tractor || Station==FarmStation.Pump)return $"{HarvestLedger.ToolName(t)}   ·   {state}{cargo}";
                return $"{HarvestLedger.ToolName(t)}   ·   {state}   ·   {ledger.Fuel(t):0.00}/{HarvestLedger.Tank(t):0.#} L{cargo}";
            }
        }
        public PoweredHarvest(HarvestLedger ledger,Farmyard yard,Transform player,CharacterController controller,Camera eyes,System.Action<string> notify,System.Action<Vector3> focus,System.Action<int> delivered,AudioClip registerSound=null)
        {
            this.focus=focus;this.delivered=delivered;this.ledger=ledger;this.yard=yard;this.player=player;this.controller=controller;this.eyes=eyes;this.notify=notify;
            shop=new MachineYard(yard,eyes.transform);shop.DisableHeldColliders();
            tick=registerSound;
            var meter=new GameObject("Pump register clicks");meter.transform.SetParent(yard.transform,false);
            meter.transform.position=Farmyard.PumpIsland+Vector3.up;
            register=meter.AddComponent<AudioSource>();register.playOnAwake=false;register.spatialBlend=1;register.minDistance=2.5f;
            motor=player.gameObject.AddComponent<AudioSource>();motor.playOnAwake=false;motor.loop=true;motor.volume=0;
            int hz=22050;var samples=new float[hz];float filter=0;
            var noise=new System.Random(39);
            for(int i=0;i<hz;i++){float t=i/(float)hz;filter=.89f*filter+.11f*((float)noise.NextDouble()*2-1);
                samples[i]=(.32f*Mathf.Sin(t*2*Mathf.PI*48)+.17f*Mathf.Sin(t*2*Mathf.PI*96)+filter*.9f)*(.64f+.36f*Mathf.Cos(t*2*Mathf.PI*12));}
            loop=AudioClip.Create("Petrol engine",hz,1,hz,false);loop.SetData(samples,0);motor.clip=loop;
        }
        public void Dispose(){shop.Dispose();if(loop)Object.Destroy(loop);}
        internal void Bind(HarvestLedger inventory,System.Action<string> message,System.Action<Vector3> look,System.Action<int> unload){
            ledger=inventory;notify=message;focus=look;delivered=unload;
        }
        public void Suspend(){hasCutStart=false;tractorSpeed=0;Cutting=false;cycle=stemsDue=pumpCredit=pumpHold=0;spentAtPump=0;motor.Pause();}
        public FarmStation Hit(Transform hit)=>shop.Hit(hit);
        // Lean over the column as the driver looks down. The seat and wheel keep their world positions.
        internal const float DriverFov=72;
        internal void PoseDriverEyes(float pitch,float yaw)
        {
            float lean = Mathf.Sin(Mathf.Clamp(pitch, 0, 90)*Mathf.Deg2Rad);
            eyes.transform.localPosition = DriverOffset + new Vector3(-.04f,1.99f,-.60f) + Quaternion.Euler(0,yaw,0)*Vector3.forward*(.12f+.33f*lean);
        }
        internal Vector3 DriverOffset=>current==FieldTool.Combine?CombineHarvester.CabOffset:Vector3.zero;
        internal Transform SteeringWheel => current==FieldTool.Combine?shop.combine.Handwheel:shop.SteeringWheel;
        public Vector3 TrailerBedPosition=>shop.TrailerBedPosition;
        public bool ByBay{
            get{
                var d=CargoOutlet-DeliveryBay;
                return Mounted && Mathf.Abs(d.y)<2 && Mathf.Abs(d.x)<2.95f && d.z>=-3.8f && d.z<=.65f;
            }
        }
        bool AtCart=>ledger.OwnsCart && Vector3.Distance(player.position,yard.Cart.transform.position)<3.8f;
        bool CanAccess=>ledger.HasCan && (!CanOnRack || AtCart);
        bool IsRig(FarmStation s)=>s is FarmStation.Brush or FarmStation.Mower or FarmStation.Tractor or FarmStation.Combine;
        FieldTool Offer=>Station switch{FarmStation.Combine=>FieldTool.Combine,FarmStation.Brush=>FieldTool.Brush,FarmStation.Mower=>FieldTool.Mower,_=>FieldTool.Tractor};
        public string Prompt(bool shift)
        {
            if(Unloading)return $"Unloading {(current==FieldTool.Combine?"hopper":current==FieldTool.Tractor?"trailer":"mower")}   {UnloadProgress:P0}";
            if(Station==FarmStation.Pump){
                if((shift || !Powered) && ledger.HasCan && !CanAccess)return "Bring the can or its cart to the pump";
                bool can=PumpCan(shift);
                if(!can && !Powered)return "Bring a petrol can or a motor tool to fill it";
                float amount=can?ledger.CanFuel:ledger.Fuel(current),max=can?HarvestLedger.CanCapacity:HarvestLedger.Tank(current);
                string container=can?"can":"tank";
                string switchCan=Powered && ledger.HasCan && !shift?"   ·   {Sprint} + {Interact} for can":"";
                if(amount>=max-.000001f)return $"{container.ToUpperInvariant()} FULL"+switchCan;
                if(ledger.Cents==0)return "Sell clover to pay for petrol";
                return $"Hold E · Fill {container}"+switchCan;}
            if(Station==FarmStation.Can)return ledger.HasCan?$"Petrol can   {ledger.CanFuel:0.00}/{HarvestLedger.CanCapacity} L":PricePrompt("4 L petrol can",HarvestLedger.CanPrice);
            if(Station==FarmStation.Rack){
                if(ledger.HasRack)return "Can rack installed";
                if(!ledger.OwnsCart || !ledger.HasCan)return "Can rack   ·   Requires the cart and a petrol can";
                return PricePrompt("cart can rack",HarvestLedger.RackPrice);}
            if(Station==FarmStation.MountedCan)return CanOnRack?"E · Carry petrol can":"E · Stow petrol can";
            if(IsRig(Station) && !Mounted){var t=Offer;return ledger.Owns(t)?$"E · Use {HarvestLedger.ToolName(t)}":PricePrompt(HarvestLedger.ToolName(t),HarvestLedger.ToolPrice(t))+"   ·   Full tank";}
            if(Mounted && ByBay && ledger.Cargo(current)>0)return $"E · Fill the rabbits’ dish   +{HarvestLedger.Money(ledger.Cargo(current))}";
            if(Mounted && (player.position-DeliveryBay).sqrMagnitude<120)
                return ledger.Cargo(current)==0?"Rabbit farm · Load empty":current==FieldTool.Tractor?"Bring the trailer tailgate beside the dish":current==FieldTool.Combine?"Bring the unloading spout beside the dish":"Pull the mower beside the dish";
            if(current==FieldTool.Mower && AtCart && ledger.Cargo(current)>0)return "E · Transfer mower load to cart";
            return "";
        }
        string PricePrompt(string name,int price)=>ledger.Cents>=price ? $"E · Buy {name}   {HarvestLedger.Money(price)}" :
            $"{name}   ·   {HarvestLedger.Money(price)}   ·   Need {HarvestLedger.Money(price-ledger.Cents)} more";
        public bool Interact()
        {
            if(Unloading || Station==FarmStation.Pump)return true;
            if(Station==FarmStation.Can || Station==FarmStation.Rack){
                bool rack=Station==FarmStation.Rack;
                if(ledger.BuyAccessory(rack)){if(rack)CanOnRack=true;shop.ShowRack(ledger.HasRack,CanOnRack);notify(rack?"Can rack fitted to your cart.":"Petrol can purchased. Fill it at the pump.");}
                else notify(rack && (!ledger.OwnsCart||!ledger.HasCan)?"Requires a cart and a petrol can.":"Check your balance or owned equipment.");return true;}
            if(Station==FarmStation.MountedCan){CanOnRack=!CanOnRack;shop.ShowRack(true,CanOnRack);return true;}
            if(IsRig(Station)&&!Mounted){
                var t=Offer;
                if(!ledger.Owns(t) && !ledger.BuyTool(t)){notify(PricePrompt(HarvestLedger.ToolName(t),HarvestLedger.ToolPrice(t)));return true;}
                if(yard.Cart.Pushing)yard.Cart.TogglePush();
                ledger.Equip(t);EquipChanged();
                if(Mounted){
                    var rig=shop.Rig(t);shop.Mount(t,true);
                    MovePlayer(rig.position,rig.rotation);
                }
                Running=ledger.Fuel(t)>0;
                notify(Running?$"{HarvestLedger.ToolName(t)} ready. {CutHint} to cut while moving.":"Tank empty. Bring petrol from the pump.");return true;
            }
            if(Mounted && ByBay && ledger.Cargo(current)>0){
                if(!Unloading){unload=.001f;Running=Cutting=false;}return true;}
            if(current==FieldTool.Mower && AtCart && ledger.Cargo(current)>0){
                int n=ledger.TransferMower();yard.Cart.ShowLoad(ledger.CartLoad);notify(n>0?$"Loaded {n:N0} clovers.":"Cart full.");return true;}
            return false;
        }
        void MovePlayer(Vector3 point,Quaternion rotation){
            controller.enabled=false;player.SetPositionAndRotation(point,rotation);controller.enabled=true;Physics.SyncTransforms();}
        internal void Park(){
            shop.Mount(current,false);
            ledger.Equip(FieldTool.Hand);
            EquipChanged();
        }
        internal void LowerBrush(float amount)=>shop.LowerBrush(amount);
        public void Leave()
        {
            if(!Mounted)return;
            var rig=shop.Rig(current);bool found=luckyBrake;
            float clearance=current==FieldTool.Combine?2.05f:1.55f;
            var exit=found ? yard.Field.Spotted.position+(rig.right+rig.forward).normalized*1.12f : rig.position+rig.right*clearance;
            MovePlayer(exit+Vector3.up*.05f,rig.rotation);
            Park();
            if(found)focus(yard.Field.Spotted.position+Vector3.up*.12f);
        }
        public void EquipChanged()
        {
            if(ledger.Equipped==current)return;
            hasCutStart=false;current=ledger.Equipped;steering=tractorSpeed=0;Running=Cutting=luckyBrake=false;cycle=stemsDue=unload=0;
            eyes.fieldOfView=CabVehicle?DriverFov:67;
            if(CabVehicle)PoseDriverEyes(0,0);
            else eyes.transform.localPosition=Vector3.up*1.48f;
            motor.Stop();previousYaw=player.eulerAngles.y;
        }
        public void Ignition(){
            if(!Powered)return;
            if(ledger.Fuel(current)<=0){notify("Tank empty. Use the pump or a petrol can.");return;}
            Running=!Running;luckyBrake=false;cycle=stemsDue=0;
        }
        bool CanCut(bool throttle) => Running && throttle && ledger.Space(current)>0 && !Unloading && !luckyBrake;
        public float DriveSpeed(bool throttle) => Unloading || luckyBrake || !Running ? 0 :
            ledger.Size(HarvestLedger.TravelSkill(current,CanCut(throttle)))/100f;
        internal float WalkingSpeedScale(bool throttle) => current==FieldTool.Brush
            ? ledger.Size(HarvestLedger.TravelSkill(current,CanCut(throttle)))/100f : 1f;
        internal static Vector3 BrushCutOffset(float sweep)=>new(sweep*.52f,0,1.05f);
        public void Tick(float dt,bool throttle,bool fill,bool canKey,bool pour,float yaw)
        {
            if(Station==FarmStation.Pump && fill){
                bool can=PumpCan(canKey);
                if(pumpHold==0 || fillCanLast!=can){pumpCredit=10;spentAtPump=0;litresAtPump=0;pumpHold=0;}
                fillCanLast=can;
                if(can || Powered && !(canKey && ledger.HasCan)){
                    float previousHold=pumpHold;pumpHold+=dt;
                    float flowing=Mathf.Max(0,pumpHold-.32f)-Mathf.Max(0,previousHold-.32f);
                    pumpCredit+=flowing*HarvestLedger.FuelPrice*1.2f;
                    int cents=(int)pumpCredit;pumpCredit-=cents;
                    int charged=ledger.FillAtPump(current,can,cents,out float deliveredLitres);
                    if(charged>0){
                        if(spentAtPump==0)shop.BeginDelivery();
                        Running=false;spentAtPump+=charged;
                        int tenth=Mathf.FloorToInt(litresAtPump*10);litresAtPump+=deliveredLitres;
                        bool fullTank=PumpLevel(canKey)>=.99999f;
                        if(tick && (fullTank || Mathf.FloorToInt(litresAtPump*10)>tenth)){
                            register.pitch=fullTank?.72f:1.65f;register.PlayOneShot(tick,fullTank?.57f:.21f);
                        }
                        shop.ShowDelivery(litresAtPump,spentAtPump);
                    }
                }
            }else{
                pumpHold=pumpCredit=spentAtPump=0;
            }
            if(!Powered){motor.Stop();return;}
            if(pour && CanPour){Running=false;ledger.Pour(current,dt*.80f);}
            if(Unloading){
                unload+=dt;if(unload>=UnloadSeconds){
                    int n=ledger.SellCargo(current);delivered(n);unload=0;}
            }
            Cutting=CanCut(throttle);
            if(Running){
                ledger.Burn(current,dt,Cutting);
                if(ledger.Fuel(current)<=0){Running=Cutting=false;notify(CanPour?"Tank empty. Hold {Refuel} to pour from your can.":"Tank empty. Bring petrol from the pump.");}}
            if(Running){
                if(!motor.isPlaying)motor.Play();
                float cough=Reserve<.12f && Mathf.Sin(Time.time*8.3f)>.84f?.36f:1;
                motor.volume=(Cutting?.30f:.14f)*cough;
                motor.pitch=(current==FieldTool.Tractor?.72f:1.14f)*(Cutting?1.64f-.30f*cropLoad:1f)*(.82f+.18f*cough);
            }else motor.Stop();
            float delta=Mathf.DeltaAngle(previousYaw,yaw);previousYaw=yaw;
            if(current==FieldTool.Brush && Cutting && Mathf.Abs(delta)>.1f){
                if(Mathf.Sign(delta)!=Mathf.Sign(sweep) && Time.time-turnTime>.19f)turnTime=Time.time;
                sweep=Mathf.MoveTowards(sweep,Mathf.Sign(delta),dt*6);}
            if(!Cutting){hasCutStart=false;cycle=stemsDue=cropLoad=0;return;}
            float rate=ledger.Size(HarvestLedger.ToolSkill(current));
            if(current==FieldTool.Brush && ledger.RhythmLevel>0 && Time.time-turnTime<.32f)rate*=1.15f;
            if(CabVehicle && !hasCutStart){
                previousCut=driveStart;
                hasCutStart=true;
            }
            cycle+=dt;stemsDue+=rate*dt;
            if(cycle<.065f)return;
            int allowed=Mathf.Min((int)stemsDue,ledger.Space(current));stemsDue-=Mathf.Floor(stemsDue);cycle=0;
            float width=current==FieldTool.Brush?.76f:current==FieldTool.Mower?1.05f+ledger.ToolLevel*.20f:2.58f+ledger.ToolLevel*.38f;
            Vector3 center=current==FieldTool.Brush?player.TransformPoint(BrushCutOffset(sweep)):
                player.position+player.forward*(current==FieldTool.Tractor?1.83f:1.05f);
            bool spotted;
            int nCut=CabVehicle ? MowDrivingPass(width,allowed,out spotted) :
                yard.Field.Mow(center,player.forward,width,.52f,allowed,out spotted);
            cropLoad=Mathf.Lerp(cropLoad,(float)nCut/Mathf.Max(1,allowed),.45f);
            if(current==FieldTool.Brush)yard.Field.StirGrass(center+player.forward*.48f,player.right);
            ledger.StoreCut(current,nCut);
            if(spotted && !luckyBrake){
                Cutting=false;luckyBrake=true; motor.pitch*=.65f;notify(Mounted?"Four leaves! Press {Dismount} to step down and pick it by hand.":"Four leaves! Press {Hand} and pick it by hand.");}
            else if(ledger.Space(current)==0)notify(current==FieldTool.Brush?"Basket full. Use the cart or the rabbits’ dish.":"Load full. Follow the lane to the rabbit farm.");
        }
        int MowDrivingPass(float halfWidth,int budget,out bool spotted)
        {
            bool combine=current==FieldTool.Combine;
            if(combine)halfWidth=CombineHarvester.HeaderHalfWidth(ledger.ToolLevel);
            float offset=combine?CombineHarvester.HeaderOffset:1.83f;
            var end=new Pose(player.position,player.rotation);
            // Bound travel at the outermost tooth as well as travel at the vehicle origin.
            float arc=Quaternion.Angle(previousCut.rotation,end.rotation)*Mathf.Deg2Rad*(halfWidth+offset);
            int steps=Mathf.CeilToInt((Vector3.Distance(previousCut.position,end.position)+arc)/.67f);
            int cut=0;
            spotted=false;
            for(int i=0;i<=steps;i++){
                float t=steps==0?1f:(float)i/steps;
                var forward=Quaternion.Slerp(previousCut.rotation,end.rotation,t)*Vector3.forward;
                var head=Vector3.Lerp(previousCut.position,end.position,t)+forward*offset;
                cut+=yard.Field.Mow(head,forward,halfWidth,.52f,budget-cut,out spotted);
                if(spotted)break;
            }
            previousCut=end;
            return cut;
        }
        public void DriveTractor(float throttle,float steeringInput,float verticalSpeed,float dt,bool cutHeld)
        {
            if(dt<=0)return;
            driveStart=new Pose(player.position,player.rotation);
            float demand=Mathf.Clamp(steeringInput,-1,1);
            steering=Mathf.MoveTowards(steering,demand,4.8f*dt);
            float speed=DriveSpeed(cutHeld);
            float target=throttle*(throttle<0?speed*.375f:speed);
            bool braking=throttle==0 || throttle*tractorSpeed<0;
            tractorSpeed=speed>0?Mathf.MoveTowards(tractorSpeed,target,(braking?9f:3.8f)*dt):0;
            float curvature=Mathf.Tan(steering*SteeringLock*Mathf.Deg2Rad)/(current==FieldTool.Combine?2.7f:Wheelbase);
            float step=tractorSpeed*dt;
            // Integrate steering and hitch articulation in short travel increments.
            int slices=Mathf.Max(1,Mathf.CeilToInt(Mathf.Abs(step)/.075f));
            float sliceDistance=step/slices;
            for(int i=0;i<slices;i++){
                var before=new Pose(player.position,player.rotation);
                float yaw=sliceDistance*curvature*Mathf.Rad2Deg;
                var rotation=Quaternion.Euler(0,yaw,0);
                var heading=Quaternion.Euler(0,yaw*.5f,0)*player.forward;
                // Drive along the rear axle; the controller origin sits 0.58 m ahead of it.
                var move=heading*sliceDistance+(rotation*player.forward-player.forward)*.58f;
                var collision=controller.Move(move+Vector3.up*(verticalSpeed*dt/slices));
                if(Mathf.Abs(sliceDistance)<.00001f)continue;
                var actual=player.position-before.position;
                float fraction=Mathf.Clamp01(Vector3.Dot(actual,move)/move.sqrMagnitude);
                var after=new Pose(player.position,before.rotation*Quaternion.Euler(0,yaw*fraction,0));
                if(current==FieldTool.Tractor && !shop.TryTow(before,after)){
                    MovePlayer(new Vector3(before.position.x,after.position.y,before.position.z),before.rotation);
                    tractorSpeed=0;
                    break;
                }
                player.rotation=after.rotation;
                if((collision & CollisionFlags.Sides)!=0 && fraction<.5f){
                    tractorSpeed*=fraction;
                    break;
                }
            }
        }
        public void Present(bool active)=>shop.Present(current,player,active,Cutting,sweep,ledger,UnloadProgress,luckyBrake,steering,Running);
    }
}
