namespace Quadrifoglio
{
    public enum Upgrade { Hand, Basket, Reach, Rake, Scythe, Rhythm, Stride, Hauling, Eye, Brush, Mower, Tractor, Trailer, Unload, QuickPicking }
    public enum FieldTool { Hand, Rake, Scythe, Brush, Mower, Tractor }

    public sealed class HarvestLedger
    {
        // Values for reach are stored in centimetres. All prices are in cents.
        static readonly int[][] Sizes = {
            new[] { 1, 2, 3, 4, 5, 6 }, new[] { 10, 20, 40, 80, 400, 1600, 6400 }, new[] { 290, 325, 360, 400 },
            new[] { 2, 3, 4, 5, 6, 7 }, new[] { 9, 14, 19, 25, 31, 34 }, new[] { 0, 1, 2 },
            new[]{100,112,128,146,165},new[]{80,400,2000,9000,32000},new[]{0,1,2},
            new[]{60,78,94,112,130,150},new[]{250,320,390,460,530,600},new[]{1000,1300,1600,1900,2200,2500},
            new[]{25000,60000,120000,240000},new[]{6,4,2,1},new[]{60,50,42}
        };
        static readonly int[][] Prices = {
            new[] { 10, 10, 12, 13, 15 }, new[] { 10, 25, 60, 280, 1900, 7500 }, new[] { 15, 35, 65 },
            new[] { 10, 12, 15, 18, 20 }, new[] { 40, 100, 200, 340, 430 }, new[] { 15, 30 },
            new[]{30,130,540,1250},new[]{60,420,2600,9500},new[]{120,1600},
            new[]{800,2400,4500,9500,12000},new[]{2500,8500,18000,29000,38000},new[]{15000,24000,45000,85000,140000},
            new[]{9000,26000,65000},new[]{6000,12000,25000},new[]{5,12}
        };
        readonly int[] levels = new int[Sizes.Length];
        readonly bool[] owned = { true, false, false, false, false, false };

        public int CartCapacity => Size(Upgrade.Hauling);
        // With half the proceeds saved, the next item is affordable at four of five upgrades.
        // Use the price curve only. The buyer's actual training and purchase order are unrestricted.
        static int SavingsAtFourRanks(Upgrade skill)
        {
            var costs = Prices[(int)skill];
            return costs[0] + costs[1] + costs[2] + costs[3];
        }
        static readonly int RakePrice = SavingsAtFourRanks(Upgrade.Hand);
        static readonly int ScythePrice = SavingsAtFourRanks(Upgrade.Rake);
        public const int CartPrice=70;
        public bool OwnsCart { get; private set; }
        public int CartLoad { get; private set; }
        public int Stems { get; private set; }
        public int Cents { get; private set; }
        public FieldTool Equipped { get; private set; }
        public int Hand => Size(Upgrade.Hand);
        bool basketPocket, pinSet;
        public void Credit(int cents) { if(cents>0) Cents+=cents; }
        public bool TradeForPocket()
        {
            if(basketPocket || Stems<6)return false;
            Stems-=6;basketPocket=true;return true;
        }
        public void CompletePinSet()=>pinSet=true;
        int RouteBonus(Upgrade item)=>item switch{
            Upgrade.Basket when basketPocket=>4, Upgrade.Reach when pinSet=>25, _=>0};
        public int Capacity => Size(Upgrade.Basket);
        public int HarvestLimit => Hand + (Equipped == FieldTool.Hand ? 0 : Size(ToolSkill(Equipped)));
        public int ToolLevel => Equipped == FieldTool.Hand ? 0 : Level(ToolSkill(Equipped));
        public int RhythmLevel => Level(Upgrade.Rhythm);
        public static Upgrade ToolSkill(FieldTool tool) => tool == FieldTool.Rake ? Upgrade.Rake : tool switch { FieldTool.Brush=>Upgrade.Brush,FieldTool.Mower=>Upgrade.Mower,FieldTool.Tractor=>Upgrade.Tractor,_=>Upgrade.Scythe };
        public static string SkillName(Upgrade item) => item switch {
            Upgrade.QuickPicking => "Quick Picking", Upgrade.Hand => "Grip", Upgrade.Rake => "Rake", Upgrade.Scythe => "Scythe",
            Upgrade.Stride=>"Field Stride", Upgrade.Eye=>"Keen Eye", Upgrade.Brush=>"Brush cutter",
            Upgrade.Mower=>"Sickle-bar mower", Upgrade.Unload=>"Unloading", _=>item.ToString()
        };
        public int MaxLevel(Upgrade item) => Prices[(int)item].Length;
        public bool CanTrain(Upgrade item) => item switch {
            Upgrade.Brush=>Owns(FieldTool.Brush), Upgrade.Mower=>Owns(FieldTool.Mower),
            Upgrade.Tractor or Upgrade.Trailer or Upgrade.Unload=>Owns(FieldTool.Tractor),
            Upgrade.Hauling=>OwnsCart,
            Upgrade.Rake => Owns(FieldTool.Rake),
            Upgrade.Rhythm => Owns(FieldTool.Rake) || Owns(FieldTool.Scythe) || Owns(FieldTool.Brush),
            Upgrade.Scythe => Owns(FieldTool.Scythe), _ => true
        };
        public float HarvestReach => Size(Upgrade.Reach) / 100f + (Equipped == FieldTool.Hand ? 0f : .8f);

