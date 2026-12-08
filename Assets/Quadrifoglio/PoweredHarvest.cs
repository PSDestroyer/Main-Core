using UnityEngine;

namespace Quadrifoglio
{
    public sealed class PoweredHarvest
    {
        readonly HarvestLedger ledger;
        readonly Farmyard yard;
        readonly MachineYard shop;
        readonly Transform player;
        readonly CharacterController controller;
        readonly Camera eyes;
        readonly AudioSource motor;
        readonly AudioClip loop;
        readonly System.Action<string> notify;
        FieldTool current;
        public FarmStation Station {get;set;}
        public bool Running {get;private set;}
        public bool Cutting {get;private set;}
        public bool Mounted=>current==FieldTool.Mower||current==FieldTool.Tractor;
        public bool Powered=>HarvestLedger.IsPowered(current);
        public bool Unloading=>unload>0;
        public float Reserve=>Powered ? ledger.Fuel(current)/HarvestLedger.Tank(current) : 0;
        public float UnloadProgress=>Mathf.Clamp01(unload/(current==FieldTool.Tractor?ledger.Size(Upgrade.Unload):1.4f));
        public bool CanPour=>Powered && CanAccess && ledger.CanFuel>0 && Reserve<.99999f;
        public Vector3 DeliveryBay=>shop.Bay;
        public bool LuckyBrake=>luckyBrake;
        int spentAtPump;
        public int SpentAtPump=>spentAtPump;
        bool fillCanLast;
        bool PumpCan(bool shift)=>CanAccess && (shift || !Powered);
        public float PumpLevel(bool shift)=>PumpCan(shift)?ledger.CanFuel/HarvestLedger.CanCapacity:Reserve;
        public bool CanOnRack {get;private set;}
        float cycle,stemsDue,sweep,previousYaw,turnTime=-10,unload,pumpCredit,pumpHold;
        readonly System.Action<Vector3> focus;
        readonly System.Action<int> delivered;
        bool luckyBrake;
        public string Status
        {
            get{
                if(!Powered)return "";
                var t=current;
                string cargo=t==FieldTool.Brush?$"Bag {ledger.Stems:N0}/{ledger.Capacity:N0}":$"Load {ledger.Cargo(t):N0}/{ledger.CargoMax(t):N0}";
                string state=Reserve<=0?"EMPTY":Reserve<=.12f?"RESERVE":Running?(Cutting?"Cutting":"Idle"):"Off";
                return $"{HarvestLedger.ToolName(t)}   ·   {state}   ·   {ledger.Fuel(t):0.00}/{HarvestLedger.Tank(t):0.#} L   ·   {cargo}";
            }
        }
        public PoweredHarvest(HarvestLedger ledger,Farmyard yard,Transform player,CharacterController controller,Camera eyes,System.Action<string> notify,System.Action<Vector3> focus,System.Action<int> delivered)
        {
            this.focus=focus;this.delivered=delivered;this.ledger=ledger;this.yard=yard;this.player=player;this.controller=controller;this.eyes=eyes;this.notify=notify;
            shop=new MachineYard(yard,eyes.transform);shop.DisableHeldColliders();
            motor=player.gameObject.AddComponent<AudioSource>();motor.playOnAwake=false;motor.loop=true;motor.volume=0;
            int hz=22050;var samples=new float[hz];float filter=0;
            var noise=new System.Random(39);
            for(int i=0;i<hz;i++){float t=i/(float)hz;filter=.89f*filter+.11f*((float)noise.NextDouble()*2-1);
                samples[i]=(.32f*Mathf.Sin(t*2*Mathf.PI*48)+.17f*Mathf.Sin(t*2*Mathf.PI*96)+filter*.9f)*(.64f+.36f*Mathf.Cos(t*2*Mathf.PI*12));}
            loop=AudioClip.Create("Petrol engine",hz,1,hz,false);loop.SetData(samples,0);motor.clip=loop;
        }
        public void Dispose(){if(loop)Object.Destroy(loop);}
        public void Suspend(){Cutting=false;cycle=stemsDue=pumpCredit=pumpHold=0;spentAtPump=0;motor.Pause();}
        public FarmStation Hit(Transform hit)=>shop.Hit(hit);
        public bool ByBay=>Vector2.Distance(new(player.position.x,player.position.z),new(shop.Bay.x,shop.Bay.z))<4.4f;
        bool AtCart=>ledger.OwnsCart && Vector3.Distance(player.position,yard.Cart.transform.position)<3.8f;
        bool CanAccess=>ledger.HasCan && (!CanOnRack || AtCart);
        bool IsRig(FarmStation s)=>s is FarmStation.Brush or FarmStation.Mower or FarmStation.Tractor;
        FieldTool Offer=>Station switch{FarmStation.Brush=>FieldTool.Brush,FarmStation.Mower=>FieldTool.Mower,_=>FieldTool.Tractor};
        public string Prompt(bool shift)
        {
            if(Unloading)return $"Unloading {(current==FieldTool.Tractor?"trailer":"mower")}   {UnloadProgress:P0}";
            if(Station==FarmStation.Pump){
                if((shift || !Powered) && ledger.HasCan && !CanAccess)return "Bring the can or its cart to the pump";
                bool can=PumpCan(shift);
                if(!can && !Powered)return "Bring a petrol can or a motor tool to fill it";
                float amount=can?ledger.CanFuel:ledger.Fuel(current),max=can?HarvestLedger.CanCapacity:HarvestLedger.Tank(current);
                string container=can?"can":"tank";
                string switchCan=Powered && ledger.HasCan && !shift?"   ·   Shift + E for can":"";
                if(amount>=max-.000001f)return $"{container.ToUpperInvariant()} FULL   ·   {amount:0.00} L"+switchCan;
                if(ledger.Cents==0)return $"Sell clover to pay for petrol   ·   {HarvestLedger.Money(HarvestLedger.FuelPrice)}/L";
                return $"Hold E · Fill {container}   {amount:0.00}/{max:0.#} L   ·   Tap up to $0.10"+switchCan;}
            if(Station==FarmStation.Can)return ledger.HasCan?$"Petrol can   {ledger.CanFuel:0.00}/{HarvestLedger.CanCapacity} L":PricePrompt("4 L petrol can",HarvestLedger.CanPrice);
            if(Station==FarmStation.Rack){
                if(ledger.HasRack)return "Can rack installed";
                if(!ledger.OwnsCart || !ledger.HasCan)return "Can rack   ·   Requires the cart and a petrol can";
                return PricePrompt("cart can rack",HarvestLedger.RackPrice);}
            if(Station==FarmStation.MountedCan)return CanOnRack?"E · Carry petrol can":"E · Stow petrol can";
            if(IsRig(Station) && !Mounted){var t=Offer;return ledger.Owns(t)?$"E · Use {HarvestLedger.ToolName(t)}":PricePrompt(HarvestLedger.ToolName(t),HarvestLedger.ToolPrice(t))+"   ·   Full tank";}
            if(Mounted && ByBay && ledger.Cargo(current)>0)return $"E · Deliver {ledger.Cargo(current):N0} clovers   {HarvestLedger.Money(ledger.Cargo(current))}";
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
                notify(Running?$"{HarvestLedger.ToolName(t)} ready. Hold click to cut while moving.":"Tank empty. Bring petrol from the pump.");return true;
            }
            if(Mounted && ByBay && ledger.Cargo(current)>0){
                if(!Unloading){unload=.001f;Running=Cutting=false;}return true;}
            if(current==FieldTool.Mower && AtCart && ledger.Cargo(current)>0){
                int n=ledger.TransferMower();yard.Cart.ShowLoad(ledger.CartLoad);notify(n>0?$"Loaded {n:N0} clovers.":"Cart full.");return true;}
            return false;
        }
        void MovePlayer(Vector3 point,Quaternion rotation){
            controller.enabled=false;player.SetPositionAndRotation(point,rotation);controller.enabled=true;Physics.SyncTransforms();}
        public void Leave()
        {
            if(!Mounted)return;
            var rig=shop.Rig(current);bool found=luckyBrake;
            var exit=found ? yard.Field.Lucky.position+(rig.right+rig.forward).normalized*1.12f : rig.position+rig.right*1.55f;
            MovePlayer(exit+Vector3.up*.05f,rig.rotation);
            shop.Mount(current,false);ledger.Equip(FieldTool.Hand);EquipChanged();
            if(found)focus(yard.Field.Lucky.position+Vector3.up*.12f);
        }
        public void EquipChanged()
        {
            if(ledger.Equipped==current)return;
            current=ledger.Equipped;Running=Cutting=luckyBrake=false;cycle=stemsDue=unload=0;
            eyes.transform.localPosition=Vector3.up*(current==FieldTool.Tractor?1.97f:1.48f);
            motor.Stop();previousYaw=player.eulerAngles.y;
        }
        public void Ignition(){
            if(!Powered)return;
            if(ledger.Fuel(current)<=0){notify("Tank empty. Use the pump or a petrol can.");return;}
            Running=!Running;luckyBrake=false;cycle=stemsDue=0;
        }
        public float DriveSpeed=>Unloading || luckyBrake || !Running ? 0 : current==FieldTool.Tractor ? 8f : 3.3f;
        public void Tick(float dt,bool throttle,bool fill,bool canKey,bool pour,float yaw)
        {
            if(Station==FarmStation.Pump && fill){
                bool can=PumpCan(canKey);
                if(pumpHold==0 || fillCanLast!=can){pumpCredit=10;spentAtPump=0;pumpHold=0;}
                fillCanLast=can;
                if(can || Powered && !(canKey && ledger.HasCan)){
                    float previousHold=pumpHold;pumpHold+=dt;
                    float flowing=Mathf.Max(0,pumpHold-.32f)-Mathf.Max(0,previousHold-.32f);
                    pumpCredit+=flowing*HarvestLedger.FuelPrice*1.2f;
                    int cents=(int)pumpCredit;pumpCredit-=cents;
                    int charged=ledger.FillAtPump(current,can,cents);
                    if(charged>0){Running=false;spentAtPump+=charged;}
                }
            }else{
                if(spentAtPump>0)notify($"Paid {HarvestLedger.Money(spentAtPump)} for petrol   ·   {(fillCanLast?"Can":"Tank")} at {(fillCanLast?ledger.CanFuel/HarvestLedger.CanCapacity:Reserve):P0}");
                pumpHold=pumpCredit=spentAtPump=0;
            }
            if(!Powered){motor.Stop();return;}
            if(pour && CanPour){Running=false;ledger.Pour(current,dt*.80f);}
            if(Unloading){
                unload+=dt;if(unload>= (current==FieldTool.Tractor?ledger.Size(Upgrade.Unload):1.4f)){
                    int n=ledger.SellCargo(current);delivered(n);unload=0;}
            }
            bool full=ledger.Space(current)==0;
            Cutting=Running&&throttle&&!full&&!Unloading&&!luckyBrake;
            if(Running){
                ledger.Burn(current,dt,Cutting);
                if(ledger.Fuel(current)<=0){Running=Cutting=false;notify(CanPour?"Tank empty. Hold R to pour from your can.":"Tank empty. Bring petrol from the pump.");}}
            if(Running){
                if(!motor.isPlaying)motor.Play();
                float cough=Reserve<.12f && Mathf.Sin(Time.time*8.3f)>.84f?.36f:1;
                motor.volume=(Cutting?.30f:.14f)*cough;
                motor.pitch=(current==FieldTool.Tractor?.72f:1.14f)*(Cutting?1.64f:1f)*(.82f+.18f*cough);
            }else motor.Stop();
            float delta=Mathf.DeltaAngle(previousYaw,yaw);previousYaw=yaw;
            if(current==FieldTool.Brush && Cutting && Mathf.Abs(delta)>.1f){
                if(Mathf.Sign(delta)!=Mathf.Sign(sweep) && Time.time-turnTime>.19f)turnTime=Time.time;
                sweep=Mathf.MoveTowards(sweep,Mathf.Sign(delta),dt*6);}
            if(!Cutting){cycle=stemsDue=0;return;}
            float rate=ledger.Size(HarvestLedger.ToolSkill(current));
            if(current==FieldTool.Brush && ledger.RhythmLevel>0 && Time.time-turnTime<.32f)rate*=1.15f;
            cycle+=dt;stemsDue+=rate*dt;
            if(cycle<.065f)return;
            int allowed=Mathf.Min((int)stemsDue,ledger.Space(current));stemsDue-=Mathf.Floor(stemsDue);cycle=0;
            float width=current==FieldTool.Brush?.76f:current==FieldTool.Mower?1.05f+ledger.ToolLevel*.20f:2.58f+ledger.ToolLevel*.38f;
            Vector3 center=player.position+player.forward*(current==FieldTool.Tractor?1.83f:1.05f);
            if(current==FieldTool.Brush)center+=player.right*sweep*.52f;
            int nCut=yard.Field.Mow(center,player.forward,width,.52f,allowed,out bool spotted);
            ledger.StoreCut(current,nCut);
            if(spotted && !luckyBrake){
                Cutting=false;luckyBrake=true; motor.pitch*=.65f;notify(Mounted?"Four leaves! Press G to step down and pick it by hand.":"Four leaves! Press 1 and pick it by hand.");}
            else if(ledger.Space(current)==0)notify(current==FieldTool.Brush?"Basket full. Take it to the cart or Grandpa.":"Load full. Return to the delivery bay.");
        }
        public void Present(bool active)=>shop.Present(current,player,active,Cutting,sweep,ledger,UnloadProgress,luckyBrake);
    }
}
