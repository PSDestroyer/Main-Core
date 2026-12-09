using System.Collections.Generic;
using UnityEngine;

namespace Quadrifoglio
{
    internal enum Variety { Dew, Copper, Moon }
    internal enum Discovery { SupperGuests, PiskieTrail, WallKeeper, DewPage, CopperPage, MoonPage, WellSeal, DancingVintage }
    internal enum Commission { SealedLetter, AwaitingVisit, SeekSpecimen, Fresh, Pressed, Traced, Mounted }

    internal sealed class FieldFinds
    {
        internal static readonly string[] Names={"Dew clover","Copper clover","Moon clover"};
        internal static readonly string[] Hints={
            "In the morning, follow the beads of light along Prato dei Conigli’s southern hedge.",
            "Below the windmill, watch for a copper underside when the sails turn.",
            "After sunset, look for a pale leaf reflected in the mill brook. Look beneath the bank it points to."};
        internal static readonly int[] Values={5,15,40};
        readonly int[] pocket=new int[3];
        readonly bool[] pressed=new bool[3];
        readonly Dictionary<Discovery,Vector3> origins=new();
        public Vector3 Origin(Discovery coin)=>origins[coin];
        public bool Has(Discovery discovery)=>origins.ContainsKey(discovery);
        public int Count(Variety v)=>pocket[(int)v];
        public bool Pressed(Variety v)=>pressed[(int)v];
        public void Collect(Variety v)=>pocket[(int)v]++;
        public bool Sell(Variety v,HarvestLedger ledger)
        {
            if(Count(v)==0)return false;
            pocket[(int)v]--;ledger.Credit(Values[(int)v]);return true;
        }
        internal void UsePigment(Variety v){if(Count(v)>0)pocket[(int)v]--;}
        public bool Press(Variety v,Vector3 where,HarvestLedger ledger)
        {
            if(Count(v)==0 || Pressed(v))return false;
            pocket[(int)v]--;pressed[(int)v]=true;
            Discover(Discovery.DewPage+(int)v,where,ledger);return true;
        }
        public bool Discover(Discovery discovery,Vector3 where,HarvestLedger ledger)
        {
            if(!origins.TryAdd(discovery,where))return false;
            ledger.Credit(discovery==Discovery.WellSeal?1000:100);
            return true;
        }
        public bool Drawing {get;private set;}
        public bool Postcard {get;private set;}
        public bool Buy(bool postcard,HarvestLedger ledger)
        {
            int price=postcard?300:100;
            if((postcard?Postcard:Drawing) || !ledger.TrySpend(price))return false;
            if(postcard)Postcard=true;else Drawing=true;return true;
        }
    }
}