        public int Level(Upgrade item) => levels[(int)item];
        public int Size(Upgrade item) => Sizes[(int)item][Level(item)]+RouteBonus(item);
        public bool Maxed(Upgrade item) => Level(item) == Sizes[(int)item].Length - 1;
        public int NextSize(Upgrade item) => Sizes[(int)item][Level(item) + 1]+RouteBonus(item);
        public int Price(Upgrade item) => Prices[(int)item][Level(item)];
        public static string Quantity(Upgrade item, int value) =>
            item==Upgrade.QuickPicking ? $"{value/100}.{value%100:00} s" : item==Upgrade.Stride ? value+"%" : item==Upgrade.Unload ? value+" s" : item==Upgrade.Eye ? new[]{"Unaided","Last pass","Patch map"}[value] : item==Upgrade.Brush || item==Upgrade.Mower || item==Upgrade.Tractor ? value+"/s" : item == Upgrade.Reach ? $"{value / 100}.{value % 100:00} m" : value.ToString();

        public bool StoreStem()
        {
            if (Stems >= Capacity) return false;
            Stems++;
            return true;
        }

        public bool BuyCart()
        {
            if (OwnsCart || Cents < CartPrice) return false;
            Cents -= CartPrice;
            OwnsCart = true;
            return true;
        }

        public int LoadCart()
        {
            if (!OwnsCart) return 0;
            int count = System.Math.Min(Stems, CartCapacity - CartLoad);
            CartLoad += count;
            Stems -= count;
            return count;
        }

        public int Sell(bool includeCart = false)
        {
            int payment = Stems;
            if (includeCart) { payment += CartLoad; CartLoad = 0; }
            Cents += payment;
            Stems = 0;
            return payment;
        }

        public bool Buy(Upgrade item)
        {
            if (!CanTrain(item) || Maxed(item) || Cents < Price(item)) return false;
            Cents -= Price(item);
            levels[(int)item]++;
            return true;
        }

        public static int ToolPrice(FieldTool tool) => tool switch {
            FieldTool.Rake => RakePrice, FieldTool.Scythe => ScythePrice, FieldTool.Brush=>SavingsAtFourRanks(Upgrade.Scythe),FieldTool.Mower=>SavingsAtFourRanks(Upgrade.Brush),FieldTool.Tractor=>SavingsAtFourRanks(Upgrade.Mower), _ => 0
        };
        public static string ToolName(FieldTool tool) => tool switch {
            FieldTool.Rake => "Rake", FieldTool.Scythe => "Scythe", FieldTool.Brush=>"Brush cutter",FieldTool.Mower=>"Sickle-bar mower",FieldTool.Tractor=>"Tractor", _ => "Hand"
        };
        public static int Bonus(FieldTool tool) => tool switch {
            FieldTool.Rake => 2, FieldTool.Scythe => 5, _ => 0
        };
        public bool Owns(FieldTool tool) => owned[(int)tool];

