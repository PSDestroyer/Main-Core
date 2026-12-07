namespace Quadrifoglio
{
    public enum Upgrade { Hand, Basket, Reach, Rake, Scythe, Rhythm }
    public enum FieldTool { Hand, Rake, Scythe }

    public sealed class HarvestLedger
    {
        // Values for reach are stored in centimetres. All prices are in cents.
        static readonly int[][] Sizes = {
            new[] { 1, 2, 3, 4, 5, 6 }, new[] { 10, 20, 40, 80 }, new[] { 290, 325, 360, 400 },
            new[] { 2, 3, 4, 5, 6, 7 }, new[] { 5, 6, 7, 8, 9, 10 }, new[] { 0, 1, 2 }
        };
        static readonly int[][] Prices = {
            new[] { 10, 10, 12, 13, 15 }, new[] { 10, 25, 60 }, new[] { 15, 35, 65 },
            new[] { 10, 12, 15, 18, 20 }, new[] { 12, 16, 20, 22, 25 }, new[] { 15, 30 }
        };
        readonly int[] levels = new int[Sizes.Length];
        readonly bool[] owned = { true, false, false };

        public const int CartCapacity = 80;
        // With half the proceeds saved, the next item is affordable at four of five upgrades.
        // Use the price curve only. The buyer's actual training and purchase order are unrestricted.
        static int SavingsAtFourRanks(Upgrade skill)
        {
            var costs = Prices[(int)skill];
            return costs[0] + costs[1] + costs[2] + costs[3];
        }
        static readonly int RakePrice = SavingsAtFourRanks(Upgrade.Hand);
        static readonly int ScythePrice = SavingsAtFourRanks(Upgrade.Rake);
        public static readonly int CartPrice = SavingsAtFourRanks(Upgrade.Scythe);
        public bool OwnsCart { get; private set; }
        public int CartLoad { get; private set; }
        public int Stems { get; private set; }
        public int Cents { get; private set; }
        public FieldTool Equipped { get; private set; }
        public int Hand => Size(Upgrade.Hand);
        public int Capacity => Size(Upgrade.Basket);
        public int HarvestLimit => Hand + (Equipped == FieldTool.Hand ? 0 : Size(ToolSkill(Equipped)));
        public int ToolLevel => Equipped == FieldTool.Hand ? 0 : Level(ToolSkill(Equipped));
        public int RhythmLevel => Level(Upgrade.Rhythm);
        public static Upgrade ToolSkill(FieldTool tool) => tool == FieldTool.Rake ? Upgrade.Rake : Upgrade.Scythe;
        public static string SkillName(Upgrade item) => item switch {
            Upgrade.Hand => "Hand", Upgrade.Rake => "Rake", Upgrade.Scythe => "Scythe",
            Upgrade.Rhythm => "Rhythm", Upgrade.Basket => "Basket", _ => "Reach"
        };
        public int MaxLevel(Upgrade item) => Prices[(int)item].Length;
        public bool CanTrain(Upgrade item) => item switch {
            Upgrade.Rake => Owns(FieldTool.Rake),
            Upgrade.Rhythm => Owns(FieldTool.Rake) || Owns(FieldTool.Scythe),
            Upgrade.Scythe => Owns(FieldTool.Scythe), _ => true
        };
        public float HarvestReach => Size(Upgrade.Reach) / 100f + (Equipped == FieldTool.Hand ? 0f : .8f);

        public int Level(Upgrade item) => levels[(int)item];
        public int Size(Upgrade item) => Sizes[(int)item][Level(item)];
        public bool Maxed(Upgrade item) => Level(item) == Sizes[(int)item].Length - 1;
        public int NextSize(Upgrade item) => Sizes[(int)item][Level(item) + 1];
        public int Price(Upgrade item) => Prices[(int)item][Level(item)];
        public static string Quantity(Upgrade item, int value) =>
            item == Upgrade.Reach ? $"{value / 100}.{value % 100:00} m" : value.ToString();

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
            FieldTool.Rake => RakePrice, FieldTool.Scythe => ScythePrice, _ => 0
        };
        public static string ToolName(FieldTool tool) => tool switch {
            FieldTool.Rake => "Rake", FieldTool.Scythe => "Scythe", _ => "Hand"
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
            Equipped = tool;
            return true;
        }

        public void Equip(FieldTool tool)
        {
            if (Owns(tool)) Equipped = tool;
        }

        public static string Money(int cents) => $"${cents / 100}.{cents % 100:00}";
    }
}