        public bool BuyTool(FieldTool tool)
        {
            if (Owns(tool) || Cents < ToolPrice(tool)) return false;
            Cents -= ToolPrice(tool);
            owned[(int)tool] = true;
            if(IsPowered(tool))fuel[(int)tool]=Tank(tool);
            Equipped = tool;
            return true;
        }

        public void Equip(FieldTool tool)
        {
            if (Owns(tool)) Equipped = tool;
        }

        public const int CanPrice=240, RackPrice=120, FuelPrice=900;
        public const float CanCapacity=4;
        readonly float[] fuel=new float[6];
        readonly int[] cargo=new int[6];
        public bool HasCan {get;private set;}
        public bool HasRack {get;private set;}
        public float CanFuel {get;private set;}
        public static bool IsPowered(FieldTool tool)=>(int)tool>=(int)FieldTool.Brush;
        public static float Tank(FieldTool tool)=>tool switch { FieldTool.Brush=>1.8f,FieldTool.Mower=>6f,FieldTool.Tractor=>24f,_=>0 };
        public float Fuel(FieldTool tool)=>fuel[(int)tool];
        public void Burn(FieldTool tool,float seconds,bool throttle)
        {
            fuel[(int)tool]=System.Math.Max(0,Fuel(tool)-Tank(tool)/540f*seconds*(throttle?1f:.075f));
        }
        public int FillAtPump(FieldTool tool,bool can,int cents)=>FillAtPump(tool,can,cents,out _);
        public int FillAtPump(FieldTool tool,bool can,int cents,out float delivered)
        {
            delivered=0;
            float room=can ? (HasCan?CanCapacity-CanFuel:0) : (Owns(tool)?Tank(tool)-Fuel(tool):0);
            int cost=System.Math.Min(Cents,System.Math.Min(cents,(int)System.Math.Ceiling(System.Math.Max(0,room-.000001f)*FuelPrice)));
            if(cost<=0)return 0;
            delivered=System.Math.Min(room,cost/(float)FuelPrice);
            if(can)CanFuel+=delivered;else fuel[(int)tool]+=delivered;
            Cents-=cost;return cost;
        }
        public float Pour(FieldTool tool,float liters)
        {
            float amount=System.Math.Min(CanFuel,System.Math.Min(liters,Tank(tool)-Fuel(tool)));
            if(amount<=0 || !Owns(tool))return 0;
            CanFuel-=amount;fuel[(int)tool]+=amount;return amount;
        }
        public bool BuyAccessory(bool rack)
        {
            int price=rack?RackPrice:CanPrice;
            if(Cents<price || (rack ? HasRack || !HasCan || !OwnsCart : HasCan))return false;
            Cents-=price;if(rack)HasRack=true;else HasCan=true;return true;
        }
        public int Cargo(FieldTool t)=>cargo[(int)t];
        public int CargoMax(FieldTool t)=>t==FieldTool.Tractor?Size(Upgrade.Trailer):t==FieldTool.Mower?8000:Capacity;
        public int Space(FieldTool t)=>CargoMax(t)-(t==FieldTool.Brush?Stems:Cargo(t));
        public void StoreCut(FieldTool t,int stems)
        {
            if(t==FieldTool.Brush)Stems+=stems;else cargo[(int)t]+=stems;
        }
        public int TransferMower()
        {
            if(!OwnsCart)return 0;
            int n=System.Math.Min(Cargo(FieldTool.Mower),CartCapacity-CartLoad);
            CartLoad+=n;cargo[(int)FieldTool.Mower]-=n;return n;
        }
        public int SellCargo(FieldTool t){int n=Cargo(t);Cents+=n;cargo[(int)t]=0;return n;}

        public static string Money(int cents) => $"${cents / 100}.{cents % 100:00}";
    }
}
